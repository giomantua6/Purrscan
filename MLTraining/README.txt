Purrscan feedback learning

Manual examples from Settings
Open Settings > Help improve recognition. Choose a clear photo containing one cat,
select its known breed, and tap Save labelled photo. Do not guess mixed-breed ancestry.
Only the existing 21 model classes are supported. Saving examples does not unlock CatDex.
Saved examples includes scan-confirmed feedback and manual examples; review a record to
correct its label or remove its training copy. Original gallery and CatDex photos stay intact.
The Save scan feedback setting controls automatic scan feedback; manual Save is explicit.

Export examples for retraining creates a ZIP. Android opens the system share sheet so you
can choose how to transfer it to your development PC. There is no automatic upload.
The ZIP contains labelled 224x224 photos and metadata; review photos before sharing.
Copy the exported ZIP to your PC and run from the project directory:
  py -3.11 MLTraining/import_examples.py "PATH/TO/Purrscan-training.zip"
  py -3.11 MLTraining/retrain_local.py
The importer uses local_config.json, validates hashes/classes and skips duplicates.
A conflicting existing label stops import: review the label, then use --allow-relabel
only if the new label is correct. Imports never train or replace the model themselves.
Keep separate validation/test cats out of these examples, including resized copies.
Review candidate evaluation, run independent test and Unity/Android checks, and release
an updated model before expecting changed predictions. Added examples can hurt accuracy
when labels are wrong or unbalanced. The cat/not-cat detector is not retrained by this flow.

After each confident breed prediction, the app asks whether the breed is correct.
No: dismisses the prediction and saves no image or label.
Yes: saves a 224x224 PNG and metadata in Application.persistentDataPath/PurrscanFeedback/confirmed/<image hash>.
Repeated confirmation of identical normalized pixels does not create another training record.
Camera/gallery source is preserved. BreedRecognized now fires only after Yes saves successfully.
This is local storage, not a cloud upload. Images are not shared across users.
The confirmation screen says Yes will save the photo on this device.

The installed model does NOT change its weights after each Yes. Confirmed feedback is training material, not proof that the model improved. Users can confirm incorrect breeds, so review labels before training.
Use MLTraining/train_feedback.py with the original training folders, a separate held-out validation set, the original .keras model and class names JSON. It trains only the breed head while mixing original images with feedback, then compares baseline and candidate accuracy and macro F1. It exports a candidate only if both metrics do not decline and at least one improves. Final test-set and Android checks remain necessary. Never mix validation/test images into feedback training.
Exact hashes catch identical files, but resized copies and multiple photos of the same cat must also be grouped/reviewed to prevent data leakage.

Example (Python 3.11 with TensorFlow, tf2onnx and onnxruntime):
python MLTraining/train_feedback.py --feedback-dir "PATH/TO/PurrscanFeedback/confirmed" --training-dir "PATH/TO/train" --validation-dir "PATH/TO/validation" --base-model "Assets/ml for cat/Cat breed detector/purrscan_cat_breed_model.keras" --labels "Assets/ml for cat/Cat breed detector/purrscan_class_names.json" --output-dir "MLTraining/candidate"

Each train/validation folder must contain the same 21 breed subfolder names as purrscan_class_names.json. The script preserves this output order. No automatic replacement or accuracy claim is made.
Sharing is manual through the export flow. A shared backend and automatic retraining/model delivery are not configured.
