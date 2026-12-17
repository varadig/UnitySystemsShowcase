using UnityEngine;

namespace Showcase.CameraControl
{
    /// <summary>
    /// Recognises a tap: one pointer pressed and released quickly without moving past the drag
    /// threshold. Shares the threshold with the camera, so a press is either a tap or a pan, never both.
    /// </summary>
    public sealed class TapDetector
    {
        private readonly float _maxMovePixels;
        private readonly float _maxDurationSeconds;

        private int _previousCount;
        private bool _candidate;
        private Vector2 _pressPosition;
        private float _pressDuration;

        public TapDetector(float maxMovePixels, float maxDurationSeconds = 0.4f)
        {
            _maxMovePixels = maxMovePixels;
            _maxDurationSeconds = maxDurationSeconds;
        }

        /// <returns>True on the frame the tap completes; <paramref name="tapPosition"/> is the press position.</returns>
        public bool Tick(in PointerFrame input, float deltaTime, out Vector2 tapPosition)
        {
            tapPosition = default;
            var tapped = false;

            if (_previousCount == 0 && input.PressedCount == 1)
            {
                _candidate = !input.OverUI;
                _pressPosition = input.Primary;
                _pressDuration = 0f;
            }
            else if (input.PressedCount > 1)
            {
                _candidate = false;
            }
            else if (input.PressedCount == 1 && _candidate)
            {
                _pressDuration += deltaTime;
                if ((input.Primary - _pressPosition).magnitude > _maxMovePixels || _pressDuration > _maxDurationSeconds)
                    _candidate = false;
            }
            else if (input.PressedCount == 0 && _previousCount == 1 && _candidate)
            {
                tapped = true;
                tapPosition = _pressPosition;
                _candidate = false;
            }

            _previousCount = input.PressedCount;
            return tapped;
        }
    }
}
