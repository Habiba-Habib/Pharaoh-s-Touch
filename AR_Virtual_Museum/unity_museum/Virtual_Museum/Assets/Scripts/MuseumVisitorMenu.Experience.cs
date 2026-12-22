using UnityEngine;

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
            return HomeClick(rect);
        }

        private void DrawExperiencePage()
        {
            ExperienceStyles();
            Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(.018f, .025f, .04f, .98f));
            float scale = Mathf.Max(.01f, Mathf.Min(Screen.width / 1100f, Screen.height / 650f));
            float left = (Screen.width - 1100 * scale) / 2;
            float top = (Screen.height - 650 * scale) / 2;
            GUI.matrix = Matrix4x4.TRS(new Vector3(left, top, 0), Quaternion.identity, new Vector3(scale, scale, 1));
            string title = page == Page.Collection ? "Artifact Collection" : page == Page.Audio
                ? "Audio Guide" : page == Page.Gestures ? "Gesture Guide" : "About the Museum";
            string subtitle = page == Page.Collection ? "Browse the exhibition and open a model for closer inspection."
                : page == Page.Audio ? "Choose an artifact to hear its recorded story."
                : page == Page.Gestures ? "Choose a gesture to see how to use it in the gallery."
                : "A virtual exhibition of ancient Egypt.";
            GUI.Label(new Rect(40, 17, 720, 24), "PHARAOH'S TOUCH   /   VIRTUAL MUSEUM", experienceKicker);
            GUI.Label(new Rect(40, 43, 800, 48), title, experienceTitle);
            GUI.Label(new Rect(40, 94, 850, 30), subtitle, experienceText);
            if (ExperienceButton(new Rect(934, 28, 126, 38), "Home")) OpenPage(Page.Welcome);
            Fill(new Rect(40, 130, 1020, 1), pageLine);

            if (page == Page.Collection || page == Page.Audio) DrawArtifactCards();
            else if (page == Page.Gestures) DrawGesturePage();
            else DrawAboutPage();

            if (ExperienceButton(new Rect(866, 605, 194, 36), "Return to gallery")) CloseMenu();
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
            scroll = GUI.BeginScrollView(new Rect(40, 141, 1020, 455), scroll,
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
                if (ExperienceButton(new Rect(card.x + 52, card.y + 173, width - 104, 33), caption, playing))
                {
                    if (page == Page.Collection && interaction != null)
                    {
                        CloseMenu();
                        interaction.SelectFromCollection(exhibit);
                        GUI.EndScrollView();
                        return;
                    }
                    else if (page == Page.Audio)
                    {
                        if (playing) { StopGuide(); notice = "Audio stopped."; }
                        else notice = PlayGuide(exhibit) ? "Playing the selected guide." : "Audio guide unavailable.";
                    }
                }
            }
            GUI.EndScrollView();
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
            scroll = GUI.BeginScrollView(new Rect(415, 205, 615, 330), scroll, new Rect(0, 0, 605, height + 12));
            GUI.Label(new Rect(0, 0, 605, height), transcript, experienceText);
            GUI.EndScrollView();
            float progress = player.clip.length > 0 ? Mathf.Clamp01(player.time / player.clip.length) : 0;
            Fill(new Rect(415, 548, 610, 4), pageLine);
            Fill(new Rect(415, 548, 610 * progress, 4), gold);
        }

        private void DrawGesturePage()
        {
            string[] names = { "Point", "Pinch", "Rotate", "Zoom", "Walk", "Navigate", "Play audio", "Stop audio", "Close" };
            string[] descriptions = { "Aim your index finger at an artifact to target it.",
                "Bring your thumb and index finger together to open the targeted artifact.",
                "With an artifact open, move your index finger left or right to rotate it.",
                "Move two raised fingers up or down to zoom in or out.",
                "Hold an open palm at a comfortable middle distance for a moment. Move it closer to walk forward, farther away to walk backward, and back to the middle to stop.",
                "Swipe an open palm left or right to move between exhibits.",
                "Raise your thumb to play the selected artifact's audio guide.",
                "Point your thumb downward with the other fingers curled to stop narration.",
                "Close your hand into a fist to return to the gallery." };
            int[] handPoses = { 0, 1, 2, 3, 4, 4, 5, 7, 6 };
            for (int i = 0; i < names.Length; i++)
                if (ExperienceButton(new Rect(40, 147 + i * 47, 255, 42),
                    (i + 1).ToString("00") + "   " + names[i], selectedGesture == i)) selectedGesture = i;
            ExperiencePanel(new Rect(315, 147, 745, 425));
            DrawHand(new Rect(336, 171, 260, 363), handPoses[selectedGesture]);
            GUI.Label(new Rect(620, 205, 400, 26), "GESTURE " + (selectedGesture + 1).ToString("00"), experienceKicker);
            GUI.Label(new Rect(620, 238, 405, 48), names[selectedGesture], experienceTitle);
            GUI.Label(new Rect(620, 299, 400, 145), descriptions[selectedGesture], experienceText);
            GUI.Label(new Rect(620, 480, 400, 45), "Select a gesture on the left to explore it.", experienceText);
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
              if (ExperienceButton(new Rect(62, 542, 500, 27), "Avatar: Georg by itSeez3D · CC BY-NC"))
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
