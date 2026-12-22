using TMPro;
using UnityEngine;

namespace PharaohsTouch
{
    public sealed class MuseumInfoPanel : MonoBehaviour
    {
        [SerializeField] private GameObject selectedContent;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text periodText;
        [SerializeField] private TMP_Text descriptionText;
        [SerializeField] private TMP_Text significanceText;

        public void Configure(GameObject content, TMP_Text status, TMP_Text title, TMP_Text period, TMP_Text description, TMP_Text significance)
        {
            selectedContent = content; statusText = status; nameText = title; periodText = period;
            descriptionText = description; significanceText = significance;
            ShowNone();
        }

        public void Show(Exhibit exhibit)
        {
            selectedContent.SetActive(true);
            statusText.text = "INSPECTION MODE";
            nameText.text = exhibit.ArtifactName;
            periodText.text = exhibit.HistoricalPeriod;
            descriptionText.text = exhibit.Description;
            significanceText.text = exhibit.Significance;
        }

        public void ShowNone()
        {
            if (selectedContent != null) selectedContent.SetActive(false);
            if (statusText != null) statusText.text = "Click an exhibit to inspect it";
        }

        public void SetGalleryHudMargins()
        {
            if (selectedContent == null || selectedContent.transform.parent == null) return;
            RectTransform panel = selectedContent.transform.parent as RectTransform;
            if (panel == null) return;
            panel.anchorMin = new Vector2(.62f, .16f);
            panel.anchorMax = new Vector2(.985f, .84f);
            panel.offsetMin = panel.offsetMax = Vector2.zero;
        }

        public void SetInspectionReplacement(bool active)
        {
            Canvas canvas = GetComponent<Canvas>();
            if (canvas != null) canvas.enabled = !active;
            else if (selectedContent != null && selectedContent.transform.parent != null)
                selectedContent.transform.parent.gameObject.SetActive(!active);
        }
    }
}
