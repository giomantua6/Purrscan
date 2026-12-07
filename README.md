# Purrscan — Cat Breed Recognition and CatDex

Purrscan is a Unity application that suggests possible cat categories from photographs, provides breed information, and lets users build a personal CatDex. Two neural networks run locally in the application through Unity AI Inference.

Final project for **CPE ELEC 1**, first semester, AY 2026–2027.

GitHub repository: https://github.com/giomantua6/Purrscan

## Team

- Gio M. Mantua
- John Mark Purog
- Lord John Christian Sanchez

## Features

- Camera capture and gallery upload, with optional crop and photo-quality advice.
- Whole-image cat/not-cat classification followed by classification into 21 supported categories.
- Ranked breed suggestions, breed information, and comparison.
- CatDex discoveries from confirmed camera captures and local scan history.
- Locally saved feedback that can be exported for later offline retraining.
- Interactive cat companion, appearance and accessibility settings.

Predictions are visual suggestions. They do not establish pedigree or genetic ancestry. User confirmation saves feedback; it does not immediately retrain the model.

## Run the project

1. Clone this repository or download and extract its ZIP.
2. Install **Unity Editor 6000.4.5f1**, as recorded in `ProjectSettings/ProjectVersion.txt`, through Unity Hub.
3. Add the repository folder as a project in Unity Hub. Allow package restoration and asset import to finish; Git is needed for Git-hosted packages.
4. Open `Assets/Scenes/MainMenu.unity` and enter Play mode. `SampleScene` is also enabled in Build Settings.
5. Use a gallery image or an available camera to test scanning. For a phone build, install the relevant Unity platform modules, configure permissions, and verify the build on the target device.

The runtime model files are `Assets/Resources/PurrscanML/cat_detector.onnx`, `cat_breed.onnx`, and `breed_labels.json`. Raw training datasets and generated Unity folders are excluded from version control. They are unnecessary for normal inference.

## Recognition method

`Assets/PurrscanML.cs` resamples an image to 224 × 224 RGB and supplies float32 pixels in the range 0–255 as an NHWC tensor `[1,224,224,3]`. Normalization is embedded in the models. Both inference workers use the CPU backend.

The cat/not-cat model uses a MobileNetV2 backbone and sigmoid output. The default code interprets the output as a not-cat score and calculates `catScore = 1 - output`. Images below the default cat threshold of 0.65 do not proceed to breed classification. This classifier does not return bounding boxes.

The breed model returns 21 softmax scores, ranked into the top three suggestions. The default breed threshold is 0.55. Preserve the output label order in `breed_labels.json` when replacing a model. Models were developed with TensorFlow/Keras and converted to ONNX for Unity.

## Recorded evaluation

The November 18, 2026 expanded-training report records 27,376 training images, 3,444 validation images, and 3,414 test images: **34,234 retained images** in total.

| Breed-classifier metric, combined test set | Previous model | Updated model |
| --- | ---: | ---: |
| Top-1 accuracy | 44.1% | 56.6% |
| Top-3 accuracy | 69.9% | 82.5% |
| Macro F1 | 0.451 | 0.547 |

These are existing recorded results, not a new evaluation run. They measure breed classification and exclude cat-detector errors. Read the [full results and limitations](MLTraining/expanded_breeds_20261118/RESULTS.md) and [deployment record](MLTraining/expanded_breeds_20261118/deployment.json).

The retained cat detector incorrectly accepts the saved dog smoke-test image. Dataset labels and source separation have limitations, and model scores are not calibrated ancestry probabilities. The recorded model deployment was checked in the Unity Editor; that record says no APK rebuild or physical-device test was performed for the update.

## Dataset sources

See [DATASETS.md](DATASETS.md) for the two sources identified by the team, attribution, and remaining provenance gaps. The complete list of additional online or collected sources has not yet been supplied.

## Project structure

| Location | Purpose |
| --- | --- |
| `Assets/` | Unity scripts, scenes, interface assets, and model files |
| `Packages/` | Unity package manifest and lock file |
| `ProjectSettings/` | Editor version and project settings |
| `MLTraining/` | Dataset preparation, training scripts, and recorded evaluation reports |
| `MLValidation/` | Export script and existing validation records |
| `docs/` | Presentation guide, submission checklist, and supplied slides |

## Training and reproduction

Read `MLTraining/README.txt` and `MLTraining/expanded_breeds_20261118/README.txt` before retraining. The expanded run has a `requirements-lock.txt`. Original data, local environment paths, feature caches, and duplicate checkpoints are excluded; a fresh clone alone cannot reproduce training. The training scripts contain local assumptions that must be adapted to your dataset location. Keep train, validation, and test cats separated and review labels before training.

## Final presentation

The supplied presentation is in [docs/Purrscan_Project.pptx](docs/Purrscan_Project.pptx). See the [presentation guide](docs/PRESENTATION_GUIDE.md) and [submission checklist](docs/SUBMISSION_CHECKLIST.md). The slides need the corrections listed in that checklist before submission.

Confidential individual peer contribution forms are submitted directly to the instructor and are excluded from this repository.

## Third-party materials

Dataset and third-party asset rights remain with their respective owners. Source links do not establish permission for every image or asset. No project-wide license has been assigned by this setup.
