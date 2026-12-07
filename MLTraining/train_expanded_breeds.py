"""Reproducible expanded-image experiment; validation selects weights, test only reports.

Keeps previous splits, rejects conflicting/overlapping duplicate clusters, preserves
the deployed 21-label contract. Original photos and previous runs are never modified.
"""
import os
os.environ.setdefault('TF_CPP_MIN_LOG_LEVEL', '2')
os.environ.setdefault('TF_NUM_INTRAOP_THREADS', '4')
os.environ.setdefault('TF_NUM_INTEROP_THREADS', '2')
import argparse, collections, hashlib, json, pathlib, time, re
import numpy as np
from PIL import Image, ImageOps

ROOT = pathlib.Path(__file__).resolve().parents[1]
OUT = ROOT / 'MLTraining/expanded_breeds_20261118'
OUT.mkdir(exist_ok=True)
LABELS = json.loads((ROOT/'Assets/Resources/PurrscanML/breed_labels.json').read_text())['labels']
BASE = ROOT/'MLTraining/new_photos_run/breed_candidate.keras'
OLD_MANIFEST = ROOT/'MLTraining/new_photos_run/manifest.json'
SOURCE = ROOT/'Assets/new cat breeds image'
ALIASES = {'Norwegian Forest Cat': 'norwegian_forest_cat',
           'Oriental Short Hair': 'oriental_shorthair_cat',
           'Sphynx - Hairless Cat': 'sphynx_cat'}
EXTENSIONS = {'.jpg', '.jpeg', '.png', '.webp', '.bmp'}

def save(name, value):
    (OUT/name).write_text(json.dumps(value, indent=2), encoding='utf-8')

def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()

class BKTree:
    def __init__(self): self.root = None
    def query(self, value, radius=4):
        if self.root is None: return []
        stack = [self.root]; found = []
        while stack:
            node = stack.pop(); distance = (value ^ node[0]).bit_count()
            if distance <= radius: found.extend(node[1])
            stack.extend(child for edge, child in node[2].items()
                         if distance-radius <= edge <= distance+radius)
        return found
    def add(self, value, index):
        if self.root is None:
            self.root = [value, [index], {}]; return
        node = self.root
        while True:
            distance = (value ^ node[0]).bit_count()
            if distance == 0: node[1].append(index); return
            if distance not in node[2]:
                node[2][distance] = [value, [index], {}]; return
            node = node[2][distance]

def audit():
    old = json.loads(OLD_MANIFEST.read_text())
    rows = [{**r, 'previous': True} for r in old]
    invalid = []; unsupported = []; counts = {}
    for folder in sorted(SOURCE.iterdir()):
        if not folder.is_dir(): continue
        label = ALIASES.get(folder.name, folder.name.lower().replace(' ', '_')+'_cat')
        if label not in LABELS: unsupported.append(folder.name); continue
        paths = sorted(p for p in folder.rglob('*') if p.suffix.lower() in EXTENSIONS)
        counts[label] = len(paths)
        for p in paths:
            try:
                with Image.open(p) as source:
                    im = ImageOps.exif_transpose(source).convert('RGB')
                    if min(im.size) < 64: raise ValueError('Shortest edge below 64 pixels')
                    h = hashlib.sha256(str(im.size).encode()+im.tobytes()).hexdigest()
                    pixels = np.asarray(im.convert('L').resize((9,8), Image.Resampling.BILINEAR))
                    bits = (pixels[:,:-1] > pixels[:,1:]).ravel()
                    dh = sum(int(bit) << i for i,bit in enumerate(bits))
                rows.append(dict(path=p.relative_to(ROOT).as_posix(), label=LABELS.index(label),
                                 h=h, dh=dh, previous=False, old=False))
            except Exception as e: invalid.append(dict(path=str(p), error=str(e)))
        print('Decoded', folder.name, len(paths), flush=True)
    print('Grouping', len(rows), 'photos', flush=True)
    parent = list(range(len(rows)))
    def find(i):
        while parent[i] != i: parent[i] = parent[parent[i]]; i = parent[i]
        return i
    tree = BKTree(); hashes = {}
    for i,r in enumerate(rows):
        hits = tree.query(r['dh'])
        if r['h'] in hashes: hits.append(hashes[r['h']])
        for j in hits: parent[find(i)] = find(j)
        tree.add(r['dh'],i); hashes[r['h']] = i
        if i % 4000 == 0: print('Grouped', i, flush=True)
    groups = collections.defaultdict(list)
    for i in range(len(rows)): groups[find(i)].append(rows[i])
    kept=[]; conflicts=[]; cross_split=[]; excluded_overlap=0; redundant_new=0
    for members in groups.values():
        if len({r['label'] for r in members}) > 1:
            conflicts.append([r['path'] for r in members]); continue
        previous = [r for r in members if r['previous']]
        if len({r['split'] for r in previous}) > 1:
            cross_split.append([r['path'] for r in members]); continue
        gid = min(r['h'] for r in members)
        if previous:
            excluded_overlap += len(members)-len(previous)
            # Existing evaluation assignments remain unchanged; new lookalikes are excluded.
            for r in previous: kept.append({**r, 'group':gid})
            continue
        # Conservatively keep one representative per new perceptual cluster.
        representative = min(members, key=lambda r:r['path'])
        bucket = int(hashlib.sha256(('purrscan-expanded-v1:'+gid).encode()).hexdigest()[:8],16)%10
        split = 'test' if bucket == 0 else 'validation' if bucket == 1 else 'train'
        kept.append({**representative,'split':split,'group':gid})
        redundant_new += len(members)-1
    report = dict(new_folder_counts=counts, decoded_new=len(rows)-len(old),
                  unsupported_folders=unsupported, invalid_images=invalid,
                  conflict_groups=conflicts, cross_split_groups_excluded=cross_split,
                  new_overlap_excluded=excluded_overlap, new_cluster_copies_excluded=redundant_new,
                  counts=dict(collections.Counter(('previous_' if r['previous'] else 'added_')+r['split'] for r in kept)),
                  per_class=dict(collections.Counter(LABELS[r['label']] for r in kept)),
                  labels=LABELS, source_root=str(SOURCE),
                  caveat='Perceptual grouping is not proof of original-image provenance or same-cat/source separation. Original model training data is unknown. Labels, sources and licenses require human review. Previously inspected test data is not a fresh blind benchmark.')
    save('dataset_audit.json',report); save('manifest.json',kept)
    print('AUDIT', json.dumps({k:v for k,v in report.items() if k in ('counts','new_overlap_excluded','new_cluster_copies_excluded','decoded_new')}), flush=True)
    return kept

def refine():
    """One photo per known pet ID; conflicting IDs and visually verified junk excluded."""
    rows=json.loads((OUT/'manifest.json').read_text())
    report=json.loads((OUT/'dataset_audit.json').read_text())
    exclusions={'38670660_224.jpg':'Poster rather than a cat photograph',
                '43797389_6045.jpg':'Text document rather than a cat photograph'}
    by_pet=collections.defaultdict(list); retained=[]; removed=[]
    for r in rows:
        name=pathlib.Path(r['path']).name
        if not r['previous'] and name in exclusions:
            removed.append(dict(path=r['path'],reason=exclusions[name])); continue
        match=re.match(r'^(\d{7,})_',name)
        if match and not r['previous']: by_pet[match.group(1)].append(r)
        else: retained.append(r)
    pet_conflicts=[]; repeat_count=0
    for pet,members in sorted(by_pet.items()):
        if len({r['label'] for r in members})>1:
            pet_conflicts.append([r['path'] for r in members]);continue
        r=min(members,key=lambda r:r['path'])
        bucket=int(hashlib.sha256(('pet:'+pet).encode()).hexdigest()[:8],16)%10
        r['split']='test' if bucket==0 else 'validation' if bucket==1 else 'train'
        r['pet_id']=pet
        retained.append(r);repeat_count+=len(members)-1
    report.update(manual_exclusions=removed,pet_id_conflict_groups=pet_conflicts,
                  repeated_pet_images_excluded=repeat_count,
                  counts=dict(collections.Counter(('previous_' if r['previous'] else 'added_')+r['split'] for r in retained)),
                  per_class=dict(collections.Counter(LABELS[r['label']] for r in retained)))
    save('manifest.json',retained);save('dataset_audit.json',report)
    print('REFINED',report['counts'],'repeated pets',repeat_count,'conflicting pet IDs',len(pet_conflicts),flush=True)

def train():
    import tensorflow as tf
    tf.keras.utils.set_random_seed(20261118)
    rows = json.loads((OUT/'manifest.json').read_text())
    model = tf.keras.models.load_model(BASE,compile=False)
    # Freeze augmentation/dropout; retain all actual preprocessing and backbone layers.
    x=tf.keras.Input((224,224,3)); y=x
    for layer in model.layers:
        if isinstance(layer,(tf.keras.layers.InputLayer,tf.keras.Sequential,tf.keras.layers.Dropout,tf.keras.layers.Dense)): continue
        y=layer(y,training=False)
    features=tf.keras.Model(x,y)
    fingerprint=hashlib.sha256((sha(BASE)+json.dumps([(r['path'],r['h']) for r in rows])).encode()).hexdigest()
    cache=OUT/'features.npy'; info=OUT/'feature_cache.json'
    if cache.exists() and info.exists() and json.loads(info.read_text())['fingerprint']==fingerprint:
        X=np.load(cache)
    else:
        # Reuse only features verified against the previous manifest and identical backbone.
        previous_rows=json.loads(OLD_MANIFEST.read_text())
        previous_x=np.load(ROOT/'MLTraining/new_photos_run/features.npz')['X']
        assert len(previous_x)==len(previous_rows)
        previous_lookup={r['path']:(i,r['h']) for i,r in enumerate(previous_rows)}
        original=tf.keras.models.load_model(ROOT/'Assets/ml for cat/Cat breed detector/purrscan_cat_breed_model.keras',compile=False)
        assert all(np.array_equal(a,b) for a,b in zip(model.get_weights()[:-2],original.get_weights()[:-2]))
        assert len(model.get_weights())==len(original.get_weights())
        X=np.zeros((len(rows),int(features.output_shape[-1])),dtype=np.float32)
        pending=[]
        for i,r in enumerate(rows):
            found=previous_lookup.get(r['path'])
            if found is not None and found[1]==r['h']: X[i]=previous_x[found[0]]
            else: pending.append(i)
        print('FEATURES cached',len(rows)-len(pending),'new',len(pending),flush=True)
        t=time.monotonic()
        for start in range(0,len(pending),32):
            indices=pending[start:start+32]; images=[]
            for i in indices:
                with Image.open(ROOT/rows[i]['path']) as source:
                    arr=np.asarray(ImageOps.exif_transpose(source).convert('RGB'),dtype=np.float32)
                images.append(tf.image.resize(arr,[224,224]).numpy())
            X[indices]=features(np.stack(images),training=False).numpy()
            if start%320==0: print('FEATURES',start,'/',len(pending),'seconds',round(time.monotonic()-t),flush=True)
        np.save(cache,X); save('feature_cache.json',dict(fingerprint=fingerprint,shape=list(X.shape)))
    Y=np.array([r['label'] for r in rows]); added=np.array([not r['previous'] for r in rows])
    masks={split:np.array([r['split']==split for r in rows]) for split in ['train','validation','test']}
    for split in masks:
        assert masks[split].any(), split
    # Revalidate cache by directly running real images through both feature and full models.
    sample_indices=np.linspace(0,len(rows)-1,6,dtype=int)
    parity=[]
    for i in sample_indices:
        with Image.open(ROOT/rows[i]['path']) as source:
            arr=np.asarray(ImageOps.exif_transpose(source).convert('RGB'),dtype=np.float32)
        arr=tf.image.resize(arr,[224,224])[None,...]
        feature_error=float(np.max(np.abs(features(arr,training=False).numpy()[0]-X[i])))
        parity.append(feature_error)
    assert max(parity)<1e-4, parity
    save('cache_validation.json',dict(max_feature_error=max(parity),samples=6))
    def metrics(probs,mask):
        truth=Y[mask]; p=probs.argmax(1)
        cm=np.zeros((len(LABELS),len(LABELS)),dtype=int)
        np.add.at(cm,(truth,p),1)
        support=cm.sum(1); predicted=cm.sum(0); tp=cm.diagonal()
        precision=tp/np.maximum(1,predicted); recall=tp/np.maximum(1,support)
        f1=2*tp/np.maximum(1,support+predicted); present=support>0
        return dict(count=int(mask.sum()),accuracy=float(np.mean(p==truth)),
                    top3=float(np.mean(np.any(np.argsort(probs,axis=1)[:,-3:]==truth[:,None],axis=1))),
                    macro_f1=float(f1[present].mean()),
                    per_class={label:dict(support=int(support[j]),precision=float(precision[j]),recall=float(recall[j]),f1=float(f1[j])) for j,label in enumerate(LABELS)},
                    confusion_matrix=cm.tolist())
    groups={'all':np.ones(len(rows),dtype=bool),'previous':~added,'added':added}
    def evaluate(head,split):
        return {name:metrics(head(X[masks[split]&group],training=False).numpy(),masks[split]&group)
                for name,group in groups.items() if np.any(masks[split]&group)}
    base_head=tf.keras.Sequential([tf.keras.Input((X.shape[1],)),tf.keras.layers.Dense(len(LABELS),activation='softmax')])
    base_head.layers[-1].set_weights(model.layers[-1].get_weights())
    baseline=evaluate(base_head,'validation'); save('baseline_validation.json',baseline)
    print('BASELINE', {k:(v['accuracy'],v['macro_f1']) for k,v in baseline.items()},flush=True)
    train_mask=masks['train']; class_counts=np.bincount(Y[train_mask],minlength=len(LABELS))
    assert np.all(class_counts>0), class_counts
    experiments=[]; best=None; bestscore=-np.inf
    # Explore regularization, moderate class balancing, and nonlinear classification heads.
    configs=[dict(name='linear_rehearsal',hidden=0,lr=1e-4,decay=1e-4,balance=.35,new_weight=.25),
             dict(name='linear_balanced',hidden=0,lr=3e-4,decay=1e-3,balance=.65,new_weight=.5),
             dict(name='mlp256',hidden=256,lr=3e-4,decay=1e-3,balance=.5,new_weight=.35),
             dict(name='mlp128',hidden=128,lr=1e-4,decay=3e-3,balance=.35,new_weight=.25)]
    for number,cfg in enumerate(configs):
        tf.keras.utils.set_random_seed(20261118+number)
        if cfg['hidden']:
            head=tf.keras.Sequential([tf.keras.Input((X.shape[1],)),
                 tf.keras.layers.Dense(cfg['hidden'],activation='relu'),tf.keras.layers.Dropout(.35),
                 tf.keras.layers.Dense(len(LABELS),activation='softmax')])
        else:
            head=tf.keras.models.clone_model(base_head); head.set_weights(base_head.get_weights())
        head.compile(optimizer=tf.keras.optimizers.AdamW(cfg['lr'],weight_decay=cfg['decay']),loss=tf.keras.losses.CategoricalCrossentropy(label_smoothing=.03))
        weights=(len(Y[train_mask])/(len(LABELS)*class_counts))**cfg['balance']
        weights=np.clip(weights,.35,3.0); sample_weights=weights[Y[train_mask]]
        sample_weights *= np.where(added[train_mask],cfg['new_weight'],1.0)
        targets=tf.keras.utils.to_categorical(Y[train_mask],len(LABELS))
        local_best=-np.inf; wait=0; epoch_best=0
        for epoch in range(45):
            history=head.fit(X[train_mask],targets,sample_weight=sample_weights,batch_size=128,epochs=1,verbose=0,shuffle=True)
            result=evaluate(head,'validation')
            score=np.mean([result[k]['macro_f1'] for k in ['previous','added']])
            # Prevent an apparent gain obtained by forgetting the previous supported data.
            eligible=all(result['previous'][m]>=baseline['previous'][m]-.005 for m in ['accuracy','macro_f1'])
            if score>local_best+1e-5: local_best=score; wait=0; epoch_best=epoch+1
            else: wait+=1
            if eligible and score>bestscore:
                bestscore=score; best=dict(config=cfg,epoch=epoch+1,validation=result)
                head.save(OUT/'best_head.keras'); save('selection.json',best)
            print('EPOCH',cfg['name'],epoch+1,'loss',round(history.history['loss'][0],4),
                  'validation', {k:(round(v['accuracy'],4),round(v['macro_f1'],4)) for k,v in result.items()},'eligible',eligible,flush=True)
            if wait>=7: break
        experiments.append(dict(config=cfg,best_macro_score=local_best,best_epoch=epoch_best))
        save('experiments.json',experiments)
    if best is None: raise RuntimeError('No candidate preserves previous validation performance; current app unchanged')
    head=tf.keras.models.load_model(OUT/'best_head.keras',compile=False)
    # Keep Dense layers at top level for the existing feedback-training utility.
    x=tf.keras.Input((224,224,3)); y=x
    for layer in features.layers:
        if isinstance(layer,tf.keras.layers.InputLayer): continue
        y=layer(y,training=False)
    for layer in head.layers:
        if isinstance(layer,tf.keras.layers.InputLayer): continue
        y=layer(y)
    candidate=tf.keras.Model(x,y,name='purrscan_expanded_breeds')
    candidate.save(OUT/'breed_candidate.keras')
    # Test is evaluated only after configuration and weights are fixed on validation.
    baseline_test=evaluate(base_head,'test'); candidate_test=evaluate(head,'test')
    improvement=all(best['validation']['all'][m]>baseline['all'][m] for m in ['accuracy','macro_f1'])
    report=dict(baseline_validation=baseline,candidate_validation=best['validation'],
                baseline_test=baseline_test,candidate_test=candidate_test,selection=best,
                improved_on_validation=improvement,baseline_model_sha256=sha(BASE),
                labels=LABELS,train_count=int(train_mask.sum()),
                limitations=json.loads((OUT/'dataset_audit.json').read_text())['caveat'],
                selection_policy='Validation only. Previous accuracy and macro F1 within 0.5 percentage points of baseline; maximize mean previous/added macro F1. Test results are reporting only.')
    save('evaluation.json',report)
    print('FINAL TEST BASELINE',{k:(v['accuracy'],v['macro_f1']) for k,v in baseline_test.items()},flush=True)
    print('FINAL TEST CANDIDATE',{k:(v['accuracy'],v['macro_f1']) for k,v in candidate_test.items()},flush=True)
    export(candidate,report,rows)

def export(candidate,report,rows):
    import tensorflow as tf
    import tf2onnx, onnxruntime as ort
    @tf.function(input_signature=[tf.TensorSpec([1,224,224,3],tf.float32,name='image')])
    def predict(image): return candidate(image,training=False)
    destination=OUT/'breed_candidate.onnx'
    tf2onnx.convert.from_function(predict,input_signature=predict.input_signature,opset=15,output_path=str(destination))
    session=ort.InferenceSession(str(destination),providers=['CPUExecutionProvider'])
    errors=[]; agreement=[]; timings=[]
    test_rows=[r for r in rows if r['split']=='test']
    for i in np.linspace(0,len(test_rows)-1,12,dtype=int):
        r=test_rows[i]
        with Image.open(ROOT/r['path']) as im: arr=np.asarray(ImageOps.exif_transpose(im).convert('RGB'),dtype=np.float32)
        arr=tf.image.resize(arr,[224,224]).numpy()[None,...]
        expected=candidate(arr,training=False).numpy()
        t=time.perf_counter(); actual=session.run(None,{'image':arr})[0]; timings.append(time.perf_counter()-t)
        errors.append(float(np.max(np.abs(actual-expected)))); agreement.append(bool(actual.argmax()==expected.argmax()))
    assert max(errors)<1e-4 and all(agreement), errors
    report['onnx']=dict(max_error=max(errors),top1_agreement=all(agreement),real_image_count=len(errors),
                        median_cpu_seconds=float(np.median(timings)),sha256=sha(destination),
                        input='float32 NHWC [1,224,224,3] RGB [0,255]',output='21 softmax scores in unchanged label order')
    save('evaluation.json',report); print('ONNX VERIFIED',report['onnx'],flush=True)

if __name__=='__main__':
    parser=argparse.ArgumentParser(); parser.add_argument('--phase',choices=['audit','train','all'],default='all')
    args=parser.parse_args()
    if args.phase in ('audit','all'): audit(); refine()
    if args.phase in ('train','all'): train()
