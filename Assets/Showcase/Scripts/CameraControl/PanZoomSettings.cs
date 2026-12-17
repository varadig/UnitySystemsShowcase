using System;
using UnityEngine;

namespace Showcase.CameraControl
{
    [Serializable]
    public struct PanZoomSettings
    {
        [Tooltip("Closest zoom (smallest orthographic size).")]
        [Min(0.1f)] public float minOrthoSize;

        [Tooltip("Furthest zoom. Also limited at runtime so the view never exceeds the world bounds.")]
        [Min(0.1f)] public float maxOrthoSize;

        [Tooltip("Mouse wheel zoom strength per notch.")]
        [Range(0.01f, 1f)] public float wheelZoomSpeed;

        [Tooltip("How fast a flung camera slows down. Higher = stops sooner.")]
        [Min(0f)] public float inertiaDamping;

        [Tooltip("Below this speed (world units/s) inertia stops completely.")]
        [Min(0f)] public float inertiaStopSpeed;

        [Tooltip("Pixels a pointer must travel before a press becomes a drag, so taps stay taps.")]
        [Min(0f)] public float dragThresholdPixels;

        [Tooltip("Extra world units allowed around the board.")]
        [Min(0f)] public float boundsPadding;

        public static PanZoomSettings Default => new PanZoomSettings
        {
            minOrthoSize = 2f,
            maxOrthoSize = 12f,
            wheelZoomSpeed = 0.15f,
            inertiaDamping = 5f,
            inertiaStopSpeed = 0.05f,
            dragThresholdPixels = 8f,
            boundsPadding = 1f,
        };

        public float ClampOrthoSize(float size, Rect bounds, float aspect)
        {
            var max = Mathf.Min(maxOrthoSize, CameraMath.MaxOrthoSizeForBounds(bounds, aspect));
            return Mathf.Clamp(size, Mathf.Min(minOrthoSize, max), max);
        }
    }
}
