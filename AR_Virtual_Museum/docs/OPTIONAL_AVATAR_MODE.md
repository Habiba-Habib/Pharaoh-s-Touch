# Optional Avatar Mode

Avatar Mode is an optional third-person layer in the existing `TutankhamunGallery` scene. It is disabled by default and does not replace the original camera, controls, gesture receiver, exhibits, or information panels.

## Enable or disable

- In Play Mode, click **AVATAR MODE: OFF/ON** in the upper-right corner, or press **F8**.
- To change the saved default, select `Stage 6 - Optional Avatar Mode` > `Avatar Mode Manager` and change `Avatar Mode Enabled` in the Inspector.
- If the Stage 6 objects ever need rebuilding, use **Tools > Pharaoh's Touch > Build Optional Avatar Mode**. The builder updates the same scene and does not create a second scene.

When enabled, the visitor avatar and third-person camera become active and the original first-person movement is disabled. When disabled, the avatar and its camera are disabled and the original camera and controls are restored.

## Gesture behavior

| Gesture | Exploring | Inspecting an exhibit |
|---|---|---|
| Stable open palm | Walk after a 0.32 s hold | No walking |
| Open-palm horizontal swipe | Walking is suppressed | Previous/next exhibit |
| Index finger horizontal movement | Turn visitor | Rotate artifact |
| Pinch | Select the targeted exhibit when within 4.75 units | Existing selection behavior |
| Two fingers up/down | Ignored for movement | Zoom artifact |
| Thumbs up | No action | Play guide when audio is assigned |
| Closed fist | Preserve close behavior | Close panel and return to exploration |

The avatar stops after an idle/released gesture or after 0.38 seconds without a valid tracking heartbeat. Movement uses acceleration/deceleration and a `CharacterController`, while the camera uses a collision sphere cast to avoid walls and cases.

## Repeatable simulator test

1. Open `Assets/Scenes/TutankhamunGallery.unity` and enter Play Mode.
2. Enable Avatar Mode.
3. In a VS Code terminal at the repository root run:

   ```powershell
   py -3.11 -m python_gesture_service.simulate
   ```

4. Commands: `w` stable-palm walk then stop, `a`/`d` turn (or rotate while inspecting), `p` aim at the centre and pinch, `+`/`-` zoom, `n`/`b` next/previous, `u` audio, `f` close, `x` idle/stop, `q` quit.

The simulator proves the TCP/action path, not webcam recognition. For a webcam test, run the normal Python service while Unity is already in Play Mode and watch the connection/status overlay.

## Tuning values

- Walk activation: 0.32 s stable palm
- Palm horizontal tolerance: 0.045
- Palm swipe threshold: 0.09
- Gesture confidence: 0.55
- Tracking-loss stop timeout: 0.38 s
- Selection distance: 4.75 Unity units
- Maximum walking speed: 2.25 units/s
- Turn speed: 150 degrees/s

## Current visual limitation

The included avatar is an honest temporary, procedurally assembled humanoid with idle breathing and walking limb motion. It is functional for HCI testing but is not a final licensed, rigged character and should be replaced later by a properly licensed humanoid prefab and Animator Controller.

## Backup and rollback

The pre-feature backup is outside Unity's `Assets` folder at:

`unity_museum/AvatarMode_Backups/BeforeAvatarMode_2026-12-12`

Normal rollback only requires turning Avatar Mode off. The backup is for restoring source files if the feature must be removed completely.
