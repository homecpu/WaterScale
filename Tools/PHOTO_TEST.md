# Photo Detection Verification

This version runs YOLO on a computer to process a photo. Unity loads the detection results and displays the photo, bounding boxes, classes, and existing water-use data.
Start by verifying the results in Unity's Game view. Live Quest camera input, headset spatial UI, and on-device inference have yet to be integrated into this photo workflow.

## 1. Generate Detection Results

Use Python 3.10 or later. Open a terminal in the project directory and run the following commands.

    python3 -m venv .venv-photo
    source .venv-photo/bin/activate
    python -m pip install -r Tools/requirements-photo.txt
    python Tools/detect_photo.py "/full/path/to/photo.jpg"

The first run downloads the YOLO11n model and requires an internet connection. Start with a clear photo of an apple or pizza.
The script corrects the orientation of phone photos and writes photo.jpg and detections.json to Assets/StreamingAssets/PhotoDetection.
Unity displays the same processed photo.

With the current class mapping, the default COCO model supports Apple and Pizza.
Cups are excluded from the Coffee mapping, and bottles are excluded from the Beer mapping.
For other classes, train a detection model using these label names.

apple, beef, beer, chocolate, coffee, eggs, pasta, pizza, rice, tofu

To use an existing custom model, run the following command.

    python Tools/detect_photo.py "/path/to/photo.jpg" --weights "/path/to/model/best.pt"

## 2. Verify in Unity

1. Add this project in Unity Hub and open it with version 6000.6.7f1.
2. Wait for the import to finish and check the Console for compilation errors.
3. Select WaterVis > Create Photo Detection Scene from the menu. Save the existing scene when prompted.
4. Click Play and view the photo in the Game view.
5. An apple should display Apple, its confidence score, and 822 L (per kg). A pizza should display Pizza and 1259 L (per pizza).
6. Compare the bounding boxes with the objects in the photo. Run the script again with a photo containing no target objects, stop Play mode, then enter Play mode again and check for 0 detections.
7. If the result is 0, check whether the photo contains a supported class and whether the object is too small or occluded. A result of 0 reflects the model's output. One photo is insufficient to verify recognition across all classes.

Values such as 822 L use the existing demonstration data and units in DataManager.
Object weight is not estimated from the photo. The project authors should verify the data itself.

## Future Quest 3 Integration

Keep the mapping from detected classes to WorldObject. Add PassthroughCameraAccess and Unity Inference Engine for real-time inference to replace the offline JSON input.
The current photo preview uses screen-space UI. Quest world-space UI and the Quest 3 camera workflow require separate implementation and testing on a physical headset.

## Egg Detection Option

First, install the text-encoding dependency in the activated virtual environment.

    python -m pip install 'git+https://github.com/ultralytics/CLIP.git'

For live detection, run the following command.

    python Tools/live_camera.py --eggs

For photo detection, run the following command.

    python Tools/detect_photo.py "/path/to/egg-photo.jpg" --eggs

The first launch downloads YOLO-World and the text-encoding model. Allow initialization to finish.
The --eggs mode uses three text classes, apple, pizza, and egg. The egg label maps to the existing Eggs class.
Omitting --eggs keeps the original model behavior. When combining --eggs with --weights, provide a YOLO-World model.
The existing Unity scene, service address, and Quest APK can be reused. After changing the photo, stop Play mode and enter it again.
Test with a whole egg in its shell, different backgrounds and distances, and scenes containing no eggs to check for missed detections and false positives.
Accuracy has yet to be verified with your physical eggs. The larger model may also reduce the real-time frame rate on a Mac.

## Table and computer detection

Restart the camera service to load the added categories.

    python Tools/live_camera.py --eggs

The YOLO-World mode now includes apple, pizza, egg, table, laptop, computer monitor,
and desktop computer. Laptop, computer monitor and desktop computer map to Computer.
Without --eggs, the default COCO model supports dining table and laptop, mapped to
Table and Computer. The COCO tv category is excluded because it may represent a television.
Photo detection uses the same mapping and supports --eggs.
Table and Computer display "Water data unavailable" until water-use data is defined.
Recognition accuracy for your physical table and computer requires testing.
