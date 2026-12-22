using UnityEngine;
using UnityEngine.InputSystem;

namespace PharaohsTouch
{
    public sealed class MouseKeyboardExhibitInput : ExhibitInputSource
    {
        public override bool TryGetSelectionPosition(out Vector2 screenPosition)
        {
            Mouse mouse = Mouse.current;
            screenPosition = MuseumVisitorMenu.MouseLookActive ? new Vector2(Screen.width / 2f, Screen.height / 2f)
                : mouse != null ? mouse.position.ReadValue() : Vector2.zero;
            return mouse != null && mouse.leftButton.wasPressedThisFrame;
        }

        public override Vector2 ReadRotationDelta()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null || !mouse.leftButton.isPressed) return Vector2.zero;
            if (MuseumInspectionStage.PointerOverInterface(mouse.position.ReadValue())) return Vector2.zero;
            return mouse.delta.ReadValue();
        }

        public override float ReadZoomDelta()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null || MuseumInspectionStage.PointerOverInterface(mouse.position.ReadValue())) return 0f;
            return mouse.scroll.ReadValue().y;
        }
        public override bool ResetRequestedThisFrame() => Keyboard.current?.rKey.wasPressedThisFrame ?? false;
    }
}
