# WaterVis — Quest 3 Setup and Real-Time Detection Guide

This guide covers setup on macOS and Windows, deploying the Unity app to Quest 3, and running the current detection workflow.

## 1. What runs where

The Quest app displays the real environment using Passthrough. It captures images from the headset's front camera and sends them over USB to a Python YOLO service on the computer. The service returns detections, and Unity draws green bounding boxes and places a WaterCube beside each detected object.

Keep the computer, headset, USB cable, and Python service connected while testing. After dependencies and models have been downloaded, USB detection can run without Wi-Fi or internet.

Current detection classes are apple, beef, beer, chocolate, coffee, egg, pasta, pizza, rice, tofu, table, computer, and chair. Computer includes laptop, monitor, and desktop-computer prompts. The existing `--eggs` flag enables this full vocabulary.

Food classes use the project's existing demonstration water-use data. Tables, computers, and chairs display "Water data unavailable." Detected food classes now drive WaterVisualizer labels and internal cube scaling. The outer detection marker scale is 0.08.

## 2. Get the project

Clone the repository, or update your existing checkout after saving any local work.

    git clone https://github.com/homecpu/WaterVis.git

In an existing checkout, review local changes before pulling.

    git status
    git pull --ff-only

The project directory is the folder containing Assets, Packages, ProjectSettings, and Tools. Replace the example project paths below with your own checkout location.

Python virtual environments and downloaded models are excluded from Git. Each teammate needs to prepare these locally.

## 3. Install Unity and Android modules — both operating systems

Quest 3 runs an Android application. Android Build Support is required on both Windows and macOS.

1. Install Unity Hub and sign in.
2. In Hub, install Unity Editor **6000.6.7f1**, matching ProjectSettings/ProjectVersion.txt.
3. If that Editor is already installed, open **Installs → gear / three-dot menu → Add modules**.
4. Select **Android Build Support** and both child modules.
   - Android SDK & NDK Tools
   - OpenJDK
5. Finish installation.
6. Add the existing project through Unity Hub and open it.
7. Wait for package installation and asset import to finish. The project declares Meta MRUK and Core SDK dependencies through its package files.
8. Open **Window → General → Console** and check for red compilation errors.

Use the Android SDK, NDK, and JDK installed with this Editor. Their locations can be checked under External Tools in Unity Preferences or Settings. Enable the "installed with Unity" options where available.

### macOS

Install the Apple Silicon Editor on an Apple Silicon Mac, or the matching Intel Editor on an Intel Mac. A separate Oculus USB driver is not needed.

The default ADB executable for this project version is:

    /Applications/Unity/Hub/Editor/6000.6.7f1/PlaybackEngines/AndroidPlayer/SDK/platform-tools/adb

### Windows

Install the Windows Editor and the same three Android modules.

Install the [Oculus ADB Drivers](https://developers.meta.com/vr/downloads/package/oculus-adb-drivers/). Extract the download, locate usb_driver/android_winusb.inf, right-click it, and choose Install. On some Windows versions, use Show more options to reveal Install.

The default ADB executable is:

    C:\Program Files\Unity\Hub\Editor\6000.6.7f1\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe

If Unity is installed elsewhere, use its actual installation path.

See [Meta's official software setup](https://developers.meta.com/vr/documentation/unity/unity-software-setup/) for Android modules, Windows drivers, and device authorization.

## 4. Prepare the Quest 3

1. Finish the headset's initial setup and update Horizon OS. Passthrough camera access requires Quest 3/3S with Horizon OS v74 or later.
2. Ask the headset owner or administrator to confirm Developer Mode is enabled in the Meta Horizon mobile app.
3. If needed, the owner can open **Devices → Quest 3 → Headset Settings → Developer Mode**. A verified developer account is required.
4. Connect the headset to the computer with a USB data cable.
5. Keep the headset awake and look for **Allow USB debugging?**
6. Select **Always allow from this computer**, then Allow. Each teammate's computer needs its own authorization.

A file-transfer notification grants a different permission. USB debugging is confirmed by ADB showing the device state as `device`.

### Check the connection on macOS

Open Terminal and run:

    "/Applications/Unity/Hub/Editor/6000.6.7f1/PlaybackEngines/AndroidPlayer/SDK/platform-tools/adb" devices -l

### Check the connection on Windows

Open PowerShell and run:

    & "C:\Program Files\Unity\Hub\Editor\6000.6.7f1\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe" devices -l

Expected output contains a device serial number followed by `device`.

| ADB result | Next action |
| --- | --- |
| device | Proceed to deployment. |
| unauthorized | Put on the headset and approve USB debugging. Ask the owner to assist from the administrator profile if necessary. |
| No devices | Reconnect using a data-capable cable and another USB port. On Windows, check the driver installation. |
| offline | Reconnect the headset and restart it if the state persists. |

## 5. Prepare Python on your computer

Use a locally installed Python version compatible with PyTorch and Ultralytics. The original Mac test used Python 3.14 and produced a PyTorch compatibility warning. Python 3.11 is a conservative starting point for a new environment; the Windows workflow below still needs verification on your machine.

Create a new virtual environment on each computer. Recreate it after moving the checkout if its activation paths become invalid.

### macOS — Terminal

    cd "/path/to/WaterVis"
    python3 -m venv .venv-photo
    ./.venv-photo/bin/python3 -m pip install -r Tools/requirements-photo.txt
    ./.venv-photo/bin/python3 -m pip install "git+https://github.com/ultralytics/CLIP.git"

The CLIP install command requires Git. Install Apple's command-line developer tools if Git is unavailable.

    xcode-select --install

### Windows — PowerShell

Install Python and Git for Windows first. If Python 3.11 is installed, run:

    cd "C:\path\to\WaterVis"
    py -3.11 -m venv .venv-photo
    .\.venv-photo\Scripts\python.exe -m pip install -r Tools/requirements-photo.txt
    .\.venv-photo\Scripts\python.exe -m pip install "git+https://github.com/ultralytics/CLIP.git"

These commands call the virtual environment directly, so PowerShell activation-policy changes are unnecessary.

### Model downloads

The first YOLO-World launch may download detector weights and a CLIP text-encoding model. Allow initialization to finish. Downloads require internet access; subsequent runs reuse cached models.

When moving an existing project, check the Ultralytics weights directory if model downloads unexpectedly restart. Use the Python executable from your environment with:

    python -c "from ultralytics import settings; print(settings['weights_dir'])"

Replace `python` with the explicit virtual-environment executable used above. If it points to the previous checkout, update it to your current absolute weights directory:

    python -c "from ultralytics import settings; settings.update({'weights_dir': '/absolute/path/to/WaterVis/weights'})"

On Windows, an example path is `C:/Projects/WaterVis/weights`.

## 6. Configure Unity for the headset

1. Open **Edit → Project Settings → XR Plug-in Management**.
2. Select the **Android robot** tab.
3. Enable **Initialize XR on Startup** and **OpenXR**.
4. Enable the Meta Quest feature group / Meta Quest Support in the OpenXR settings.
5. Open **Project Validation**, select its Android tab, and inspect errors.
6. Resolve red errors using the relevant Fix buttons. Review optional warnings separately. The Hands Interaction Demo warning concerns the sample rather than the current detection UI.
7. Under **Player → Android → Other Settings**, use IL2CPP and ARM64.
8. In **File → Build Profiles**, activate Android or Meta Quest, depending on the options available in this Editor.
9. Open **Assets/Scenes/QuestDetection.unity**.
10. In Scene List, enable only QuestDetection for this test build.
11. Select the **Live Camera** object and locate its Quest Camera Uploader / Live Camera Viewer components.
12. For USB mode, set Server Url to `http://127.0.0.1:8765`.
13. Check that Visualization Prefab references `Assets/Prefabs/WaterParent.prefab`.
14. Save the scene.

The supplied scene already contains the Quest camera components. If the scene is missing, use **WaterVis → Create Quest 3 Detection Scene**.

The build hook declares headset camera permission. The uploader requests it at runtime and enables Passthrough. Unity's HTTP and Android Internet settings are configured for the local detection connection.

## 7. Start the Python detection service

Run this from the project directory in the first terminal. Keep that terminal running.

### macOS

    ./.venv-photo/bin/python3 Tools/quest_server.py --eggs

### Windows — PowerShell

    .\.venv-photo\Scripts\python.exe Tools/quest_server.py --eggs

Wait for a message similar to:

    Ready: POST headset JPEG to http://127.0.0.1:8765/detect

Use `quest_server.py` for the Quest camera workflow. The older `live_camera.py` reads the computer's webcam. Stop an old process with Ctrl+C before starting another service on port 8765.

## 8. Establish USB port forwarding

Open a second terminal. This connects port 8765 on the headset to the service on your computer.

### macOS

    "/Applications/Unity/Hub/Editor/6000.6.7f1/PlaybackEngines/AndroidPlayer/SDK/platform-tools/adb" reverse tcp:8765 tcp:8765

### Windows — PowerShell

    & "C:\Program Files\Unity\Hub\Editor\6000.6.7f1\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe" reverse tcp:8765 tcp:8765

Check the mapping by replacing the final arguments with `reverse --list`. The output should include `tcp:8765 tcp:8765`.

Repeat the forwarding command after reconnecting USB, restarting the headset, or restarting ADB. It is safe to repeat if the mapping already exists.

## 9. Build, install, and launch

1. In Build Profiles, select Quest 3 in **Run Device**. Click Refresh if needed.
2. Click **Build And Run**.
3. Save the APK in a Builds folder or outside the repository.
4. If Unity shows "Missing Project ID" and asks whether to continue without Unity services, choose Yes for this workflow.
5. Wait for the build, installation, and launch to complete.
6. Put on the headset and allow the app's **headset camera** permission.
7. If the app does not open automatically, find it in the headset's application library under **Unknown Sources**, or the installed-app section available in your OS version.

For subsequent tests with an unchanged APK, start the Python service, reestablish USB forwarding, and reopen the installed app. Unity can be closed once the app is installed.

See [Meta's deployment guide](https://developers.meta.com/vr/documentation/unity/unity-deploy-and-test/) and [camera API requirements](https://developers.meta.com/vr/documentation/unity/unity-pca-overview/).

## 10. Verify the result

1. Confirm that the real room is visible through Passthrough.
2. Look at a clear target such as an apple, chair, or computer.
3. Check that the frame number increases and the detected class appears.
4. Confirm a green bounding box and WaterCube appear beside the target.
5. Move the object or turn your head slowly and observe the markers updating.
6. Move the target out of view and check that its markers disappear.
7. Check the Python terminal for `Quest frame ...` messages and returned categories.

The cubes currently help check placement. They can be restyled or removed for the final visualization.

### Positioning and recognition limits

Without a valid Unity scene-collider hit, boxes and cubes are drawn on an approximate plane 2 m from the captured camera. Lateral head motion may expose misalignment. Accurate physical placement requires depth or scene geometry. Results use the camera pose captured before the network request, but inference and transmission still introduce delay.

WaterVisualizer currently scales the internal cube using liters / 1000, capped at maxSize, and shows a multiplier above the cap. This preserves the existing visualization convention and has not been calibrated to physical water volume. Existing food water values are demonstration data with different units.

Coffee, beer, chocolate, tofu, and other classes need testing with your actual items. A generic cup or bottle is insufficient evidence of its contents. Persistent object IDs and instance tracking are not implemented.

## 11. Troubleshooting

| Symptom | Check |
| --- | --- |
| Cannot connect to destination host | Confirm quest_server.py prints Ready, the USB cable remains attached, and reverse --list contains port 8765. Reapply reverse. |
| Service exits immediately | Read the terminal error. Check dependencies, the selected Python environment, model downloads, and whether another process owns port 8765. |
| python command not found | Call .venv-photo/bin/python3 on Mac or .venv-photo/Scripts/python.exe on Windows directly. |
| SSL certificate verification failure | The failure may be a model download. Check your Python certificate installation and configured weights path. Reuse verified cached models where available. Keep certificate verification enabled. |
| Headset camera permission missing | Allow the camera permission in the app's permission settings, then relaunch. |
| Room visible but no detections | Check terminal frame uploads, lighting, target size, supported class, and whether --eggs was used. |
| Status appears but no markers | Rebuild the latest QuestDetection scene and confirm detections include x, y, width, and height. Restart the latest quest_server.py. |
| Blue cube instead of WaterCube | Check the uploader's Visualization Prefab field, save the scene, and rebuild. |
| Markers are offset from the object | The fallback placement plane is approximate. Test head-on and avoid treating it as verified depth. |
| Run Device does not list Quest | Run adb devices -l, approve debugging, check the cable, and refresh Unity. Install the ADB driver on Windows. |
| A large camera video panel appears | Check Show Camera Preview on Quest Camera Uploader. It is disabled for the default Passthrough workflow. |

To verify the service alone, open `http://127.0.0.1:8765/health` in your computer browser. It should report "Quest headset upload." The sequence should increase while the headset is sending frames.

## 12. Finish a session

1. Close the headset app.
2. Press Ctrl+C in the service terminal.
3. Optionally remove the USB mapping with `adb reverse --remove tcp:8765`, using your system's full ADB path.
4. Disconnect the headset.

## 13. Rendering integration

QuestDetectionResults publishes Current and ResultsUpdated. DetectedWorldObject includes the WorldObject category, confidence, normalized image bounds, camera-space-derived world rays, capture orientation, and an optional collider-based world position.

DetectionVisuals subscribes to results and reuses markers. QuestCameraUploader passes its Visualization Prefab to that component. To change the final design, modify DetectionVisuals or connect another renderer to ResultsUpdated. Check HasWorldPosition before relying on WorldPosition.

## Validation status

The camera, USB upload, detection service, and Android compilation were exercised on the original Mac setup. Computer detection was confirmed from Quest uploads. The Windows instructions follow the official Unity/Meta setup and equivalent project commands; Windows deployment and all food-class recognition have yet to be verified on the teammate's hardware.

## Updated detection-to-visualization integration

Open QuestDetection and verify that the uploader's Visualization Prefab is WaterParent.
The uploader supplies this prefab to DetectionVisuals. Each instance gets its own
WaterVisualizer, initialized with the detected class's DataManager entry.
Food labels and internal cube sizes update with detections; the mesh rotates independently.
Table, Chair and Computer use a unit internal scale and a Water data unavailable label.
Outer placement follows the detection box. Existing collider-based/fallback-depth limits apply.

After updating these C# scripts and the prefab, rebuild the Quest app. Start
quest_server.py --eggs, authorize the USB device and apply adb reverse for port 8765.
Test Apple for label/size, Beef for capped size and multiplier, and Chair for the missing-data
state. Verify that multiple targets get separate visualizations and all disappear on a blank view.

## Controller selection and fixed visualization

DetectionVisuals now draws outlines during scanning and creates a water visualization
only after selection. Point either tracked Quest controller's visible ray at a detection
box until the outline turns yellow, then press that controller's index trigger.
Release before selecting again. Head gaze does not select objects.
If boxes overlap, the smallest containing box is selected.

The first selection creates one visualization approximately 0.6 m right, 0.2 m down,
and 1.5 m ahead of the user's position and horizontal facing direction at that moment.
Its world position remains fixed for the session. Selecting another detection updates
the same visualization's data. Losing detections or looking away keeps the selected cube.
Restarting the app resets this placement. It is session-local and has no saved spatial anchor.

For an explicit placement, add DetectionVisuals to the Live Camera object in QuestDetection,
assign its Source to QuestDetectionResults (add that component too if necessary), and
assign Display Anchor to an empty world-space GameObject at the desired location.
The uploader will reuse these components. The anchor pose is sampled on first selection.
The existing automatic setup works without manually adding these components.

Rebuild QuestDetection, start quest_server.py --eggs, and establish USB reverse.
Verify no cube appears before a trigger press, controller-ray yellow hover feedback, one cube after
selection, no movement when turning/walking, data changes when selecting another target,
and persistence when the selected object leaves view.
Controller tracking, trigger input, ray alignment and fixed placement require physical-device testing.
