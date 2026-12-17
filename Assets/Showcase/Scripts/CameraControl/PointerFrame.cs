using UnityEngine;

namespace Showcase.CameraControl
{
    /// <summary>
    /// One frame of pointer input, already reduced to what the camera needs. Decouples the
    /// controller from the input backend (legacy Input, Input System, tests, replays).
    /// </summary>
    public readonly struct PointerFrame
    {
        public readonly int PressedCount;
        public readonly Vector2 Primary;
        public readonly Vector2 Secondary;
        public readonly float Scroll;
        public readonly bool OverUI;

        public PointerFrame(int pressedCount, Vector2 primary, Vector2 secondary = default, float scroll = 0f, bool overUI = false)
        {
            PressedCount = pressedCount;
            Primary = primary;
            Secondary = secondary;
            Scroll = scroll;
            OverUI = overUI;
        }

        public static PointerFrame Released(Vector2 hover = default) => new PointerFrame(0, hover);
    }

    public interface IPointerInput
    {
        PointerFrame Read();
    }
}
