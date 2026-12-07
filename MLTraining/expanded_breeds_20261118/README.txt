Expanded breed training 2026-11-18

Input: Assets/new cat breeds image, plus the previous prepared data.
Baseline: MLTraining/new_photos_run/breed_candidate.keras (verified matching deployed ONNX).
Training uses CPU TensorFlow 2.20.0 from MLTraining/.venv.

Run from the project root:
  MLTraining/.venv/Scripts/python.exe -u MLTraining/train_expanded_breeds.py --phase all
Resume after the completed audit:
  MLTraining/.venv/Scripts/python.exe -u MLTraining/train_expanded_breeds.py --phase train

The audit preserves previous splits, removes cross-label perceptual conflicts,
excludes added photos overlapping previous data, and retains one representative
per added perceptual cluster. Known pet IDs are assigned one consistent split.
Two visually reviewed non-photo files are excluded; originals stay unchanged.
This cannot certify all labels or prove source licenses/originality. Human review
is required. The new folders have no Puspin or Savannah examples; previous data
for those supported labels is retained. All 21 output labels retain their order.

Frozen MobileNetV2 features are shared across four classification-head experiments.
Experiments compare learning rate, class balancing, source weights and capacity.
New data receives less weight because sampled folder labels include noisy cases.
Only validation chooses configuration/epoch. Test results are recorded after that
choice and are not used to retrain/tune. Previously inspected test data remains a
regression benchmark; old pretrained-model training provenance is unknown.

Candidate ONNX uses float32 RGB NHWC [1,224,224,3] in [0,255], matching PurrscanML.
Conversion parity is checked on 12 real test images. Dataset accuracy and desktop
CPU timing are not guarantees of on-device performance. Cat/not-cat detection is
not retrained from breed-only positive examples. Deployment and Unity validation
are recorded separately; never infer successful deployment from a model file.
