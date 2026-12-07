# Purrscan presentation and defense guide

Use these as speaking cues; explain the application in your own words. Proposed speaking assignments are rehearsal choices, not claims about past contributions.

## Twenty-minute plan

| Time | Speaker | Topic |
| --- | --- | --- |
| 0:00–3:00 | Gio | Introduction, problem, objectives, project overview |
| 3:00–6:00 | John Mark | Technologies, dataset sources, preparation and split counts |
| 6:00–10:00 | Gio | Two-model pipeline, preprocessing, ONNX integration and evaluation |
| 10:00–13:00 | Lord John Christian | Live demonstration: image input, review, prediction, confirmation and CatDex |
| 13:00–15:00 | Lord John Christian | Limitations, feedback workflow, conclusion |
| 15:00–20:00 | All members | Questions and answers |

## Opening

Good day. We are Gio M. Mantua, John Mark Purog, and Lord John Christian Sanchez. Our project is Purrscan, a Unity application that suggests possible cat categories from photographs and lets users explore breed information and build a CatDex. We will explain how we developed the recognition pipeline, present the recorded evaluation, and demonstrate the working application.

## Questions you should be able to answer

**What problem does Purrscan address?** Identifying possible cat breeds from appearance can be difficult. Purrscan makes visual suggestions accessible and connects them to educational breed profiles and a collection experience. Appearance cannot establish ancestry.

**Why two models?** The first checks whether the whole image appears to contain a cat. Only images passing its threshold go to the model that ranks the 21 supported cat categories. The first model does not draw a bounding box.

**What is the machine learning architecture?** The saved original models use frozen MobileNetV2 feature extraction, pooling, dropout and classification heads. The detector has one sigmoid output; breed classification has 21 softmax outputs. The expanded run compared four heads over frozen features and selected a validation winner. Check the recorded run when discussing the updated head rather than assuming every original setting was unchanged.

**What do Colab, Keras and ONNX each do?** Colab was the development environment; TensorFlow/Keras defines and trains the networks and saves `.keras` files. ONNX carries the exported computation into Unity AI Inference. The application executes those models locally on CPU.

**How is input prepared?** A selected image is resampled to 224 × 224 RGB. Unity supplies float pixels in 0–255 with shape `[1,224,224,3]`; the models already contain normalization. Rectangular inputs can be stretched.

**Where did the data come from?** The team identified Atharva Taras's Cat Breeds Dataset and the images.cv cats category. Additional source URLs and exact subsets still need to be listed. The combined expanded run retained 27,376 training, 3,444 validation, and 3,414 test images; these are not the counts of either source alone.

**How did you evaluate the classifier?** The recorded updated breed classifier obtained 56.6% top-1, 82.5% top-3, and 0.547 macro F1 on the combined 3,414-image test set. Top-1 requires the highest-ranked label to match; top-3 accepts the true label anywhere in the first three. Macro F1 gives each category equal weight. These are recorded results rather than an evaluation rerun for this submission.

**What are the default thresholds?** The code uses 0.65 for the cat score and 0.55 for the breed score. Below the breed threshold, it shows an uncertain result. A model score is not a calibrated probability of ancestry.

**How did you check conversion?** The saved expanded report records Keras/ONNX score agreement across 12 real images and a separate Unity parity check. Matching calculations verifies conversion on tested inputs; it does not prove general recognition accuracy.

**Does user confirmation improve the model immediately?** No. Confirmation stores local examples. The team must export, review, retrain offline, evaluate, and deploy an updated model to change predictions.

**What are the main limitations?** Only 21 categories are supported; mixed or unknown cats can receive an incorrect supported category. The cat detector accepted a dog in a saved smoke test. Dataset labels/provenance and split independence have limitations. The model-update record does not document physical-device testing.

**What would you improve next?** Improve the cat/not-cat dataset and evaluation, review questionable labels and source records, add independent test images, assess score calibration, and test rebuilt applications on actual devices.

## Demo rehearsal

Test camera and gallery permissions before presenting. Have a clear cat image and a non-cat image ready. Show crop/quality advice, ranked suggestions, and uncertainty handling honestly. Explain that confirmation saves a local example and that gallery uploads do not qualify as camera discoveries for CatDex. Check scan history and a breed profile. Keep a backup recording available if live screen sharing fails, while preparing the live prototype as the primary demonstration.
