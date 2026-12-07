Purrscan ML integration

Camera Capture now runs cat_detector.onnx, then cat_breed.onnx only if cat score >= 0.65.
Breed scores below 0.55 display an uncertain result. These thresholds are initial settings, not calibrated probabilities.
The 21 labels retain their original JSON order. Both models include normalization; feed RGB [0,255], NHWC [1,224,224,3].
Original .keras files are preserved.

Press Play, Start, Capture. Results appear above the photo. Retake clears the result.
Purrscan > Validate ML Models runs the editor smoke check and writes unity-validation.txt.
Gallery code can call PurrscanML.Scan(readableTexture, false); no gallery picker is implemented here.
BreedRecognized(label, score, fromCamera) is available for a future CatDex integration.

Detector output is interpreted as P(notcat), consistent with alphabetical labels [cat,notcat]. The Keras archive does not contain class names; this remains an assumption supported by a flower sample, not proven metadata.
Smoke check with original exported weights: cat score ~0.716, dog score ~0.805 (FALSE POSITIVE), flower score ~0.0325.
The cat image is from the stated breed dataset and may have been used during training; it is only an integration check, not independent accuracy evaluation.
Training data needs dogs and other difficult negatives plus a held-out evaluation set before reporting accuracy. Do not claim this integration fixes the trained model's accuracy.

Export verification: ONNX Runtime vs original Keras on the same random RGB tensor:
detector maximum absolute error 5.96e-8, breed 1.19e-7.
Re-export: Python 3.11, tensorflow==2.21.0 keras==3.15.1 tf2onnx==1.17.0 onnxruntime==1.31.1 numpy==2.4.6; run export_models.py from this folder.
Android device performance, camera orientation and prediction quality need device testing. Inference currently uses the CPU for broad compatibility and can briefly pause the UI.

Smoke images:
cat: https://raw.githubusercontent.com/AtharvaTaras/Cat-Breeds-Dataset/main/images/abyssinian_cat/000.png
dog: https://raw.githubusercontent.com/pytorch/hub/master/images/dog.jpg
flower: https://storage.googleapis.com/download.tensorflow.org/example_images/592px-Red_sunflower.jpg
