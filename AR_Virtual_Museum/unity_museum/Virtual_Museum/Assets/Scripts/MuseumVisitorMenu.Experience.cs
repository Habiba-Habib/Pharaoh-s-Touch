using UnityEngine;
using System.Collections.Generic;

namespace PharaohsTouch
{
    public sealed partial class MuseumVisitorMenu
    {
        private GUIStyle experienceTitle, experienceKicker, experienceText, experienceCard, experienceCenter;
        private readonly Color pagePanel = new Color(.055f, .07f, .095f, 1);
        private readonly Color pageLine = new Color(.48f, .35f, .18f, 1);

        private void ExperienceStyles()
        {
            HomeStyles();
            if (experienceTitle != null) return;
            experienceTitle = new GUIStyle(homeTitle) { fontSize = 35, alignment = TextAnchor.MiddleLeft };
            experienceKicker = new GUIStyle(homeSubtitle) { fontSize = 13, fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft };
            experienceText = new GUIStyle(GUI.skin.label) { fontSize = 17, wordWrap = true,
                alignment = TextAnchor.MiddleLeft };
            experienceText.normal.textColor = new Color(.87f, .86f, .82f);
            experienceCard = new GUIStyle(experienceText) { fontSize = 17, fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter };
            experienceCard.normal.textColor = homeIvory;
            experienceCenter = new GUIStyle(experienceText) { alignment = TextAnchor.MiddleCenter };
        }

        private void ExperiencePanel(Rect rect)
        {
            Pill(rect, pageLine);
            Pill(new Rect(rect.x + 1, rect.y + 1, rect.width - 2, rect.height - 2), pagePanel);
        }

        private bool ExperienceButton(Rect rect, string text, bool selected = false)
        {
            bool hover = HomeHover(rect);
            Pill(rect, selected || hover ? gold : pageLine);
            Pill(new Rect(rect.x + 1, rect.y + 1, rect.width - 2, rect.height - 2),
                selected ? new Color(.18f, .13f, .075f, 1)
                : hover ? new Color(.13f, .12f, .10f, 1) : pagePanel);
            GUI.Label(rect, text, experienceCard);
            bool clicked = HomeClick(rect);
            if (clicked) return true;
            Rect target = new Rect(rect.x - 14, rect.y - 12, rect.width + 28, rect.height + 24);
            return ConsumeGesturePinch(target, out _);
        }

        private void DrawExperiencePage()
        {
            ExperienceStyles();
            experienceText.fontSize = 17;
            experienceKicker.fontSize = 13;
            experienceCenter.fontSize = 17;
            Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(.018f, .025f, .04f, .98f));
            if (page == Page.Practice)
            {
                DrawPracticePopup();
                return;
            }
            if (page == Page.Gestures && Screen.width < Screen.height * 1.15f)
            {
                DrawCompactGesturePage();
                return;
            }
            float scale = Mathf.Max(.01f, Mathf.Min(Screen.width / 1100f, Screen.height / 650f));
            float left = (Screen.width - 1100 * scale) / 2;
            float top = (Screen.height - 650 * scale) / 2;
            GUI.matrix = Matrix4x4.TRS(new Vector3(left, top, 0), Quaternion.identity, new Vector3(scale, scale, 1));
            var (title, subtitle) = page switch
            {
                Page.Collection => ("Artifact Collection", "Browse the exhibition and open a model for closer inspection."),
                Page.Audio => ("Audio Guide", "Choose an artifact to hear its recorded story."),
                Page.Gestures => ("Gesture Guide", "Choose a gesture to see how to use it in the gallery."),
                Page.Practice => ("Gesture Practice", "Follow the live feedback. Use the mouse to navigate while practicing."),
                _ => ("About the Museum", "A virtual exhibition of ancient Egypt.")
            };
            GUI.Label(new Rect(40, 17, 720, 24), "PHARAOH'S TOUCH   /   VIRTUAL MUSEUM", experienceKicker);
            GUI.Label(new Rect(40, 43, 800, 48), title, experienceTitle);
            GUI.Label(new Rect(40, 94, 850, 30), subtitle, experienceText);
            Fill(new Rect(40, 130, 1020, 1), pageLine);

            if (page == Page.Collection || page == Page.Audio) DrawArtifactCards();
            else if (page == Page.Gestures) DrawGesturePage();
            else if (page == Page.Practice) DrawGesturePractice();
            else DrawAboutPage();

            if (page == Page.Gestures || page == Page.Practice)
                GUI.Label(new Rect(40, 605, 520, 30), "Hand photos: HaGRID | Credits in GesturePhotos", experienceKicker);
            if (ExperienceButton(new Rect(340, 605, 190, 36), "Home")) OpenPage(Page.Welcome);
            if (ExperienceButton(new Rect(544, 605, 216, 36), "Return to gallery")) CloseMenu();
            if (menuOpen) DrawHomePointer();
        }

        private void DrawArtifactCards()
        {
            if (page == Page.Audio && playingExhibit != null && player != null && player.clip != null)
            {
                DrawNarrationTranscript();
                return;
            }
            const float width = 328, height = 215, gap = 18;
            int rows = Mathf.CeilToInt(exhibits.Length / 3f);
            scroll = BeginMenuScroll(new Rect(40, 141, 1020, 455), scroll,
                new Rect(0, 0, 994, Mathf.Max(455, rows * (height + gap))));
            for (int i = 0; i < exhibits.Length; i++)
            {
                Exhibit exhibit = exhibits[i];
                Rect card = new Rect((i % 3) * (width + gap), (i / 3) * (height + gap), width, height);
                bool playing = page == Page.Audio && playingExhibit == exhibit && player != null && player.isPlaying;
                ExperiencePanel(card);
                Rect preview = new Rect(card.x + 8, card.y + 8, width - 16, 116);
                Fill(preview, new Color(.045f, .055f, .075f, 1));
                Texture2D image = cardPreviews != null ? cardPreviews.Get(exhibit) : null;
                if (image != null) GUI.DrawTexture(preview, image, ScaleMode.ScaleToFit, false);
                else GUI.Label(preview, "Preview unavailable", experienceCenter);
                GUI.Label(new Rect(card.x + 8, card.y + 125, width - 16, 43), exhibit.ArtifactName, experienceCard);
                string caption = page == Page.Collection ? "Inspect model" : playing ? "Stop audio" : "Play guide";
                bool gestureActivate = ConsumeGesturePinch(card, out _);
                bool activate = ExperienceButton(new Rect(card.x + 52, card.y + 173, width - 104, 33), caption, playing);
                activate |= gestureActivate;
                if (activate)
                {
                    if (page == Page.Collection && interaction != null)
                    {
                        if (gestureActivate)
                        {
                            ScheduleCollectionOpen(exhibit);
                            continue;
                        }
                        CloseMenu();
                        interaction.SelectFromCollection(exhibit);
                        EndMenuScroll();
                        return;
                    }
                    else if (page == Page.Audio)
                    {
                        if (playing) { StopGuide(); notice = "Audio stopped."; }
                        else notice = PlayGuide(exhibit) ? "Playing the selected guide." : "Audio guide unavailable.";
                    }
                }
            }
            EndMenuScroll();
            if (page == Page.Audio && player != null && player.isPlaying && player.clip != null)
            {
                float progress = Mathf.Clamp01(player.time / Mathf.Max(.01f, player.clip.length));
                Fill(new Rect(40, 616, 250, 4), pageLine);
                Fill(new Rect(40, 616, 250 * progress, 4), gold);
            }
            GUI.Label(new Rect(310, 601, 500, 34), notice, experienceText);
        }

        private void DrawNarrationTranscript()
        {
            Exhibit exhibit = playingExhibit;
            ExperiencePanel(new Rect(40, 148, 1020, 426));
            Texture2D image = cardPreviews != null ? cardPreviews.Get(exhibit) : null;
            if (image != null) GUI.DrawTexture(new Rect(60, 175, 330, 186), image, ScaleMode.ScaleToFit, false);
            GUI.Label(new Rect(62, 375, 325, 75), exhibit.ArtifactName, experienceCard);
            if (ExperienceButton(new Rect(70, 488, 310, 40), "Stop audio / Browse")) StopGuide();
            GUI.Label(new Rect(415, 165, 600, 30), "NARRATION TRANSCRIPT", experienceKicker);
            string transcript = exhibit.ArtifactName + ". " + exhibit.HistoricalPeriod + " " +
                exhibit.Description + " " + exhibit.Significance;
            float height = Mathf.Max(300, experienceText.CalcHeight(new GUIContent(transcript), 605));
            scroll = BeginMenuScroll(new Rect(415, 205, 615, 330), scroll, new Rect(0, 0, 605, height + 12));
            GUI.Label(new Rect(0, 0, 605, height), transcript, experienceText);
            EndMenuScroll();
            float progress = player.clip.length > 0 ? Mathf.Clamp01(player.time / player.clip.length) : 0;
            Fill(new Rect(415, 548, 610, 4), pageLine);
            Fill(new Rect(415, 548, 610 * progress, 4), gold);
        }

        private readonly string[] gestureNames = {
            "Point", "Pinch", "Rotate", "Zoom", "Walk", "Navigate", "Play audio", "Stop audio", "Close"
        };
        private readonly string[] gestureDescriptions = {
            "Extend only your index finger. Move it until the gold pointer is over an item.",
            "Aim at an item, then touch your thumb and index fingertips together. Separate them to select again.",
            "With an artifact open, point and make a short horizontal sweep to rotate it. Release the point to reset your hand.",
            "Raise your index and middle fingers together. Move them up or down to zoom.",
            "Face an open palm toward the camera. Move it closer to walk forward or farther away to walk backward.",
            "With an artifact open, show your palm and sweep it left or right to switch exhibits.",
            "Curl your fingers and raise only your thumb to play the selected artifact's audio guide.",
            "Curl your fingers and point your thumb down to stop narration. Open your hand afterward.",
            "Curl all fingers into your palm. Hold the fist briefly to close the details."
        };
        private readonly string[] gesturePhotos = {
            "point", "pinch", "point", "two", "palm", "palm", "up", "down", "fist"
        };
        private readonly string[] gestureMotion = {
            "Aim at the screen", "Touch, then release", "Move left / right", "Move up / down",
            "Closer / farther", "Sweep left / right", "Thumb up", "Thumb down", "Hold briefly"
        };
        private readonly Dictionary<string, Texture2D> gesturePhotoCache = new Dictionary<string, Texture2D>();
        private void DrawGesturePhoto(Rect area, int gesture)
        {
            Pill(area, new Color(.075f, .115f, .16f, 1));
            GUI.Label(new Rect(area.x + 14, area.y + 9, area.width - 28, 25), "HAND POSITION", experienceKicker);
            string key = gesturePhotos[gesture];
            if (!gesturePhotoCache.TryGetValue(key, out Texture2D photo))
            {
                photo = Resources.Load<Texture2D>("GesturePhotos/" + key);
                gesturePhotoCache[key] = photo;
            }
            if (photo != null)
                GUI.DrawTexture(new Rect(area.x + 12, area.y + 35, area.width - 24, area.height - 80),
                    photo, ScaleMode.ScaleToFit, true);
            Rect caption = new Rect(area.x + 10, area.yMax - 42, area.width - 20, 36);
            if (gesture == 2 || gesture == 5)
            {
                DrawGestureArrow(new Vector2(caption.x + 36, caption.center.y), new Vector2(caption.x + 12, caption.center.y));
                DrawGestureArrow(new Vector2(caption.xMax - 36, caption.center.y), new Vector2(caption.xMax - 12, caption.center.y));
                caption.x += 40;
                caption.width -= 80;
            }
            if (gesture == 4)
            {
                float x = area.xMax - 25;
                float y = area.center.y;
                DrawGestureArrow(new Vector2(x, y - 20), new Vector2(x, y + 4));
                DrawGestureArrow(new Vector2(x, y + 36), new Vector2(x, y + 12));
            }
            if (gesture == 3)
            {
                float x = area.xMax - 23;
                float y = area.center.y;
                DrawGestureArrow(new Vector2(x, y + 12), new Vector2(x, y - 12));
                DrawGestureArrow(new Vector2(x, y + 20), new Vector2(x, y + 40));
            }
            GUI.Label(caption, gestureMotion[gesture], experienceCenter);
        }
        private void DrawGestureLine(Vector2 start, Vector2 end)
        {
            Matrix4x4 saved = GUI.matrix;
            Vector2 delta = end - start;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg, start);
            Fill(new Rect(start.x, start.y - 1, delta.magnitude, 2), gold);
            GUI.matrix = saved;
        }
        private void DrawGestureArrow(Vector2 start, Vector2 end)
        {
            Vector2 direction = (end - start).normalized;
            Vector2 normal = new Vector2(-direction.y, direction.x);
            DrawGestureLine(start, end);
            DrawGestureLine(end, end - direction * 7 + normal * 5);
            DrawGestureLine(end, end - direction * 7 - normal * 5);
        }
        private void DrawGesturePage()
        {
            for (int i = 0; i < gestureNames.Length; i++)
                if (ExperienceButton(new Rect(40, 147 + i * 47, 205, 42),
                    (i + 1).ToString("00") + "   " + gestureNames[i], selectedGesture == i)) selectedGesture = i;
            ExperiencePanel(new Rect(260, 147, 800, 425));
            DrawGesturePhoto(new Rect(274, 160, 338, 398), selectedGesture);
            GUI.Label(new Rect(635, 181, 405, 26), "GESTURE " + (selectedGesture + 1).ToString("00"), experienceKicker);
            GUI.Label(new Rect(635, 215, 405, 50), gestureNames[selectedGesture], experienceTitle);
            GUI.Label(new Rect(635, 279, 400, 145), gestureDescriptions[selectedGesture], experienceText);
            GUI.Label(new Rect(635, 438, 400, 35), gestureMotion[selectedGesture], experienceKicker);
            if (ExperienceButton(new Rect(635, 512, 400, 36), "Open gesture practice"))
            { ResetGesturePractice(); OpenPage(Page.Practice); }
        }
        private void DrawCompactGesturePage()
        {
            experienceText.fontSize = 23;
            experienceKicker.fontSize = 17;
            experienceCenter.fontSize = 21;
            const float width = 560;
            float scale = Mathf.Max(.01f, Screen.width / width);
            float height = Screen.height / scale;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1));
            bool practice = page == Page.Practice;
            int gesture = practice ? PracticeArtPose(practiceStep) : selectedGesture;
            GUI.Label(new Rect(22, 12, 360, 26), "PHARAOH'S TOUCH / GESTURE GUIDE", experienceKicker);
            scroll = BeginMenuScroll(new Rect(0, 52, width, Mathf.Max(1, height - 104)), scroll,
                new Rect(0, 0, 540, 800));
            GUI.Label(new Rect(22, 8, 510, 44), practice ? "Gesture Practice" : "Gesture Guide", experienceTitle);
            if (!practice)
            {
                if (ExperienceButton(new Rect(22, 58, 100, 36), "Previous"))
                    selectedGesture = (selectedGesture + gestureNames.Length - 1) % gestureNames.Length;
                if (ExperienceButton(new Rect(416, 58, 100, 36), "Next"))
                    selectedGesture = (selectedGesture + 1) % gestureNames.Length;
                gesture = selectedGesture;
                GUI.Label(new Rect(130, 58, 280, 36), (gesture + 1) + " / " + gestureNames.Length, experienceCenter);
            }
            if (practice && !practiceComplete)
                GUI.Label(new Rect(22, 58, 494, 36), "PRACTICE " + (practiceStep + 1) + " / " + practiceGestures.Length, experienceKicker);
            if (practice && practiceComplete)
            {
                GUI.Label(new Rect(22, 70, 494, 60), "Practice complete", experienceTitle);
                GUI.Label(new Rect(22, 140, 494, 70), "All nine gestures recognized.", experienceText);
                if (ExperienceButton(new Rect(22, 225, 494, 42), "Practice again")) ResetGesturePractice();
                if (ExperienceButton(new Rect(22, 280, 494, 42), "Gesture guide")) OpenPage(Page.Gestures);
                EndMenuScroll();
                return;
            }
            DrawGesturePhoto(new Rect(22, 104, 494, 350), gesture);
            GUI.Label(new Rect(22, 466, 494, 44), gestureNames[gesture], experienceTitle);
            GUI.Label(new Rect(22, 514, 494, 85), practice ? practiceInstructions[practiceStep] : gestureDescriptions[gesture], experienceText);
            if (practice)
            {
                GUI.Label(new Rect(22, 600, 494, 30), PracticeStatus(), experienceKicker);
                DrawPracticeProgress(new Rect(22, 636, 494, 5));
                GUI.Label(new Rect(22, 644, 494, 30), PracticeFeedback(), experienceKicker);
                if (ExperienceButton(new Rect(22, 682, 234, 36), "Previous") && practiceStep > 0)
                    SetPracticeStep(practiceStep - 1);
                if (ExperienceButton(new Rect(282, 682, 234, 36), practiceStep == practiceGestures.Length - 1 ? "Finish" : "Next gesture"))
                    AdvancePractice();
                if (ExperienceButton(new Rect(22, 726, 494, 34), "Back to gesture guide")) OpenPage(Page.Gestures);
            }
            else
            {
                if (ExperienceButton(new Rect(22, 606, 494, 36), "Open gesture practice"))
                { ResetGesturePractice(); OpenPage(Page.Practice); }
                if (ExperienceButton(new Rect(22, 648, 494, 34), "Return to gallery")) CloseMenu();
            }
            EndMenuScroll();
            if (ExperienceButton(new Rect(180, height - 44, 200, 36), "Home")) OpenPage(Page.Welcome);
            if (menuOpen) DrawHomePointer();
        }
        private readonly int[] practiceGestures = { 1, 0, 2, 3, 4, 5, 6, 7, 8 };
        private readonly string[] practiceKeys = {
            "pinch", "point", "point", "two_fingers", "open_palm", "open_palm", "thumbs_up", "thumbs_down", "closed_fist"
        };
        private readonly string[] practiceInstructions = {
            "Touch your thumb and index fingertips. Hold the pinch briefly.",
            "Extend your index finger and keep the other fingers curled. Hold the pose.",
            "Point with your index finger and make a short horizontal sweep. You only need about a quarter turn.",
            "Raise your index and middle fingers together. Move them up or down.",
            "Face your palm toward the camera. Move closer or farther away from your neutral position.",
            "Show an open palm and sweep it left or right.",
            "Curl your fingers and extend your thumb toward the ceiling. Hold the pose.",
            "Curl your fingers and extend your thumb toward the floor. Hold the pose.",
            "Curl all your fingers into your palm. Hold the closed fist to close object details."
        };
        private readonly bool[] practicePassed = new bool[9];
        private int practiceStep;
        private float practiceHold, practiceAdvanceDelay;
        private Vector2 practiceTravel, practicePreviousMotion;
        private bool practiceComplete;

        private int PracticeArtPose(int step) => practiceGestures[step];

        private Vector2 PracticeMotion()
        {
            if (gestureBridge == null) return Vector2.zero;
            if (practiceStep == 1 || practiceStep == 2) return gestureBridge.PointMotionTotal;
            if (practiceStep == 3) return gestureBridge.TwoFingerMotionTotal;
            if (practiceStep == 5) return gestureBridge.PalmMotionTotal;
            return Vector2.zero;
        }

        private void SetPracticeStep(int step)
        {
            practiceStep = Mathf.Clamp(step, 0, practiceGestures.Length - 1);
            practiceHold = 0;
            practiceAdvanceDelay = 0;
            practicePassed[practiceStep] = false;
            practiceTravel = Vector2.zero;
            practicePreviousMotion = PracticeMotion();
            practiceComplete = false;
        }

        private void ResetGesturePractice()
        {
            System.Array.Clear(practicePassed, 0, practicePassed.Length);
            SetPracticeStep(0);
        }

        private void UpdateGesturePractice()
        {
            if (practiceComplete) return;
            if (practicePassed[practiceStep])
            {
                practiceHold = 1;
                practiceAdvanceDelay -= Time.unscaledDeltaTime;
                if (practiceAdvanceDelay <= 0) AdvancePractice();
                return;
            }
            bool match = gestureBridge != null && gestureBridge.HasTrackedHand &&
                gestureBridge.DetectedGesture == practiceKeys[practiceStep];
            Vector2 motion = PracticeMotion();
            Vector2 delta = motion - practicePreviousMotion;
            practicePreviousMotion = motion;
            if (match) practiceTravel += delta;
            if (practiceStep == 2)
                practiceHold = Mathf.Clamp01(Mathf.Abs(practiceTravel.x) *
                    (gestureBridge != null ? gestureBridge.PointRotationScale : 360f) / 90f);
            else if (practiceStep == 3)
                practiceHold = Mathf.Clamp01(Mathf.Abs(practiceTravel.y) / .16f);
            else if (practiceStep == 5)
                practiceHold = Mathf.Clamp01(Mathf.Abs(practiceTravel.x) / .18f);
            else
            {
                if (practiceStep == 4)
                    match = match && Mathf.Abs(gestureBridge.PalmWalkIntent) > .12f;
                practiceHold = match ? Mathf.Min(1f, practiceHold + Time.unscaledDeltaTime / .35f) : 0f;
            }
            if (practiceHold >= 1f)
            {
                practicePassed[practiceStep] = true;
                practiceAdvanceDelay = .35f;
            }
        }

        private void AdvancePractice()
        {
            if (!practicePassed[practiceStep]) return;
            if (practiceStep == practiceGestures.Length - 1)
            {
                practiceComplete = true;
                ResetHomeGesture();
                return;
            }
            SetPracticeStep(practiceStep + 1);
        }

        private string PracticeStatus()
        {
            if (gestureServer == null || !gestureServer.Connected) return "Webcam disconnected";
            if (gestureBridge == null || !gestureBridge.HasTrackedHand) return "No hand detected";
            return "Detected: " + gestureBridge.DetectedGesture.Replace('_', ' ');
        }

        private void DrawPracticePopup()
        {
            Matrix4x4 original = GUI.matrix;
            bool portrait = Screen.width < Screen.height * 1.15f;
            float backgroundScale = Mathf.Max(.01f, Mathf.Min(Screen.width / 1100f, Screen.height / 650f));
            GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 1100 * backgroundScale) / 2,
                (Screen.height - 650 * backgroundScale) / 2, 0), Quaternion.identity,
                new Vector3(backgroundScale, backgroundScale, 1));
            bool enabled = GUI.enabled;
            GUI.enabled = false;
            GUI.Label(new Rect(40, 17, 720, 24), "PHARAOH'S TOUCH / VIRTUAL MUSEUM", experienceKicker);
            GUI.Label(new Rect(40, 43, 800, 48), "Gesture Guide", experienceTitle);
            GUI.Label(new Rect(40, 94, 850, 30), "Choose a gesture to see how to use it in the gallery.", experienceText);
            DrawGesturePage();
            GUI.enabled = enabled;
            GUI.matrix = Matrix4x4.identity;
            Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(.01f, .015f, .025f, .78f));

            if (portrait)
            {
                experienceText.fontSize = 23;
                experienceKicker.fontSize = 17;
                experienceCenter.fontSize = 21;
                float scale = Mathf.Max(.01f, Mathf.Min((Screen.width - 16) / 560f, (Screen.height - 16) / 720f));
                GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 560 * scale) / 2,
                    (Screen.height - 720 * scale) / 2, 0), Quaternion.identity, new Vector3(scale, scale, 1));
                ExperiencePanel(new Rect(0, 0, 560, 720));
                GUI.Label(new Rect(20, 12, 440, 42), "Gesture Practice", experienceTitle);
                if (!practiceComplete && ExperienceButton(new Rect(482, 14, 58, 38), "X")) { OpenPage(Page.Gestures); GUI.matrix = original; return; }
                if (practiceComplete)
                {
                    GUI.Label(new Rect(28, 100, 500, 70), "Practice complete", experienceTitle);
                    GUI.Label(new Rect(28, 175, 500, 70), "All nine gestures recognized.", experienceText);
                    if (ExperienceButton(new Rect(80, 280, 400, 44), "Practice again")) ResetGesturePractice();
                    if (ExperienceButton(new Rect(80, 340, 400, 44), "Back to guide")) OpenPage(Page.Gestures);
                    if (ExperienceButton(new Rect(80, 400, 400, 44), "Home")) OpenPage(Page.Welcome);
                }
                else
                {
                    GUI.Label(new Rect(24, 58, 510, 30), "GESTURE " + (practiceStep + 1) + " / " + practiceGestures.Length, experienceKicker);
                    int gesture = PracticeArtPose(practiceStep);
                    DrawGesturePhoto(new Rect(24, 94, 512, 285), gesture);
                    GUI.Label(new Rect(24, 386, 510, 44), gestureNames[gesture], experienceTitle);
                    GUI.Label(new Rect(24, 435, 510, 90), practiceInstructions[practiceStep], experienceText);
                    GUI.Label(new Rect(24, 530, 510, 28), PracticeStatus(), experienceKicker);
                    DrawPracticeProgress(new Rect(24, 564, 510, 7));
                    GUI.Label(new Rect(24, 580, 510, 36), PracticeFeedback(), experienceText);
                    if (ExperienceButton(new Rect(24, 632, 244, 40), "Previous") && practiceStep > 0)
                        SetPracticeStep(practiceStep - 1);
                    if (ExperienceButton(new Rect(286, 632, 250, 40), "Close")) OpenPage(Page.Gestures);
                }
            }
            else
            {
                GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 1100 * backgroundScale) / 2,
                    (Screen.height - 650 * backgroundScale) / 2, 0), Quaternion.identity,
                    new Vector3(backgroundScale, backgroundScale, 1));
                ExperiencePanel(new Rect(24, 22, 1052, 606));
                GUI.Label(new Rect(48, 35, 850, 48), "Gesture Practice", experienceTitle);
                GUI.Label(new Rect(48, 88, 850, 30), "Complete each pose to advance automatically.", experienceText);
                if (!practiceComplete && ExperienceButton(new Rect(1000, 38, 52, 40), "X")) OpenPage(Page.Gestures);
                else DrawGesturePractice();
                if (!practiceComplete && ExperienceButton(new Rect(854, 590, 194, 32), "Close practice")) OpenPage(Page.Gestures);
            }
            GUI.matrix = original;
            if (practiceComplete && menuOpen) DrawHomePointer();
        }

        private void DrawGesturePractice()
        {
            ExperiencePanel(new Rect(40, 148, 1020, 426));
            if (practiceComplete)
            {
                GUI.Label(new Rect(100, 205, 850, 60), "Practice complete", experienceTitle);
                GUI.Label(new Rect(100, 280, 850, 60), "All nine gestures recognized. You can return to the gallery.", experienceText);
                if (ExperienceButton(new Rect(390, 345, 320, 42), "Practice again")) ResetGesturePractice();
                if (ExperienceButton(new Rect(390, 397, 320, 42), "Gesture guide")) OpenPage(Page.Gestures);
                if (ExperienceButton(new Rect(390, 449, 320, 42), "Home")) OpenPage(Page.Welcome);
                return;
            }
            DrawGesturePhoto(new Rect(58, 162, 495, 390), PracticeArtPose(practiceStep));
            Fill(new Rect(575, 170, 1, 375), pageLine);
            GUI.Label(new Rect(600, 170, 420, 28), "PRACTICE " + (practiceStep + 1) + " / " + practiceGestures.Length, experienceKicker);
            GUI.Label(new Rect(600, 200, 420, 45), gestureNames[PracticeArtPose(practiceStep)], experienceTitle);
            GUI.Label(new Rect(600, 253, 420, 80), practiceInstructions[practiceStep], experienceText);
            GUI.Label(new Rect(600, 337, 420, 28), PracticeStatus(), experienceKicker);
            DrawPracticeProgress(new Rect(600, 379, 420, 8));
            GUI.Label(new Rect(600, 395, 420, 40), PracticeFeedback(), experienceText);
            if (ExperienceButton(new Rect(600, 448, 195, 38), "Previous") && practiceStep > 0)
                SetPracticeStep(practiceStep - 1);
            GUI.Label(new Rect(810, 448, 210, 38), "Auto-advance on success", experienceCenter);
            if (ExperienceButton(new Rect(600, 503, 420, 36), "Back to gesture guide")) OpenPage(Page.Gestures);
        }

        private void DrawPracticeProgress(Rect rect)
        {
            Fill(rect, pageLine);
            Fill(new Rect(rect.x, rect.y, rect.width * practiceHold, rect.height), gold);
        }

        private string PracticeFeedback()
        {
            if (practicePassed[practiceStep]) return practiceStep == practiceGestures.Length - 1
                ? "Correct! Finishing practice..." : "Correct! Next gesture...";
            if (practiceStep == 2) return "Rotation: " + Mathf.RoundToInt(practiceHold * 90) + " / 90 degrees";
            return "Progress: " + Mathf.RoundToInt(practiceHold * 100) + "%";
        }

        private void DrawAboutPage()
        {
            ExperiencePanel(new Rect(40, 148, 580, 426));
            GUI.Label(new Rect(62, 166, 510, 27), "THE EXPERIENCE", experienceKicker);
            GUI.Label(new Rect(62, 198, 520, 50), "Discover Tutankhamun's world", experienceTitle);
            GUI.Label(new Rect(62, 256, 525, 100),
                "Pharaoh's Touch is a virtual museum exploring objects associated with Tutankhamun. Walk through the gallery, examine models and discover the stories behind them.", experienceText);
            Fill(new Rect(62, 367, 530, 1), pageLine);
            GUI.Label(new Rect(62, 381, 510, 27), "A NOTE ON THE MODELS", experienceKicker);
            GUI.Label(new Rect(62, 412, 525, 125),
                "Digital models may be artist reconstructions. Open each artifact's information for its historical context and any known uncertainties.", experienceText);
              if (ExperienceButton(new Rect(62, 542, 500, 27), "Avatar: Georg by itSeez3D Ã‚Â· CC BY-NC"))
                  Application.OpenURL("https://sketchfab.com/3d-models/georg-146be51ba092439fbec005d2429ca87d");
            ExperiencePanel(new Rect(638, 148, 422, 426));
            Exhibit featured = null;
            foreach (var e in exhibits) if (GuideKey(e) == "GoldenMask") { featured = e; break; }
            if (featured == null && exhibits.Length > 0) featured = exhibits[0];
            Texture2D image = cardPreviews != null && featured != null ? cardPreviews.Get(featured) : null;
            Rect preview = new Rect(648, 158, 402, 230);
            if (image != null) GUI.DrawTexture(preview, image, ScaleMode.ScaleToFit, false);
            else GUI.Label(preview, "Exhibit preview", experienceCenter);
            GUI.Label(new Rect(654, 395, 390, 49), featured != null ? featured.ArtifactName : "Museum collection", experienceCard);
            if (ExperienceButton(new Rect(684, 482, 156, 42), "Collection")) OpenPage(Page.Collection);
            if (ExperienceButton(new Rect(852, 482, 156, 42), "Gesture help")) OpenPage(Page.Gestures);
        }
    }
}
