# Pharaoh's Touch

**Pharaoh's Touch** is a gesture-controlled 3D virtual museum focused on six artifacts associated with Tutankhamun. A Python webcam service uses OpenCV and MediaPipe to track one hand, classify gestures, and send normalized pointer and motion data to a Unity application over a local TCP connection.

## Features

- Interactive Unity 6 museum gallery with first- and third-person navigation
- Real-time hand tracking using MediaPipe's 21 hand landmarks
- Gesture-controlled menus, artifact selection, inspection, rotation, zoom, navigation, and narration
- Six narrated exhibits: Canopic Chest, Funerary Bed, Golden Mask, Golden Throne, Meteoric-Iron Dagger, and Ushabti Figure
- Pre-generated WAV narration clips and local JSON exhibit catalogs
- Mouse and keyboard controls as an accessibility and testing fallback
- Automatic webcam-service startup when the main Unity scene enters Play mode

## System workflow

```text
Webcam
  -> OpenCV frame capture
  -> MediaPipe hand landmarks
  -> Python gesture classification and stabilization
  -> newline-delimited JSON over 127.0.0.1:5055
  -> Unity GestureTcpServer
  -> GestureMuseumBridge
  -> museum UI, navigation, inspection, and audio
```

Python is the TCP **client**. Unity's `GestureTcpServer` is the TCP **server/listener**.

## Gestures

| Gesture | Main action |
|---|---|
| Point | Move the on-screen pointer and highlight targets |
| Pinch | Select buttons, open pages, or inspect an artifact |
| Point and move horizontally | Rotate an artifact during inspection |
| Two fingers and move vertically | Zoom during inspection |
| Open palm | Navigate using palm movement/steering; right swipe changes artifacts where supported |
| Thumbs up | Start the selected narration/audio guide |
| Thumbs down | Stop narration |
| Closed fist | Close or return to the gallery |

## Repository layout

The active source is inside [`AR_Virtual_Museum/`](AR_Virtual_Museum/):

- `python_gesture_service/` — webcam capture, gesture recognition, pointer filtering, palm movement, and TCP client
- `unity_museum/Virtual_Museum/` — the Unity project
- `tests/` — Python unit tests for gesture and motion logic
- `content/` — artifact content and JSON data
- `docs/` — architecture and implementation documentation
- `tools/` — narration catalog/audio build utilities

The main Unity scene is:

```text
AR_Virtual_Museum/unity_museum/Virtual_Museum/Assets/Scenes/TutankhamunGallery.unity
```

## Requirements

- Windows 10 or 11
- Unity `6000.3.29f1` (Unity 6.3 LTS)
- 64-bit Python 3.11
- A webcam
- Unity Hub

## Python setup

From the repository root in PowerShell:

```powershell
cd .\AR_Virtual_Museum
py -3.11 -m venv .venv
Set-ExecutionPolicy -Scope Process -ExecutionPolicy Bypass
.\.venv\Scripts\Activate.ps1
python -m pip install --upgrade pip
python -m pip install -r requirements.txt
```

Allow desktop applications to access the camera in **Windows Settings > Privacy & security > Camera**. Close other applications that may be using the webcam.

## Run the project

1. In Unity Hub, add and open:

   ```text
   AR_Virtual_Museum/unity_museum/Virtual_Museum
   ```

2. Use Unity Editor version `6000.3.29f1`.
3. Open `Assets/Scenes/TutankhamunGallery.unity`.
4. Enter Play mode.

The Editor-only `GestureWebcamLauncher` starts the Python service automatically from `AR_Virtual_Museum/.venv`. Unity may also start before Python because the TCP client reconnects automatically.

To run the service manually:

```powershell
cd .\AR_Virtual_Museum
.\.venv\Scripts\Activate.ps1
python -m python_gesture_service.main
```

Use `--camera 1` if the correct webcam is not camera 0. Press `Q` or `Esc` in the webcam window to stop the service.

## Test without a webcam

Enter Play mode in Unity, then run:

```powershell
cd .\AR_Virtual_Museum
.\.venv\Scripts\Activate.ps1
python -m python_gesture_service.simulate
```

## Run Python tests

```powershell
cd .\AR_Virtual_Museum
.\.venv\Scripts\Activate.ps1
python -m unittest discover -s tests -v
```

## Important implementation files

- `python_gesture_service/main.py` — webcam loop, MediaPipe processing, stabilization, and message sending
- `python_gesture_service/gesture_detection.py` — static hand-pose classifier
- `python_gesture_service/tcp_client.py` — reconnecting TCP client and JSON message format
- `python_gesture_service/pointer_filter.py` — smooths the hand pointer
- `python_gesture_service/palm_walk.py` and `palm_steering.py` — palm navigation behavior
- `Assets/Scripts/GestureTcpServer.cs` — Unity TCP listener
- `Assets/Scripts/GestureMuseumBridge.cs` — maps gestures to Unity actions and UI interaction
- `Assets/Scripts/GestureWebcamLauncher.cs` — automatically starts/stops the webcam service in Editor Play mode
- `Assets/Scripts/MuseumInteractionController.cs` — central artifact interaction logic
- `Assets/Scripts/MuseumVisitorMenu*.cs` — home, collection, audio, help, and practice interfaces

For more detail, see the [project README](AR_Virtual_Museum/README.md), [project structure](AR_Virtual_Museum/docs/PROJECT_STRUCTURE.md), and [gesture tuning notes](AR_Virtual_Museum/docs/GESTURE_TUNING_AND_NARRATION.md).

## Notes

- The webcam feed remains local and is not transmitted to an external service.
- Unity display/audio provides feedback to the visitor; there is no Unity-to-Python network feedback channel.
- Artifact models and textures retain their attribution files under the Unity `Assets/Artifacts/` folders.

