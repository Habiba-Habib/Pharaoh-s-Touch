# Pharaoh's Touch — Step 1 Architecture

## Scope and status

Step 1 establishes an independently runnable Python gesture service and prepares, but does not create, a Unity project. UDP communication, the museum experience, narration playback, 3D assets, and augmented reality are planned work rather than implemented features.

## Components

### Python gesture service

`python_gesture_service/main.py` owns webcam capture, MediaPipe Hands inference, landmark visualization, and the preview window. `gesture_detection.py` is a camera-independent classifier for `PINCH`, `OPEN_PALM`, `POINT`, `TWO_FINGERS`, and `IDLE`. Keeping classification separate allows unit tests and later threshold tuning from HCI evaluation.

The original prototype scripts remain at the repository root as preserved references. They are not imported by the new service, so their pinch, swipe, rotation, and zoom demonstration continues to work independently.

### Planned Unity application

Unity Hub will later create the real project in `unity_museum/`. The prepared `Assets/PharaohsTouch/` hierarchy reserves locations for C# scripts, 3D models, materials, prefabs, narration audio, and optional AR resources. No `.unity`, `.meta`, package manifest, or project settings files have been fabricated.

### Future UDP boundary

A later step can add a localhost UDP sender to Python and receiver to Unity. Suggested messages are versioned JSON datagrams containing a gesture, confidence, timestamp, and normalized hand position. Unity should treat input as transient, validate message versions, apply timeouts, and return to `IDLE` when messages stop. Network code is intentionally absent in Step 1.

### Artifact content and narration

`content/artifacts.json` is the draft content source. Each stable artifact ID maps display text, facts, a planned Unity model path, English/Arabic audio paths, and an English narration script. All current historical claims are explicitly unverified, and all media paths are placeholders. Academic review and asset licensing must precede publication.

Narration recordings will live under `content/audio/en/` and `content/audio/ar/`; Unity-ready copies can later be imported through Unity into `Assets/PharaohsTouch/Audio/`. The JSON remains the content manifest rather than embedding audio.

### Optional marker-based AR

Marker-based AR is a future enhancement behind a separate Unity integration layer. It may use a supported Unity XR/AR package and image targets, but technology selection, markers, permissions, device testing, and tracking behavior are outside Step 1. The desktop gesture service must remain usable without AR.

## Intended data flow

`Webcam -> OpenCV frame -> MediaPipe landmarks -> GestureClassifier -> preview now / UDP later -> Unity interaction -> artifact content + narration`

## HCI considerations for later steps

- Calibrate thresholds with multiple users, hand sizes, handedness, lighting conditions, and camera positions.
- Add gesture dwell/debouncing and clear visual feedback before gestures trigger museum actions.
- Preserve keyboard/mouse alternatives and provide captions for narration.
- Avoid relying on color alone; support Arabic layout and readable contrast.
- Log only interaction events needed for evaluation, never raw camera frames by default.
