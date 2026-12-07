"""Release the fixed validation winner after evaluation/conversion checks.

No hyperparameters or epochs are selected here. A failed release check retains
the current model rather than tuning against the test set.
"""
import os
os.environ.setdefault('TF_CPP_MIN_LOG_LEVEL','2')
os.environ.setdefault('TF_NUM_INTRAOP_THREADS','4')
os.environ.setdefault('TF_NUM_INTEROP_THREADS','2')
import json, pathlib, shutil, hashlib, datetime
import numpy as np

ROOT=pathlib.Path(__file__).resolve().parents[1]
RUN=ROOT/'MLTraining/expanded_breeds_20261118'

def sha(path):return hashlib.sha256(path.read_bytes()).hexdigest()

def main():
    report=json.loads((RUN/'evaluation.json').read_text())
    assert report['improved_on_validation'], 'No validation improvement'
    assert report['onnx']['max_error']<1e-4 and report['onnx']['top1_agreement']
    assert sha(RUN/'breed_candidate.onnx')==report['onnx']['sha256']
    for metric in ['accuracy','macro_f1']:
        assert report['candidate_test']['all'][metric]>report['baseline_test']['all'][metric], 'No overall test improvement'
        assert report['candidate_test']['added'][metric]>report['baseline_test']['added'][metric], 'No improvement on added test data'
        assert report['candidate_test']['previous'][metric]>=report['baseline_test']['previous'][metric]-.02, 'Previous-test regression exceeds two percentage points'
    labels=json.loads((ROOT/'Assets/Resources/PurrscanML/breed_labels.json').read_text())['labels']
    assert labels==report['labels']
    import tensorflow as tf
    from PIL import Image,ImageOps
    model=tf.keras.models.load_model(RUN/'breed_candidate.keras',compile=False)
    # Flatten the nested feature/head wrapper used by the first invocation so
    # future manual feedback training can still find top-level Dense layers.
    if len(model.layers)==3 and all(isinstance(layer,tf.keras.Model) for layer in model.layers[1:]):
        feature_model,head=model.layers[1:]
        x=tf.keras.Input((224,224,3));y=x
        for layer in feature_model.layers:
            if isinstance(layer,tf.keras.layers.InputLayer):continue
            y=layer(y,training=False)
        for layer in head.layers:
            if isinstance(layer,tf.keras.layers.InputLayer):continue
            y=layer(y)
        flattened=tf.keras.Model(x,y,name='purrscan_expanded_breeds')
        rows=json.loads((RUN/'manifest.json').read_text())
        for i in np.linspace(0,len(rows)-1,6,dtype=int):
            with Image.open(ROOT/rows[i]['path']) as im:arr=np.asarray(ImageOps.exif_transpose(im).convert('RGB'),dtype=np.float32)
            arr=tf.image.resize(arr,[224,224])[None,...]
            assert np.max(np.abs(model(arr,training=False).numpy()-flattened(arr,training=False).numpy()))<1e-6
        flattened.save(RUN/'breed_candidate.keras');model=flattened
    assert model.output_shape[-1]==len(labels)
    assert any(isinstance(layer,tf.keras.layers.Dense) for layer in model.layers)
    target=ROOT/'Assets/Resources/PurrscanML/cat_breed.onnx'
    detector=ROOT/'Assets/Resources/PurrscanML/cat_detector.onnx'
    expected=json.loads((ROOT/'MLTraining/new_photos_run/deployment.json').read_text())['updated_model_sha256']
    assert sha(target)==expected, 'App model changed since baseline; do not overwrite unrelated work'
    backup=RUN/'before_deployment';backup.mkdir(exist_ok=False)
    shutil.copy2(target,backup/'cat_breed.onnx')
    config_path=ROOT/'MLTraining/local_config.json';shutil.copy2(config_path,backup/'local_config.json')
    temporary=RUN/'deployment_model.tmp';shutil.copy2(RUN/'breed_candidate.onnx',temporary)
    os.replace(temporary,target)
    config=json.loads(config_path.read_text());config['base_model']=str(RUN/'breed_candidate.keras')
    config_path.write_text(json.dumps(config,indent=2))
    deployment=dict(timestamp=datetime.datetime.now(datetime.timezone.utc).isoformat(),
        previous_model_sha256=expected,updated_model_sha256=sha(target),detector_sha256=sha(detector),
        keras_sha256=sha(RUN/'breed_candidate.keras'),version='purrscan-expanded-breeds-20261118',
        class_order_unchanged=True,onnx_checked=True,unity_validated=False,
        unity_device_tested=False,apk_rebuilt=False,backup=str(backup),
        release_policy='Fixed validation winner; final-test accuracy/F1 must improve overall and on added data; previous test decline capped at two percentage points. Failed check stops release, never retries against test.')
    (RUN/'deployment.json').write_text(json.dumps(deployment,indent=2))
    print(json.dumps(deployment,indent=2))

if __name__=='__main__':main()
