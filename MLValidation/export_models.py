import os
os.environ['TF_CPP_MIN_LOG_LEVEL']='2'
import pathlib,json,numpy as np,tensorflow as tf,tf2onnx,onnxruntime as ort
root=pathlib.Path(__file__).resolve().parents[1]
out=root/'Assets/Resources/PurrscanML'; out.mkdir(parents=True,exist_ok=True)
for source,name in [('Cat or not cat detector/cat_notcat_model.keras','cat_detector'),('Cat breed detector/purrscan_cat_breed_model.keras','cat_breed')]:
 model=tf.keras.models.load_model(root/'Assets/ml for cat'/source,compile=False)
 print(name,[(l.name,l.__class__.__name__) for l in model.layers],flush=True)
 # Augmentation and dropout are identity at inference. Explicitly omit them for portable export.
 x=tf.keras.Input(batch_shape=(1,224,224,3),name='image'); y=x
 for layer in model.layers:
  if isinstance(layer,(tf.keras.layers.InputLayer,tf.keras.layers.Dropout,tf.keras.Sequential)): continue
  y=layer(y,training=False)
 inference=tf.keras.Model(x,y)
 @tf.function(input_signature=[tf.TensorSpec([1,224,224,3],tf.float32,name='image')])
 def predict(image): return inference(image,training=False)
 path=str(out/(name+'.onnx'))
 tf2onnx.convert.from_function(predict,input_signature=predict.input_signature,opset=15,output_path=path)
 sample=np.random.default_rng(42).uniform(0,255,(1,224,224,3)).astype('float32')
 expected=model(sample,training=False).numpy()
 actual=ort.InferenceSession(path,providers=['CPUExecutionProvider']).run(None,{'image':sample})[0]
 error=float(np.max(np.abs(expected-actual))); print(name,'max_error',error,'output',actual.shape,flush=True)
 assert error<1e-4
 np.save(root/'MLValidation'/(name+'_reference.npy'),expected)
labels=json.loads((root/'Assets/ml for cat/Cat breed detector/purrscan_class_names.json').read_text())
(out/'breed_labels.json').write_text(json.dumps({'labels':labels}))
