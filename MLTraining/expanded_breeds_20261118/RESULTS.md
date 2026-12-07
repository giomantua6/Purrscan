# Purrscan expanded breed training results

Trained and installed the selected improved breed classifier using the new images. The existing cat detector was retained.

## Data and experiment

- Added source: `Assets/new cat breeds image`; 27,738 images decoded.
- Retained added images: 24,298; previous images: 9,936.
- Train / validation / test: 27,376 / 3,444 / 3,414.
- Original photos were not modified. Duplicate clusters, label conflicts, overlap with earlier photos, invalid files and two manually reviewed non-photo examples were excluded.
- The earlier split assignments were preserved. Retained perceptual groups, exact hashes and known pet IDs do not cross splits.
- Compared four classification heads over frozen MobileNetV2 features, with class balancing, lower weight for noisy new data, regularization and early stopping.
- Selected `linear_rehearsal`, epoch 19, by mean previous/added validation macro F1, subject to retaining earlier validation performance.
- Test results were computed after fixing the configuration and checkpoint. No retraining or parameter search followed test evaluation.

## Final test comparison

| Subset | Images | Previous top 1 | Updated top 1 | Previous top 3 | Updated top 3 | Previous macro F1 | Updated macro F1 |
|---|---:|---:|---:|---:|---:|---:|---:|
| all | 3,414 | 44.1% | 56.6% | 69.9% | 82.5% | 0.451 | 0.547 |
| previous | 997 | 65.7% | 73.2% | 87.4% | 92.1% | 0.655 | 0.717 |
| added | 2,417 | 35.1% | 49.7% | 62.6% | 78.5% | 0.283 | 0.358 |

## Integration checks

- Preserved all 21 labels, their output order, and RGB float32 NHWC input in [0,255].
- Keras versus ONNX: maximum score difference 1.6e-06 across 12 real test images; all top-one predictions agree.
- Unity versus Keras: maximum score difference 5e-07; top-one prediction agrees.
- Updated model imported successfully and ran through PurrscanML in the Unity Editor. The edit-mode smoke test was temporarily muted to avoid the existing audio initialization error; sound preference was restored.
- The Unity cat sample returned Abyssinian (97% model score); flower was rejected. Dog was incorrectly accepted by the existing cat detector and received a breed result.
- At the unchanged 0.55 breed-score threshold: 48.0% coverage and 76.4% accuracy on the accepted test subset. This excludes cat-detector behavior.
- App asset: `Assets/Resources/PurrscanML/cat_breed.onnx`. Rollback model and previous local configuration are in `before_deployment/`.
- Local feedback-training configuration now points at the updated Keras model. No APK rebuild or physical-device test was performed.

## Limits

- New folder labels include questionable examples. This run does not certify image provenance, breed ancestry, original-sample counts for grading, licenses, or all folder labels.
- Old model training provenance is unknown. Perceptual and pet-ID checks cannot guarantee complete same-cat/source separation. Previously inspected test data is not a fresh blind external benchmark.
- New images contain no Puspin or Savannah class; their earlier examples were retained. Mixed/unsupported cats may still receive an incorrect supported class.
- Scores are not calibrated probabilities. Desktop dataset results and timings do not establish phone accuracy or latency.
- The cat/not-cat detector still falsely accepts the dog smoke sample. Fixing it requires suitable labeled non-cat examples and separate evaluation.
- This is the best model under the stated validation objective among four tested configurations; no claim of globally best possible accuracy is made.

## Per-class test results

| Label | Support | Precision | Recall | F1 |
|---|---:|---:|---:|---:|
| abyssinian_cat | 60 | 0.529 | 0.750 | 0.621 |
| american_shorthair_cat | 451 | 0.464 | 0.470 | 0.467 |
| bengal_cat | 295 | 0.751 | 0.695 | 0.722 |
| birman_cat | 62 | 0.316 | 0.484 | 0.382 |
| british_shorthair_cat | 94 | 0.430 | 0.362 | 0.393 |
| cornish_rex_cat | 34 | 0.636 | 0.618 | 0.627 |
| devon_rex_cat | 27 | 0.457 | 0.593 | 0.516 |
| himalayan_cat | 165 | 0.466 | 0.327 | 0.384 |
| maine_coon_cat | 202 | 0.464 | 0.545 | 0.501 |
| manx_cat | 270 | 0.364 | 0.296 | 0.327 |
| norwegian_forest_cat | 126 | 0.475 | 0.444 | 0.459 |
| oriental_shorthair_cat | 73 | 0.553 | 0.288 | 0.378 |
| persian_cat | 441 | 0.764 | 0.726 | 0.744 |
| puspin_cat | 10 | 0.265 | 0.900 | 0.409 |
| ragdoll_cat | 314 | 0.546 | 0.510 | 0.527 |
| russian_blue_cat | 202 | 0.639 | 0.832 | 0.723 |
| savannah_cat | 19 | 0.625 | 0.789 | 0.698 |
| scottish_fold_cat | 98 | 0.647 | 0.765 | 0.701 |
| siamese_cat | 307 | 0.710 | 0.638 | 0.672 |
| sphynx_cat | 72 | 0.843 | 0.819 | 0.831 |
| turkish_angora_cat | 92 | 0.346 | 0.500 | 0.409 |
