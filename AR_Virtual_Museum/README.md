# Pharaoh's Touch: Gesture-Controlled Interactive 3D Egyptian Museum

This workspace contains the working HCI prototype for **Tutankhamun's Treasure Room**: a Unity 6.3 LTS URP museum scene controlled by a Python 3.11 OpenCV/MediaPipe hand-tracking service. Python sends gesture and pointer messages to Unity over localhost TCP port `5055`.

See `docs/PROJECT_STRUCTURE.md` for the current file-by-file structure, including which folders are required, generated, legacy, or optional.

## Repository layout

- `python_gesture_service/` - active webcam, gesture-classification, simulator and TCP client code
- `tests/` - Python gesture-classifier unit tests
- `unity_museum/Virtual_Museum/` - active Unity 6.3 LTS URP project
- `unity_museum/Virtual_Museum/Assets/Scenes/TutankhamunGallery.unity` - main museum scene
- `content/artifacts.json` - preserved Step 1 draft content; not the Unity scene's live exhibit database
- `docs/` - architecture, source notes and project-structure documentation
- `output/pdf/` - generated technical report
- `camera_test.py`, `hand_tracking.py`, `gesture_control.py` - preserved legacy Python prototypes; not used by the Unity connection

## Windows 11 installation (PowerShell)

Install 64-bit Python 3.11 and ensure the Windows `py` launcher is available. In PowerShell, run exactly:

```powershell
cd "D:\Habiba\AR_Virtual_Museum"
py -3.11 -m venv .venv
Set-ExecutionPolicy -Scope Process -ExecutionPolicy Bypass
.\.venv\Scripts\Activate.ps1
python -m pip install --upgrade pip
python -m pip install -r requirements.txt
```

In Windows 11, allow camera access under **Settings > Privacy & security > Camera**, including access for desktop apps. Close Teams, Zoom, or other software if it has exclusive control of the webcam.

## Run the Python gesture service

From the activated environment and repository root:

```powershell
python -m python_gesture_service.main
```

Hold one hand in view. The preview reports `PINCH`, `OPEN_PALM`, `POINT`, `TWO_FINGERS`, or `IDLE`. Press `Q` or `Esc` to exit. If the intended camera is not index 0:

```powershell
python -m python_gesture_service.main --camera 1
```

The original prototype remains available separately:

```powershell
python gesture_control.py
```

## Validate Step 1

```powershell
python -m compileall -q python_gesture_service tests
python -m unittest discover -s tests -v
python -m json.tool content\artifacts.json > $null
```

These checks validate syntax, classifier behavior, and JSON syntax. They do not prove camera access, gesture accuracy with real users, or Unity integration.

## Open the Unity project

In Unity Hub, open `D:\Habiba\AR_Virtual_Museum\unity_museum\Virtual_Museum` with Unity 6.3 LTS. Open `Assets/Scenes/TutankhamunGallery.unity`. Do not create a second Unity project.

## Stage 5: Unity TCP gesture connection

The Unity project now lives at `unity_museum\Virtual_Museum`. Its gesture server listens only on `127.0.0.1:5055` and receives one JSON object per line. No firewall exposure or third-party networking package is required.

1. Open `Assets/Scenes/TutankhamunGallery.unity` in Unity and wait for compilation.
2. If the integration object is absent, run **Tools > Pharaoh's Touch > Build Stage 5 Gesture Integration**.
3. Enter Play mode. The upper-left status panel should say `HAND TRACKING DISCONNECTED`.
4. In an activated Python 3.11 environment, run:

```powershell
cd "D:\Habiba\AR_Virtual_Museum"
.\.venv\Scripts\Activate.ps1
python -m python_gesture_service.main
```

Unity can start before or after Python; the client retries automatically. Use `--camera 1` for a second webcam. Point to target an exhibit, pinch to select, move a pointing finger horizontally to rotate, move two raised fingers vertically to zoom, swipe an open palm to navigate, use thumbs up for assigned audio, and use a closed fist to return to the gallery.

To test Unity without a webcam:

```powershell
python -m python_gesture_service.simulate
```

Simulator commands are `p` select, `a`/`d` rotate, `+`/`-` zoom, `n`/`b` next/previous, `u` audio, `f` return, and `q` quit. Selection uses the screen centre, so aim the Unity camera at an exhibit first.

If connection fails, confirm Unity is in Play mode, port 5055 is free (`Get-NetTCPConnection -LocalPort 5055`), and both applications are running under the same Windows account. Restarting either side is safe.
