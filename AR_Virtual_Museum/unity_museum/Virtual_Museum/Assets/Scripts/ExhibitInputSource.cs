using UnityEngine;

namespace PharaohsTouch
{
    /// <summary>
    /// Input boundary consumed by museum interaction logic. A later gesture
    /// adapter can derive from this class without changing the controller.
    /// </summary>
    public abstract class ExhibitInputSource : MonoBehaviour
    {
        public abstract bool TryGetSelectionPosition(out Vector2 screenPosition);
        public abstract Vector2 ReadRotationDelta();
        public abstract float ReadZoomDelta();
        public abstract bool ResetRequestedThisFrame();
    }
}
