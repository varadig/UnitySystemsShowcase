using UnityEngine;
using UnityEngine.EventSystems;

namespace Showcase.CameraControl
{
    /// <summary>Reads touches on devices, falls back to the mouse in the editor / desktop.</summary>
    public sealed class LegacyPointerInput : IPointerInput
    {
        public PointerFrame Read()
        {
            if (Input.touchCount > 0)
            {
                var first = Input.GetTouch(0);
                var second = Input.touchCount > 1 ? Input.GetTouch(1).position : first.position;
                return new PointerFrame(Mathf.Min(Input.touchCount, 2), first.position, second, 0f, IsOverUI(first.fingerId));
            }

            Vector2 mouse = Input.mousePosition;
            var pressed = Input.GetMouseButton(0) ? 1 : 0;
            return new PointerFrame(pressed, mouse, mouse, Input.mouseScrollDelta.y, IsOverUI(-1));
        }

        private static bool IsOverUI(int pointerId)
        {
            var eventSystem = EventSystem.current;
            return eventSystem != null && eventSystem.IsPointerOverGameObject(pointerId);
        }
    }
}
