New-photo training
Run MLTraining/.venv/Scripts/python.exe -u MLTraining/train_new_photos.py from the project root.
Requires tensorflow==2.20.0, keras==3.13.2, tf2onnx, onnxruntime, numpy and Pillow.
Outputs: MLTraining/new_photos_run/{dataset_audit,manifest,evaluation}.json and candidate models.
The script leaves the app model unchanged. It preserves the 21-class output order.
Five unsupported breed folders are excluded rather than assigned incorrect existing labels.
Old train/validation/test assignments are preserved. New photos perceptually matching old photos
are excluded; new near-duplicate clusters remain together. Cross-label clusters are excluded.
New test data is used only after choosing weights on validation. Old model training provenance
is unknown: old-set scores are regression checks, not independently held-out accuracy claims.
Photo identity, source overlap and folder-label quality still need human review.
Candidate export requires nondeclining accuracy and macro F1 on old/new validation and test
sets, plus a strict new-test accuracy gain. ONNX output must match Keras within 1e-4.
No on-phone performance claim follows from these dataset scores. Unity/Android model-import,
cat/not-cat gating, preprocessing and performance checks remain required before release.
