# Phase 1 feature comparison

The Phase 1 proposal describes a desktop museum with webcam gestures, interactive exhibits, historical information and audio. The active implementation is the Unity project in `unity_museum/Virtual_Museum` and the Python service in `python_gesture_service`.

| Phase 1 feature | Status | Evidence or change |
| --- | --- | --- |
| Interactive 3D museum and artifacts | Existing | The Tutankhamun gallery contains six exhibits with display cases and models. |
| Webcam capture and hand tracking | Existing | Python, OpenCV and MediaPipe capture frames and track landmarks. |
| Gesture recognition and Unity integration | Existing | The Python classifier sends recognized gestures to the Unity interaction controller. |
| Pointing and visual highlighting | Existing | Gesture targeting highlights exhibits. Mouse hover now also highlights exhibits and shows a selection prompt. |
| Pinch to select | Existing | Selection opens the inspection view and information panel. |
| Index movement to rotate | Existing | The selected model rotates with horizontal pointer movement. |
| Two fingers to zoom | Existing | Vertical movement changes the inspection distance. |
| Open-palm swipe to navigate | Existing | Swiping while inspecting switches exhibits. |
| Thumbs up to play audio | Completed | The existing gesture action now plays imported recordings through the guide player. |
| Closed fist to return | Existing | Closes the information panel and returns to exploration. |
| Gesture smoothing and stability | Existing | Python smooths pointer and gesture output. Unity also stabilizes targets and applies cooldowns. |
| Welcome screen and Start Exploring | Added | The gallery opens with a welcome screen and a Start Exploring button. |
| Museum information and collection browsing | Added | The welcome menu opens museum information and an exhibit list with Inspect controls. |
| Main gallery and selection feedback | Existing and improved | Exhibits appear on stands with labels. Gesture targeting and mouse hover provide feedback. |
| Object details | Existing | The information panel displays the name, period, material, background, significance and a fact where documented. Unverified model details remain marked as such. |
| Gesture help | Added | The guide includes selectable gesture diagrams and instructions. Press H to open or close it. |
| Audio guide controls | Added | Visitors can play and stop audio from the guide menu or during inspection. |
| Prerecorded narration | Added with limitation | Five exhibits have individual synthesized English recordings. The remaining exhibit plays a general gallery overview. The recordings are generated speech, not human narration. |
| User evaluation | Pending | Usability, accessibility, lighting tolerance and gesture reliability still require testing with visitors. Automated checks cannot establish these outcomes. |

## Verification

Unity 6000.3.29f1 compiled the project and imported the audio clips. The editor validation checked six exhibits, their information fields, the interaction components and playable audio resources. All ten Python classifier tests passed. Live gesture accuracy and the appearance of every screen were not evaluated in a visitor session.

## Using the new screens

Open `Assets/Scenes/TutankhamunGallery.unity` and press Play. Choose Start Exploring or use the welcome menu for the gesture guide, audio guides, collection and museum information. During exploration, use Museum menu to reopen the menu. During inspection, use Play audio or the thumbs-up gesture.

The audio was generated offline with Piper using the [Lessac medium voice](https://huggingface.co/rhasspy/piper-voices/tree/main/en/en_US/lessac/medium). Review pronunciation and historical wording before a public exhibition. Some supplied model identities and materials are unverified, as noted in the existing exhibit labels.
