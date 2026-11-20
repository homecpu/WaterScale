# Quest 3 camera detection over USB

This mode captures the Quest 3 front camera, uploads JPEG frames to Mac YOLO,
and shows returned annotated frames in the headset panel. It requires the USB cable.
The model runs on Mac. Labels are drawn on the returned camera image.
Physical-world 3D labels and on-headset inference are future work.

1. Wait for Unity to install Meta MRUK 209 and its Core SDK dependencies.
2. In Unity choose WaterVis > Create Quest 3 Detection Scene.
   This creates QuestDetection.unity from your existing LiveCamera scene and selects
   only the Quest scene for building. It sets the server to http://127.0.0.1:8765.
3. Stop the old live_camera.py service with Ctrl+C. In the project directory run:

       ./.venv-photo/bin/python3 Tools/quest_server.py --eggs

   Wait for "Ready". This service receives Quest uploads and does not open the Mac camera.
4. Connect Quest by USB, authorize USB debugging, and run:

       "/Applications/Unity/Hub/Editor/6000.6.7f1/PlaybackEngines/AndroidPlayer/SDK/platform-tools/adb" reverse tcp:8765 tcp:8765

5. Build And Run the Android/Quest project. Allow headset camera access in the headset.
6. Look at an apple, egg, table or computer. The panel should show the headset camera
   view, boxes, confidence and available water data. The source label reads "Quest 3 camera".
   Move your head and verify the image follows the headset view.
7. Terminal "Quest frame ..." messages confirm uploaded images are being processed.

Horizon OS v74+ and Quest 3/3S are required. Camera permission is declared at build
time and requested at runtime. A denied permission or missing USB reverse is shown
in the panel. Retry USB reverse after unplugging the headset. Rebuild after scene changes.

If using Wi-Fi instead, start the server with --host 0.0.0.0 and set the viewer's
server URL to your Mac's local IP. USB mode needs no Wi-Fi or internet after model setup.

## Passthrough and WaterVis rendering

The Quest uploader now enables an OVRPassthroughLayer, clears the main camera with
transparent alpha, and hides the diagnostic video panel by default.
Set QuestCameraUploader.showCameraPreview to true to inspect the processed camera view.
The status text still displays detected classes and existing water data.

QuestDetectionResults on the uploader object exposes Current and ResultsUpdated.
Each DetectedWorldObject includes Type (WorldObject), Confidence, normalized ImageBounds,
WorldRay, HasWorldPosition, and WorldPosition.
The camera pose is saved before upload so a returned detection uses the capture pose.

A renderer can subscribe in OnEnable and unsubscribe in OnDisable:

    public QuestDetectionResults source;

    private void OnEnable() => source.ResultsUpdated += RenderDetections;
    private void OnDisable() => source.ResultsUpdated -= RenderDetections;

    private void RenderDetections(System.Collections.Generic.IReadOnlyList<DetectedWorldObject> items)
    {
        foreach (var item in items)
        {
            if (!item.HasWorldPosition) continue;
            // Reuse or update the WaterVis visualization for item.Type at item.WorldPosition.
        }
    }

WorldPosition is valid only when the ray hits a Unity collider in placementLayers.
A passthrough image alone does not provide physical-object colliders.
For physical-world placement, supply scanned scene surface colliders or integrate a
depth raycast. A surface hit locates the ray on that surface and may be behind the object.
Check HasWorldPosition before placing a visualization.
There is no persistent object ID or instance tracking yet. Results and onObjectDetected
are emitted per response. Reuse visual objects rather than spawning one on every event.
Empty results, connection failures, pausing, and stale results clear the published list.

After this update, stop and restart quest_server.py and rebuild QuestDetection.
Verify the room remains visible outside the status text. Look at a supported object
and check its class in the status text. Rotate your head to verify passthrough is live.
Spatial placement must be checked separately against a real surface before acceptance.

## Detection boxes and cubes

QuestCameraUploader automatically adds DetectionVisuals at startup. Each target gets a
green outline and a uniform blue cube to the right of the outline. Markers are pooled,
updated per detection response, and hidden when detections disappear or become stale.
Cubes have no colliders so they cannot interfere with subsequent placement rays.
DetectionVisualAssets creates Resources materials to retain their shaders in device builds.
The default cube edge is 0.08 m. Without a valid scene collider hit, markers are projected
onto a plane approximately 2 m from the captured camera. This is an approximate overlay,
and lateral head movement can expose parallax error. Physical placement needs depth data.
Rebuild QuestDetection after this update. The existing quest_server.py can keep running.

## Chair detection

Chair is included in YOLO-World (--eggs) and default COCO label mapping.
Restart the Python detection service and rebuild the Quest app to add WorldObject.Chair.
Chairs use the same detection outline and uniform cube. Water data is unavailable.

## All water-data food classes

The existing --eggs switch now enables all ten WaterVis food classes:
apple, beef, beer, chocolate, coffee, egg, pasta, pizza, rice and tofu.
Table, laptop, computer monitor, desktop computer and chair remain enabled.
The same shared vocabulary is used by photo, computer-camera and Quest upload modes.
Restart quest_server.py --eggs to load the expanded vocabulary.
The default COCO model without --eggs retains its existing supported categories.

Food detections use the existing DataManager values and units. A generic cup is not
automatically classified as coffee, and a generic bottle is not automatically beer.
YOLO-World text prompts require real-object testing, especially for visually similar
drinks, packaged foods and tofu. Adding prompts does not establish recognition accuracy.
Water cubes still use the same uniform size rather than scaling by water volume.
