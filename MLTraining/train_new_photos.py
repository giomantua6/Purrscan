"""Train a frozen-feature breed head with new photos, preserving class order and old evaluation splits."""
import os
os.environ['TF_CPP_MIN_LOG_LEVEL']='2'
os.environ['TF_NUM_INTRAOP_THREADS']='4'
os.environ['TF_NUM_INTEROP_THREADS']='2'
import pathlib,json,hashlib,random,collections,numpy as np
from PIL import Image,ImageOps
ROOT=pathlib.Path(__file__).resolve().parents[1]
OUT=ROOT/'MLTraining/new_photos_run';OUT.mkdir(exist_ok=True)
labels=json.loads((ROOT/'Assets/Resources/PurrscanML/breed_labels.json').read_text())['labels']
newroot=ROOT/'Assets/ml cat data breed/CatBreedsRefined-v2'
alias={'norwegian_forest_cat':'Norwegian Forest'}
old=json.loads((ROOT/'MLTraining/prepared/manifest.json').read_text())
rows=[];invalid=[];unsupported=[]
for r in old:
 rows.append(dict(path=r['source'],label=labels.index(r['breed']),split=r['split'],old=True,h=r['pixel_hash'],dh=r['dhash']))
for folder in sorted(newroot.iterdir()):
 if not folder.is_dir():continue
 breed=next((b for b in labels if alias.get(b,b.removesuffix('_cat').replace('_',' ').title())==folder.name),None)
 if breed is None:unsupported.append(folder.name);continue
 for p in sorted(folder.rglob('*')):
  if p.suffix.lower() not in ('.jpg','.jpeg','.png','.webp'):continue
  try:
   with Image.open(p) as original:
    im=ImageOps.exif_transpose(original).convert('RGB')
    h=hashlib.sha256(str(im.size).encode()+im.tobytes()).hexdigest()
    px=list(im.convert('L').resize((9,8),Image.Resampling.BILINEAR).getdata())
    dh=sum(int(px[y*9+x]>px[y*9+x+1])<<(y*8+x) for y in range(8) for x in range(8))
   rows.append(dict(path=p.relative_to(ROOT).as_posix(),label=labels.index(breed),old=False,h=h,dh=dh))
  except Exception as e:invalid.append(dict(path=str(p),error=str(e)))
print('Decoded',len(rows),'photos; grouping duplicates',flush=True)
parent=list(range(len(rows)))
def find(i):
 while parent[i]!=i:parent[i]=parent[parent[i]];i=parent[i]
 return i
for i,r in enumerate(rows):
 for j in range(i):
  if r['h']==rows[j]['h'] or (r['dh']^rows[j]['dh']).bit_count()<=4:parent[find(i)]=find(j)
groups=collections.defaultdict(list)
for i in range(len(rows)):groups[find(i)].append(rows[i])
kept=[];conflicts=[];newgroups=collections.defaultdict(list)
for group in groups.values():
 if len({r['label'] for r in group})>1:conflicts.append([r['path'] for r in group]);continue
 originals=[r for r in group if r['old']]
 if originals:
  # Never promote new copies of an old photo into independent evaluation.
  for r in originals:kept.append(r)
  continue
 unique={r['h']:r for r in group};newgroups[group[0]['label']].append(list(unique.values()))
rng=random.Random(20261115)
for label,clusters in sorted(newgroups.items()):
 rng.shuffle(clusters)
 for i,group in enumerate(clusters):
  split='test' if i%10==0 else 'validation' if i%10==1 else 'train'
  for r in group:r['split']=split;kept.append(r)
audit=dict(unsupported_breeds=unsupported,invalid_images=invalid,conflict_groups=conflicts,counts=dict(collections.Counter(('old_' if r['old'] else 'new_')+r['split'] for r in kept)),labels=labels,caveat='New evaluation excludes perceptual matches to old prepared data. Same-cat/source identity still needs human review. Old model training history is unknown; old-set scores are regression checks, not proven independent accuracy.')
(OUT/'dataset_audit.json').write_text(json.dumps(audit,indent=2));(OUT/'manifest.json').write_text(json.dumps(kept,indent=2))
print(audit['counts'],'Unsupported:',unsupported,flush=True)
import tensorflow as tf
tf.keras.utils.set_random_seed(42)
model=tf.keras.models.load_model(ROOT/'Assets/ml for cat/Cat breed detector/purrscan_cat_breed_model.keras',compile=False)
x=tf.keras.Input((224,224,3));y=x
for layer in model.layers:
 if isinstance(layer,(tf.keras.layers.InputLayer,tf.keras.layers.Dropout,tf.keras.Sequential,tf.keras.layers.Dense)):continue
 y=layer(y,training=False)
features=tf.keras.Model(x,y)
cache=OUT/'features.npz'
fingerprint=hashlib.sha256(json.dumps(kept,sort_keys=True).encode()).hexdigest()
if cache.exists() and (OUT/'feature_fingerprint.txt').read_text()==fingerprint:
 data=np.load(cache);X=data['X']
else:
 batches=[]
 for start in range(0,len(kept),32):
  images=[]
  for row in kept[start:start+32]:
   with Image.open(ROOT/row['path']) as im:
    im=ImageOps.exif_transpose(im).convert('RGB');arr=np.asarray(im,dtype=np.float32)
   images.append(tf.image.resize(arr,[224,224]).numpy())
  batches.append(features(np.stack(images),training=False).numpy())
  if start%320==0:print('Features',start,'/',len(kept),flush=True)
 X=np.concatenate(batches);np.savez(cache,X=X);(OUT/'feature_fingerprint.txt').write_text(fingerprint)
Y=np.array([r['label'] for r in kept]);train=np.array([r['split']=='train' for r in kept]);valid=np.array([r['split']=='validation' for r in kept]);new=np.array([not r['old'] for r in kept]);test=np.array([r['split']=='test' for r in kept])
head=tf.keras.Sequential([tf.keras.Input((X.shape[1],)),tf.keras.layers.Dense(len(labels),activation='softmax')]);head.layers[-1].set_weights(model.layers[-1].get_weights())
def metrics(mask):
 probs=head(X[mask],training=False).numpy();truth=Y[mask];pred=probs.argmax(1);classes=np.unique(truth)
 f1=[float(2*np.sum((truth==c)&(pred==c))/max(1,np.sum(truth==c)+np.sum(pred==c))) for c in classes]
 return dict(count=int(mask.sum()),accuracy=float(np.mean(pred==truth)),top3=float(np.mean(np.any(np.argsort(probs,axis=1)[:,-3:]==truth[:,None],axis=1))),macro_f1=float(np.mean(f1)),per_class_f1=dict(zip([labels[c] for c in classes],f1)))
baseline={k:metrics(mask) for k,mask in [('new_validation',valid&new),('old_validation',valid&~new)]}
head.compile(optimizer=tf.keras.optimizers.Adam(1e-5),loss='sparse_categorical_crossentropy',metrics=['accuracy'])
best=None;bestscore=-1;wait=0;eligible_best=None;eligible_score=-1
for epoch in range(20):
 head.fit(X[train],Y[train],batch_size=64,epochs=1,verbose=0)
 nv=metrics(valid&new);ov=metrics(valid&~new);score=(nv['macro_f1']+ov['macro_f1'])/2
 eligible=all(cur[m]>=baseline[key][m] for key,cur in [('new_validation',nv),('old_validation',ov)] for m in ['accuracy','macro_f1'])
 if eligible and score>eligible_score:eligible_best=head.get_weights();eligible_score=score
 print('Epoch',epoch+1,'new',nv['accuracy'],nv['macro_f1'],'old',ov['accuracy'],ov['macro_f1'],flush=True)
 if score>bestscore:bestscore=score;best=head.get_weights();wait=0
 else:wait+=1
 if wait>=4:break
head.set_weights(eligible_best if eligible_best is not None else best)
candidate={k:metrics(mask) for k,mask in [('new_validation',valid&new),('old_validation',valid&~new)]}
weights=head.get_weights();head.layers[-1].set_weights(model.layers[-1].get_weights());baseline_test={k:metrics(mask) for k,mask in [('new_test',test&new),('old_test',test&~new)]};head.set_weights(weights)
candidate_test={k:metrics(mask) for k,mask in [('new_test',test&new),('old_test',test&~new)]}
approved=all(candidate[k][m]>=baseline[k][m] for k in baseline for m in ['accuracy','macro_f1']) and all(candidate_test[k][m]>=baseline_test[k][m] for k in baseline_test for m in ['accuracy','macro_f1']) and candidate_test['new_test']['accuracy']>baseline_test['new_test']['accuracy']
report=dict(baseline=baseline,candidate=candidate,baseline_test=baseline_test,candidate_test=candidate_test,approved=approved,caveat=audit['caveat'])
(OUT/'evaluation.json').write_text(json.dumps(report,indent=2));print(json.dumps(report,indent=2),flush=True)
model.layers[-1].set_weights(weights);model.save(OUT/'breed_candidate.keras')
if approved:
 import tf2onnx,onnxruntime as ort
 x=tf.keras.Input(batch_shape=(1,224,224,3));y=x
 for layer in model.layers:
  if isinstance(layer,(tf.keras.layers.InputLayer,tf.keras.layers.Dropout,tf.keras.Sequential)):continue
  y=layer(y,training=False)
 inference=tf.keras.Model(x,y)
 @tf.function(input_signature=[tf.TensorSpec([1,224,224,3],tf.float32,name='image')])
 def predict(image):return inference(image,training=False)
 path=OUT/'breed_candidate.onnx';tf2onnx.convert.from_function(predict,input_signature=predict.input_signature,opset=15,output_path=str(path))
 sample=np.random.default_rng(42).uniform(0,255,(1,224,224,3)).astype('float32');session=ort.InferenceSession(str(path));actual=session.run(None,{'image':sample})[0];error=float(np.max(np.abs(model(sample,training=False).numpy()-actual)));report['onnx_max_error']=error
 assert error<1e-4
 (OUT/'evaluation.json').write_text(json.dumps(report,indent=2));print('Candidate ready; app model not yet replaced.',flush=True)
