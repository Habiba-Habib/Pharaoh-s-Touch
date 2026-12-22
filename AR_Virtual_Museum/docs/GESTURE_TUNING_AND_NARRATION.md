# Gesture controls and narration

Point at an exhibit to highlight it, then pinch to open its details. Release the pinch before selecting again. A closed fist closes details. Thumbs up plays the selected guide and thumbs down stops it. An open-palm swipe in the details view highlights the adjacent exhibit for pointing and pinching.

## Sensitivity

- `python_gesture_service/pointer_filter.py` contains the pointer time constant, dead zone and maximum step. Smaller time constants respond faster. Screen coordinates use a bottom-left origin after the camera image is mirrored.
- `Assets/Scripts/GestureMotion.cs` contains the steering dead zone, turn speed, turn acceleration, and walking acceleration and deceleration.
- The `GestureMuseumBridge` Inspector exposes inspection rotation speed and smoothing, target stability and selection cooldown. These settings are separate from pointer filtering.
- `gesture_detection.py` contains pose thresholds. `main.py` stabilizes pose changes across frames.

## Narration

Edit `Assets/Resources/Narration/catalog.json` for exhibit text. The Unity detail panel and audio transcript read these entries. After editing, regenerate the clips on Windows from the project folder with:

```powershell
powershell -ExecutionPolicy Bypass -File .\tools\build_narration_audio.ps1
```

The script uses the installed Windows speech voice. Supply `-Voice` to select an installed voice. The generated manifest records the input text and clip sizes. Commit the updated catalog, clips and manifest together.

## Validation

Run `python -m unittest discover -s tests -v` from the project folder. In Unity Play mode, check pointing, pinch and release, thumbs up and down, switching exhibits, pointer direction at screen edges, tracking loss and recovery, walking and turning. Press F8 to inspect the third-person visitor and its walking animation. Check appearance and frame rate on the target laptop with the webcam running.

The visitor uses lightweight procedural geometry and animation on the existing avatar. A professionally rigged, licensed character can be substituted later if a higher level of realism is needed.
