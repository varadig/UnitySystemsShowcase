using UnityEngine;

namespace Showcase.UI
{
    public readonly struct FloatingPlacement
    {
        public readonly bool Visible;
        public readonly Vector2 ScreenPosition;

        public FloatingPlacement(bool visible, Vector2 screenPosition)
        {
            Visible = visible;
            ScreenPosition = screenPosition;
        }
    }

    /// <summary>Pure screen-space rules for FloatingUI, kept free of Camera so they are unit tested.</summary>
    public static class FloatingProjection
    {
        /// <param name="projectedPoint">The anchor's screen point; <paramref name="inFrontOfCamera"/> is false when it is behind the camera.</param>
        public static FloatingPlacement Place(Vector2 projectedPoint, bool inFrontOfCamera, Vector2 screenSize, FloatingOptions options)
        {
            var point = projectedPoint + options.screenOffset;
            var onScreen = inFrontOfCamera && point.x >= 0f && point.x <= screenSize.x && point.y >= 0f && point.y <= screenSize.y;
            if (onScreen)
                return new FloatingPlacement(true, point);

            if (options.offScreen == OffScreenMode.Hide || !inFrontOfCamera)
                return new FloatingPlacement(false, point);

            var margin = Mathf.Min(options.edgeMargin, Mathf.Min(screenSize.x, screenSize.y) * 0.5f);
            var clamped = new Vector2(
                Mathf.Clamp(point.x, margin, screenSize.x - margin),
                Mathf.Clamp(point.y, margin, screenSize.y - margin));
            return new FloatingPlacement(true, clamped);
        }

        /// <summary>Scale 1 at the zoom the element was shown at; zooming in grows it, within the limits.</summary>
        public static float ZoomScale(float referenceOrthoSize, float currentOrthoSize, FloatingOptions options)
        {
            if (!options.scaleWithZoom || currentOrthoSize <= 0f)
                return 1f;
            return Mathf.Clamp(referenceOrthoSize / currentOrthoSize, options.minScale, options.maxScale);
        }
    }
}
