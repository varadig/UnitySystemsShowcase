using UnityEngine;

namespace Showcase.CameraControl
{
    /// <summary>
    /// Stateless math for an orthographic pan/zoom camera. Kept free of Camera/Input so it can
    /// be unit tested in EditMode without a scene.
    /// </summary>
    public static class CameraMath
    {
        public static Vector2 ViewHalfExtents(float orthoSize, float aspect) =>
            new Vector2(orthoSize * aspect, orthoSize);

        public static float WorldUnitsPerPixel(float orthoSize, float screenHeight) =>
            screenHeight > 0f ? 2f * orthoSize / screenHeight : 0f;

        public static Vector2 ScreenToWorld(Vector2 screenPoint, Vector2 cameraPosition, float orthoSize, Vector2 screenSize)
        {
            var fromCenter = screenPoint - screenSize * 0.5f;
            return cameraPosition + fromCenter * WorldUnitsPerPixel(orthoSize, screenSize.y);
        }

        /// <summary>
        /// Clamps the camera so its view stays inside <paramref name="bounds"/>. On an axis where
        /// the view is larger than the bounds the camera is centred instead, which avoids jitter
        /// between the two edges.
        /// </summary>
        public static Vector2 ClampToBounds(Vector2 center, Vector2 halfExtents, Rect bounds)
        {
            return new Vector2(
                ClampAxis(center.x, halfExtents.x, bounds.xMin, bounds.xMax),
                ClampAxis(center.y, halfExtents.y, bounds.yMin, bounds.yMax));
        }

        /// <summary>The largest ortho size at which the whole view still fits inside the bounds.</summary>
        public static float MaxOrthoSizeForBounds(Rect bounds, float aspect)
        {
            if (aspect <= 0f)
                return bounds.height * 0.5f;
            return Mathf.Min(bounds.height * 0.5f, bounds.width * 0.5f / aspect);
        }

        /// <summary>
        /// Returns the camera position that keeps <paramref name="focusWorld"/> under the same
        /// screen point after changing ortho size (zoom towards cursor / pinch centre).
        /// </summary>
        public static Vector2 ZoomAroundPoint(Vector2 cameraPosition, Vector2 focusWorld, float oldSize, float newSize)
        {
            if (oldSize <= 0f)
                return cameraPosition;
            return focusWorld + (cameraPosition - focusWorld) * (newSize / oldSize);
        }

        /// <summary>
        /// Exponential decay is frame-rate independent, unlike multiplying by a constant each frame.
        /// </summary>
        public static Vector2 DecayVelocity(Vector2 velocity, float damping, float deltaTime, float stopSpeed)
        {
            var decayed = velocity * Mathf.Exp(-damping * deltaTime);
            return decayed.sqrMagnitude < stopSpeed * stopSpeed ? Vector2.zero : decayed;
        }

        public static float PinchZoom(float startSize, float startDistance, float currentDistance)
        {
            if (startDistance <= 0f || currentDistance <= 0f)
                return startSize;
            return startSize * startDistance / currentDistance;
        }

        /// <summary>Multiplicative so each wheel notch feels the same at every zoom level.</summary>
        public static float WheelZoom(float orthoSize, float scrollDelta, float speed) =>
            orthoSize * Mathf.Exp(-scrollDelta * speed);

        private static float ClampAxis(float center, float halfExtent, float min, float max)
        {
            if (max - min <= halfExtent * 2f)
                return (min + max) * 0.5f;
            return Mathf.Clamp(center, min + halfExtent, max - halfExtent);
        }
    }
}
