"""Summarize the fixed selected model; never selects or trains using test results."""
import os
os.environ.setdefault('TF_CPP_MIN_LOG_LEVEL','2')
os.environ.setdefault('TF_NUM_INTRAOP_THREADS','4')
os.environ.setdefault('TF_NUM_INTEROP_THREADS','2')
import json,pathlib,numpy as np,tensorflow as tf

ROOT=pathlib.Path(__file__).resolve().parents[1]
RUN=ROOT/'MLTraining/expanded_breeds_20261118'
report=json.loads((RUN/'evaluation.json').read_text())
rows=json.loads((RUN/'manifest.json').read_text())
audit=json.loads((RUN/'dataset_audit.json').read_text())
deployment=json.loads((RUN/'deployment.json').read_text())
test=np.array([r['split']=='test' for r in rows]);truth=np.array([r['label'] for r in rows])[test]
X=np.load(RUN/'features.npy')[test]
head=tf.keras.models.load_model(RUN/'best_head.keras',compile=False)
probs=head(X,training=False).numpy();confident=probs.max(1)>=.55
coverage=dict(threshold=.55,count=int(confident.sum()),total=len(truth),coverage=float(confident.mean()),
              accuracy_when_above_threshold=float(np.mean(probs.argmax(1)[confident]==truth[confident])),
              note='Breed-only conditional result; does not include the separate cat detector. Threshold unchanged; not tuned on test.')
report['default_threshold_diagnostics']=coverage
(RUN/'evaluation.json').write_text(json.dumps(report,indent=2))
baseline=report['baseline_test'];candidate=report['candidate_test'];selection=report['selection']
lines=['# Purrscan expanded breed training results','',
       'Trained and installed the selected improved breed classifier using the new images. The existing cat detector was retained.','',
       '## Data and experiment','',
       f"- Added source: `Assets/new cat breeds image`; {audit['decoded_new']:,} images decoded.",
       f"- Retained added images: {sum(not r['previous'] for r in rows):,}; previous images: {sum(r['previous'] for r in rows):,}.",
       f"- Train / validation / test: {sum(r['split']=='train' for r in rows):,} / {sum(r['split']=='validation' for r in rows):,} / {sum(r['split']=='test' for r in rows):,}.",
       '- Original photos were not modified. Duplicate clusters, label conflicts, overlap with earlier photos, invalid files and two manually reviewed non-photo examples were excluded.',
       '- The earlier split assignments were preserved. Retained perceptual groups, exact hashes and known pet IDs do not cross splits.',
       '- Compared four classification heads over frozen MobileNetV2 features, with class balancing, lower weight for noisy new data, regularization and early stopping.',
       f"- Selected `{selection['config']['name']}`, epoch {selection['epoch']}, by mean previous/added validation macro F1, subject to retaining earlier validation performance.",
       '- Test results were computed after fixing the configuration and checkpoint. No retraining or parameter search followed test evaluation.','',
       '## Final test comparison','',
       '| Subset | Images | Previous top 1 | Updated top 1 | Previous top 3 | Updated top 3 | Previous macro F1 | Updated macro F1 |',
       '|---|---:|---:|---:|---:|---:|---:|---:|']
for group in ['all','previous','added']:
    a,b=baseline[group],candidate[group]
    lines.append(f"| {group} | {b['count']:,} | {a['accuracy']:.1%} | {b['accuracy']:.1%} | {a['top3']:.1%} | {b['top3']:.1%} | {a['macro_f1']:.3f} | {b['macro_f1']:.3f} |")
lines+=['','## Integration checks','',
        '- Preserved all 21 labels, their output order, and RGB float32 NHWC input in [0,255].',
        f"- Keras versus ONNX: maximum score difference {report['onnx']['max_error']:.2g} across 12 real test images; all top-one predictions agree.",
        f"- Unity versus Keras: maximum score difference {deployment['unity_parity']['unity_vs_keras_max_error']:.2g}; top-one prediction agrees.",
        '- Updated model imported successfully and ran through PurrscanML in the Unity Editor. The edit-mode smoke test was temporarily muted to avoid the existing audio initialization error; sound preference was restored.',
        '- The Unity cat sample returned Abyssinian (97% model score); flower was rejected. Dog was incorrectly accepted by the existing cat detector and received a breed result.',
        f"- At the unchanged 0.55 breed-score threshold: {coverage['coverage']:.1%} coverage and {coverage['accuracy_when_above_threshold']:.1%} accuracy on the accepted test subset. This excludes cat-detector behavior.",
        '- App asset: `Assets/Resources/PurrscanML/cat_breed.onnx`. Rollback model and previous local configuration are in `before_deployment/`.',
        '- Local feedback-training configuration now points at the updated Keras model. No APK rebuild or physical-device test was performed.','',
        '## Limits','',
        '- New folder labels include questionable examples. This run does not certify image provenance, breed ancestry, original-sample counts for grading, licenses, or all folder labels.',
        '- Old model training provenance is unknown. Perceptual and pet-ID checks cannot guarantee complete same-cat/source separation. Previously inspected test data is not a fresh blind external benchmark.',
        '- New images contain no Puspin or Savannah class; their earlier examples were retained. Mixed/unsupported cats may still receive an incorrect supported class.',
        '- Scores are not calibrated probabilities. Desktop dataset results and timings do not establish phone accuracy or latency.',
        '- The cat/not-cat detector still falsely accepts the dog smoke sample. Fixing it requires suitable labeled non-cat examples and separate evaluation.',
        '- This is the best model under the stated validation objective among four tested configurations; no claim of globally best possible accuracy is made.','',
        '## Per-class test results','',
        '| Label | Support | Precision | Recall | F1 |','|---|---:|---:|---:|---:|']
for name,values in candidate['all']['per_class'].items():
    lines.append(f"| {name} | {values['support']} | {values['precision']:.3f} | {values['recall']:.3f} | {values['f1']:.3f} |")
(RUN/'RESULTS.md').write_text('\n'.join(lines)+'\n',encoding='utf-8')
print(json.dumps(coverage,indent=2));print('Report:',RUN/'RESULTS.md')
