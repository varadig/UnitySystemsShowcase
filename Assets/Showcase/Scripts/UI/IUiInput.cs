using UnityEngine;

namespace Showcase.UI
{
    public interface IUiInput
    {
        /// <returns>True while the primary pointer (mouse button or first touch) is down.</returns>
        bool TryGetPointer(out Vector2 screenPosition);

        /// <summary>Escape on desktop, the back button on Android.</summary>
        bool BackPressed();
    }

    public sealed class LegacyUiInput : IUiInput
    {
        public bool TryGetPointer(out Vector2 screenPosition)
        {
            if (Input.touchCount > 0)
            {
                screenPosition = Input.GetTouch(0).position;
                return true;
            }

            screenPosition = Input.mousePosition;
            return Input.GetMouseButton(0);
        }

        public bool BackPressed() => Input.GetKeyDown(KeyCode.Escape);
    }
}
