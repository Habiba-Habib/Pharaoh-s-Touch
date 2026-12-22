using UnityEngine;

namespace PharaohsTouch
{
    [DisallowMultipleComponent]
    public sealed class Exhibit : MonoBehaviour
    {
        [Header("Museum information")]
        [SerializeField] private string artifactName = "Pending artifact";
        [SerializeField] private string historicalPeriod = "Period pending verification";
        [TextArea(2, 5)] [SerializeField] private string description = "Temporary interaction test object. A licensed model will replace it.";
        [TextArea(2, 5)] [SerializeField] private string significance = "Interpretive content is provisional and must be verified before release.";
        [Header("Interaction")]
        [SerializeField] private Transform rotatableRoot;
        [SerializeField, Min(0.1f)] private float inspectionRadius = 1.25f;
        [SerializeField] private bool usePreferredInspectionDirection;
        [SerializeField] private Vector3 preferredInspectionDirection = Vector3.back;

        private Quaternion initialRotation;
        private Renderer[] renderers;
        private MaterialPropertyBlock block;

        public NarrationEntry Narration => NarrationCatalog.Find(artifactName);
        public string ArtifactName => Narration?.name ?? artifactName;
        public string HistoricalPeriod => Narration?.period ?? historicalPeriod;
        public string Description => Narration?.description ?? description;
        public string Significance => Narration?.significance ?? significance;
        public Transform RotatableRoot => rotatableRoot != null ? rotatableRoot : transform;
        public float InspectionRadius => inspectionRadius;
        public bool HasPreferredInspectionDirection => usePreferredInspectionDirection;
        public Vector3 PreferredInspectionDirection => preferredInspectionDirection.sqrMagnitude > 0.001f
            ? preferredInspectionDirection.normalized
            : Vector3.back;
        public Vector3 FocusPoint
        {
            get
            {
                Bounds bounds = new Bounds(transform.position, Vector3.zero);
                bool found = false;
                foreach (Renderer item in renderers ?? System.Array.Empty<Renderer>())
                {
                    if (!item.enabled) continue;
                    if (!found) { bounds = item.bounds; found = true; }
                    else bounds.Encapsulate(item.bounds);
                }
                return found ? bounds.center : transform.position;
            }
        }

        private void Awake()
        {
            initialRotation = RotatableRoot.localRotation;
            renderers = GetComponentsInChildren<Renderer>(true);
            block = new MaterialPropertyBlock();
        }

        public void Configure(string name, string period, string shortDescription, string culturalSignificance, Transform rotationRoot, float radius)
        {
            artifactName = name;
            historicalPeriod = period;
            description = shortDescription;
            significance = culturalSignificance;
            rotatableRoot = rotationRoot;
            inspectionRadius = Mathf.Max(0.1f, radius);
        }

        public void ConfigurePreferredInspectionDirection(Vector3 worldDirection)
        {
            usePreferredInspectionDirection = worldDirection.sqrMagnitude > 0.001f;
            preferredInspectionDirection = usePreferredInspectionDirection ? worldDirection.normalized : Vector3.back;
        }

        public void Rotate(Vector2 degrees)
        {
            RotatableRoot.Rotate(Vector3.up, -degrees.x, Space.World);
            RotatableRoot.Rotate(Vector3.right, degrees.y, Space.Self);
        }

        public void ResetRotation() => RotatableRoot.localRotation = initialRotation;

        public void SetHighlighted(bool highlighted)
        {
            // Runtime fields can be cleared during an editor assembly reload in Play Mode.
            if (block == null) block = new MaterialPropertyBlock();
            if (renderers == null) renderers = GetComponentsInChildren<Renderer>(true);
            Color emission = highlighted ? new Color(0.32f, 0.19f, 0.045f) : Color.black;
            foreach (Renderer item in renderers ?? System.Array.Empty<Renderer>())
            {
                item.GetPropertyBlock(block);
                block.SetColor("_EmissionColor", emission);
                item.SetPropertyBlock(block);
            }
        }
    }
}
