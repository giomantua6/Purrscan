# New-photo model update — 2026-11-15

The project now uses the trained candidate in Assets/Resources/PurrscanML/cat_breed.onnx.
The original ONNX and feedback source/config are backed up in before_update/.
The detector and 21-class label order are unchanged. Future local feedback training uses
this candidate Keras file as its base through MLTraining/local_config.json.

| Evaluation | Original top-1 | Updated top-1 | Original top-3 | Updated top-3 |
|---|---:|---:|---:|---:|
| New test photos (530) | 48.30% | 56.60% | 79.62% | 82.64% |
| Older regression photos (478) | 74.06% | 75.52% | 92.68% | 92.68% |

New-test macro F1: 0.5540 -> 0.6150. Old-test macro F1: 0.7359 -> 0.7540.
Old-validation top-3 declined from 96.05% to 94.80%; top-1 and macro F1 improved.
Not every breed necessarily improved; see per-class F1 in evaluation.json.

Training: 4,155 new photos plus 3,844 original photos. Validation and test files are
excluded from training. Exact/near duplicates are grouped and conflicting labels excluded.
New dataset folders cover 15 existing classes. American Bobtail, American Curl, Bombay,
Egyptian Mau and Exotic Shorthair are excluded because they are not current app classes.

Test photos were reserved from this fine-tuning run; original model training provenance
is unknown. Same-cat/source overlap and folder label correctness need human review.
These dataset results do not establish real-world accuracy or ancestry identification.

ONNX model validation passed, same input/output shape and operator types as the old model.
Keras/ONNX maximum output error: 1.79e-7. No Unity/device validation or new APK build
was performed for this model update. Let Unity finish importing, restart Play mode to
load the updated model, verify scans, and rebuild Android to update the phone app.
