"""Retrain Purrscan's breed head using confirmed feedback plus original training data.
Never deploys automatically. Original training and independent validation sets are required.
"""
import argparse, hashlib, json, pathlib, os
os.environ.setdefault('TF_CPP_MIN_LOG_LEVEL','2')

def main():
 p=argparse.ArgumentParser(description=__doc__)
 p.add_argument('--feedback-dir',required=True,type=pathlib.Path)
 p.add_argument('--training-dir',required=True,type=pathlib.Path,help='Original training set: one folder per class label')
 p.add_argument('--validation-dir',required=True,type=pathlib.Path,help='Independent held-out set: one folder per class label')
 p.add_argument('--base-model',required=True,type=pathlib.Path)
 p.add_argument('--labels',required=True,type=pathlib.Path)
 p.add_argument('--output-dir',required=True,type=pathlib.Path)
 p.add_argument('--epochs',type=int,default=5)
 args=p.parse_args()
 import numpy as np
 import tensorflow as tf
 import tf2onnx
 import onnxruntime as ort
 tf.keras.utils.set_random_seed(42)
 labels=json.loads(args.labels.read_text()); labels=labels.get('labels',[]) if isinstance(labels,dict) else labels
 if not labels or len(set(labels))!=len(labels):raise ValueError('Invalid labels')
 index={v:i for i,v in enumerate(labels)}
 def digest(path):return hashlib.sha256(path.read_bytes()).hexdigest()
 def dataset_files(root):
  if not root.is_dir():raise ValueError('Missing dataset: '+str(root))
  paths=[]
  for label in labels:
   folder=root/label
   images=sorted(x for x in folder.rglob('*') if x.suffix.lower() in ('.jpg','.jpeg','.png')) if folder.is_dir() else []
   if not images:raise ValueError('Each dataset must include every class: '+label)
   paths.extend((x,index[label]) for x in images)
  return paths
 train=dataset_files(args.training_dir); validation=dataset_files(args.validation_dir)
 validation_hashes={digest(x) for x,_ in validation}
 seen=set()
 clean=[]
 for path,label in train:
  h=digest(path)
  if h in validation_hashes:raise ValueError('Training image also occurs in validation: '+str(path))
  if h not in seen:clean.append((path,label));seen.add(h)
 train=clean; added=0
 if not args.feedback_dir.is_dir():raise ValueError('Missing feedback directory')
 for metadata in sorted(args.feedback_dir.glob('*/metadata.json')):
  if metadata.parent.name.startswith('.'):continue
  record=json.loads(metadata.read_text())
  if record.get('userConfirmed') is not True or record.get('breed') not in index:continue
  image=metadata.parent/'image.png'
  h=digest(image)
  if h!=record.get('imageSha256'):raise ValueError('Feedback file hash mismatch: '+str(image))
  if h in validation_hashes:raise ValueError('Feedback image is part of held-out validation')
  if h not in seen:train.append((image,index[record['breed']]));seen.add(h);added+=1
 if added==0:raise ValueError('No new confirmed examples to learn from')
 def prepare(rows,shuffle=False):
  ds=tf.data.Dataset.from_tensor_slices(([str(x) for x,_ in rows],[y for _,y in rows]))
  if shuffle:ds=ds.shuffle(len(rows),seed=42)
  def load(path,label):
   image=tf.io.decode_image(tf.io.read_file(path),channels=3,expand_animations=False)
   image.set_shape([None,None,3]); image=tf.image.resize(image,[224,224])
   return image,label
  return ds.map(load,num_parallel_calls=tf.data.AUTOTUNE).batch(32).prefetch(tf.data.AUTOTUNE)
 valid_ds=prepare(validation);train_ds=prepare(train,True)
 truth=np.array([y for _,y in validation])
 def metrics(model):
  predicted=model.predict(valid_ds,verbose=0).argmax(axis=1)
  f1=[]
  for i in range(len(labels)):
   tp=np.sum((truth==i)&(predicted==i));fp=np.sum((truth!=i)&(predicted==i));fn=np.sum((truth==i)&(predicted!=i))
   f1.append(float(2*tp/max(1,2*tp+fp+fn)))
  return {'accuracy':float(np.mean(predicted==truth)),'macro_f1':float(np.mean(f1)),'per_class_f1':dict(zip(labels,f1))}
 model=tf.keras.models.load_model(args.base_model,compile=False)
 if model.output_shape[-1]!=len(labels):raise ValueError('Model output order/count must match labels')
 baseline=metrics(model)
 # Only update the classification head; retain learned visual features and original-data rehearsal.
 for layer in model.layers:layer.trainable=isinstance(layer,tf.keras.layers.Dense)
 model.compile(optimizer=tf.keras.optimizers.Adam(1e-5),loss='sparse_categorical_crossentropy',metrics=['accuracy'])
 model.fit(train_ds,validation_data=valid_ds,epochs=args.epochs,callbacks=[tf.keras.callbacks.EarlyStopping(patience=2,restore_best_weights=True)])
 candidate=metrics(model)
 approved=candidate['accuracy']>=baseline['accuracy'] and candidate['macro_f1']>=baseline['macro_f1'] and any(candidate[k]>baseline[k] for k in ('accuracy','macro_f1'))
 args.output_dir.mkdir(parents=True,exist_ok=True)
 report={'baseline':baseline,'candidate':candidate,'new_confirmed_examples':added,'training_count':len(train),'validation_count':len(validation),'approved_for_review':approved,'note':'Independent Android and cat/notcat regression checks are still required. Confirmation labels need human review; exact file hashes cannot catch all resized duplicates.'}
 (args.output_dir/'evaluation.json').write_text(json.dumps(report,indent=2))
 if not approved:
  print('Updated model did not improve held-out metrics. Original model retained.');return
 model.save(args.output_dir/'breed_candidate.keras')
 x=tf.keras.Input(batch_shape=(1,224,224,3));y=x
 for layer in model.layers:
  if isinstance(layer,(tf.keras.layers.InputLayer,tf.keras.layers.Dropout,tf.keras.Sequential)):continue
  y=layer(y,training=False)
 inference=tf.keras.Model(x,y)
 @tf.function(input_signature=[tf.TensorSpec([1,224,224,3],tf.float32,name='image')])
 def predict(image):return inference(image,training=False)
 out=args.output_dir/'breed_candidate.onnx'
 tf2onnx.convert.from_function(predict,input_signature=predict.input_signature,opset=15,output_path=str(out))
 sample=np.random.default_rng(42).uniform(0,255,(1,224,224,3)).astype('float32')
 expected=model(sample,training=False).numpy();actual=ort.InferenceSession(str(out)).run(None,{'image':sample})[0]
 error=float(np.max(np.abs(expected-actual)))
 if error>=1e-4:
  out.unlink();raise ValueError('ONNX conversion parity check failed')
 report['onnx_max_error']=error;(args.output_dir/'evaluation.json').write_text(json.dumps(report,indent=2))
 print('Candidate exported for review. Test in Unity before replacing Assets/Resources/PurrscanML/cat_breed.onnx.')
if __name__=='__main__':main()
