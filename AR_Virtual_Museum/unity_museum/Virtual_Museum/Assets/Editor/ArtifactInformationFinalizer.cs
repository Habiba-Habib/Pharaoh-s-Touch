#if UNITY_EDITOR
using System.Linq;
using PharaohsTouch;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PharaohsTouch.Editor
{
    /// <summary>Applies reviewed Stage 3 visitor text and responsive panel styling without rebuilding the scene.</summary>
    public static class ArtifactInformationFinalizer
    {
        private const string ScenePath = "Assets/Scenes/TutankhamunGallery.unity";
        private const string SessionKey = "PharaohsTouch.Stage3PanelsAppliedV4";

        [InitializeOnLoadMethod]
        private static void ApplyAfterCompile()
        {
            EditorApplication.playModeStateChanged -= ApplyWhenEditModeReturns;
            EditorApplication.playModeStateChanged += ApplyWhenEditModeReturns;
            EditorApplication.delayCall += () =>
            {
                if (SessionState.GetBool(SessionKey, false) || SceneManager.GetActiveScene().path != ScenePath)
                    return;
                if (EditorApplication.isPlayingOrWillChangePlaymode)
                    EditorApplication.ExitPlaymode();
                else
                    Apply();
            };
        }

        private static void ApplyWhenEditModeReturns(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredEditMode &&
                !SessionState.GetBool(SessionKey, false) &&
                SceneManager.GetActiveScene().path == ScenePath)
                EditorApplication.delayCall += Apply;
        }

        [MenuItem("Tools/Pharaoh's Touch/Finalize Artifact Information Panels")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Exit Play mode before finalizing artifact information panels.");
                return;
            }
            if (SceneManager.GetActiveScene().path != ScenePath)
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            SetExhibit(
                "Tutankhamun Gold Mask - Imported Licensed Model",
                "Tutankhamun's Golden Funerary Mask",
                "<b>PERIOD</b>  New Kingdom, 18th Dynasty, reign of Tutankhamun (c. 1332-1323 BCE)\n<b>MATERIAL</b>  The original: gold with glass, quartz and lapis-lazuli inlays",
                "<b>OBJECT & BACKGROUND</b>\nThe original mask covered the head and shoulders of Tutankhamun's wrapped mummy. It shows the royal striped headdress with protective vulture and cobra emblems. This digital asset is an artist reconstruction, not an official museum scan.",
                "<b>SIGNIFICANCE</b>\nThe mask protected the king and helped preserve his royal identity for the afterlife.\n\n<b>VERIFIED FACT</b>  The original broad collar ends in falcon-head terminals.");

            SetExhibit(
                "Tutankhamun Golden Throne - Imported Model",
                "Tutankhamun's Golden Throne",
                "<b>PERIOD</b>  New Kingdom, 18th Dynasty, reign of Tutankhamun\n<b>MATERIAL</b>  The original: wood covered with gold and silver, with glass, faience and semiprecious-stone decoration",
                "<b>OBJECT & BACKGROUND</b>\nThe throne's back panel depicts the queen attending the seated king beneath rays of the sun. Its rich inlay and protective royal imagery identify it as ceremonial furniture made for the young pharaoh.",
                "<b>SIGNIFICANCE</b>\nThe throne combines court life, kingship and protective symbolism in one object.\n\n<b>VERIFIED FACT</b>  Lion heads project from the seat, while winged serpents form the arms.");

            SetExhibit(
                "Tutankhamun Funerary Bed - Imported Model",
                "Tutankhamun Funerary Bed (Model Identity Unverified)",
                "<b>PERIOD</b>  New Kingdom context; the exact couch represented by this supplied model is unverified\n<b>MATERIAL</b>  Tutankhamun's ritual couches included stuccoed, gilded wood",
                "<b>OBJECT & BACKGROUND</b>\nThis visible object is a funerary bed, not a royal chariot. Ritual couches from Tutankhamun's tomb used animal-shaped forms and belonged to the equipment prepared for the king's burial and journey into the afterlife.",
                "<b>SIGNIFICANCE</b>\nSuch couches joined practical furniture with religious imagery connected to rebirth and protection.\n\n<b>VERIFIED FACT</b>  Three ritual funerary couches were found in Tutankhamun's antechamber.");

            SetExhibit(
                "Tutankhamun Meteoric Dagger - Imported Model",
                "Tutankhamun's Meteoric-Iron Dagger",
                "<b>PERIOD</b>  New Kingdom, 18th Dynasty, reign of Tutankhamun\n<b>MATERIAL</b>  The original: iron blade, gold hilt and sheath, glass inlay and rock-crystal pommel",
                "<b>OBJECT & BACKGROUND</b>\nThis is a single dagger, not a jewelry collection. The historical dagger was found within the wrappings of Tutankhamun's mummy. Its decorated gold fittings surround a rare iron blade.",
                "<b>SIGNIFICANCE</b>\nThe object demonstrates the exceptional value of iron in Bronze Age Egypt and the skill of royal metalworkers.\n\n<b>VERIFIED FACT</b>  Scientific analysis identified the blade as meteoritic iron.");

            SetExhibit(
                "Tutankhamun Canopic Chest - Imported Model",
                "Canopic Chest of Tutankhamun",
                "<b>PERIOD</b>  New Kingdom, 18th Dynasty, reign of Tutankhamun\n<b>MATERIAL</b>  The original chest: calcite, often called Egyptian alabaster",
                "<b>OBJECT & BACKGROUND</b>\nThe chest was divided into four compartments for miniature coffins containing the king's preserved internal organs. This model represents the chest only; the large gilded outer shrine and its surrounding goddesses are not included.",
                "<b>SIGNIFICANCE</b>\nCanopic equipment protected the organs needed for the king's continued existence after death.\n\n<b>VERIFIED FACT</b>  Each compartment held a miniature gold coffin.");

            SetExhibit(
                "Ushabti Figure - Imported Model",
                "Ushabti Figure",
                "<b>PERIOD</b>  Exact date and provenance of the supplied model are unverified\n<b>MATERIAL</b>  The original material represented by this digital model is undocumented",
                "<b>OBJECT & BACKGROUND</b>\nUshabtis were small funerary figures placed in tombs. They were intended to act on behalf of the deceased when work was required in the afterlife. The exact identity of this supplied digital model is unverified.",
                "<b>SIGNIFICANCE</b>\nTheir inscriptions and tools connected them with service, agriculture and the continuing needs of the dead.\n\n<b>VERIFIED FACT</b>  By the end of the New Kingdom, a set could include 365 workers and 36 overseers.");

            StylePanel();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), ScenePath);
            SessionState.SetBool(SessionKey, true);
            Debug.Log("Six artifact information panels finalized without changing artifact transforms or interaction wiring.");
        }

        private static void SetExhibit(string objectName, string title, string period, string description, string significance)
        {
            GameObject model = GameObject.Find(objectName);
            Exhibit exhibit = model != null ? model.GetComponent<Exhibit>() : null;
            if (exhibit == null)
            {
                Debug.LogError($"Information update skipped because Exhibit was not found on {objectName}.");
                return;
            }
            exhibit.Configure(title, period, description, significance, exhibit.RotatableRoot, exhibit.InspectionRadius);
            EditorUtility.SetDirty(exhibit);
        }

        private static void StylePanel()
        {
            GameObject panel = Resources.FindObjectsOfTypeAll<GameObject>()
                .FirstOrDefault(item => item.name == "Artifact Information Panel" && item.scene == SceneManager.GetActiveScene());
            if (panel == null) { Debug.LogError("Artifact Information Panel was not found."); return; }

            RectTransform panelRect = panel.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.575f, 0.055f);
            panelRect.anchorMax = new Vector2(0.985f, 0.94f);
            panelRect.offsetMin = panelRect.offsetMax = Vector2.zero;
            Image background = panel.GetComponent<Image>();
            background.color = new Color(0.025f, 0.032f, 0.047f, 0.97f);
            Outline outline = panel.GetComponent<Outline>() ?? panel.AddComponent<Outline>();
            outline.effectColor = new Color(0.68f, 0.49f, 0.22f, 0.95f);
            outline.effectDistance = new Vector2(2f, -2f);

            ConfigureText(panel, "Artifact Name", 28f, 20f, new Vector2(0.055f, 0.82f), new Vector2(0.945f, 0.955f), new Color(0.91f, 0.72f, 0.37f));
            ConfigureText(panel, "Historical Period", 15f, 11f, new Vector2(0.055f, 0.675f), new Vector2(0.945f, 0.805f), new Color(0.92f, 0.88f, 0.78f));
            ConfigureText(panel, "Description", 16f, 11f, new Vector2(0.055f, 0.385f), new Vector2(0.945f, 0.655f), new Color(0.95f, 0.93f, 0.87f));
            ConfigureText(panel, "Significance", 15f, 11f, new Vector2(0.055f, 0.145f), new Vector2(0.945f, 0.365f), new Color(0.88f, 0.86f, 0.80f));

            RectTransform close = panel.GetComponentsInChildren<RectTransform>(true).FirstOrDefault(item => item.name == "Close Button");
            if (close != null)
            {
                close.anchorMin = new Vector2(0.61f, 0.028f);
                close.anchorMax = new Vector2(0.935f, 0.115f);
                close.offsetMin = close.offsetMax = Vector2.zero;
                Image image = close.GetComponent<Image>();
                if (image != null) image.color = new Color(0.64f, 0.43f, 0.18f, 1f);
            }
        }

        private static void ConfigureText(GameObject panel, string name, float maximumSize, float minimumSize, Vector2 min, Vector2 max, Color color)
        {
            TMP_Text text = panel.GetComponentsInChildren<TMP_Text>(true).FirstOrDefault(item => item.name == name);
            if (text == null) return;
            text.rectTransform.anchorMin = min;
            text.rectTransform.anchorMax = max;
            text.rectTransform.offsetMin = text.rectTransform.offsetMax = Vector2.zero;
            text.enableAutoSizing = true;
            text.fontSizeMax = maximumSize;
            text.fontSizeMin = minimumSize;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Ellipsis;
            text.richText = true;
            text.color = color;
            text.alignment = TextAlignmentOptions.TopLeft;
        }
    }
}
#endif
