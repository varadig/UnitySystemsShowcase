using UnityEngine;

namespace Showcase.CameraControl
{
    /// <summary>
    /// Gesture state machine for drag-pan with inertia, pinch zoom and wheel zoom.
    /// Pure C#: feed it <see cref="PointerFrame"/>s and read back <see cref="Position"/> and
    /// <see cref="OrthoSize"/>. <see cref="PanZoomCamera"/> is the thin MonoBehaviour wrapper.
    /// </summary>
    public sealed class PanZoomController
    {
        private PanZoomSettings _settings;
        private Rect _bounds;

        private int _previousCount;
        private bool _gestureIgnored;
        private bool _isDragging;
        private Vector2 _pressStart;
        private Vector2 _lastPointer;
        private float _pinchStartDistance;
        private float _pinchStartSize;

        public PanZoomController(PanZoomSettings settings, Rect worldBounds, Vector2 position, float orthoSize)
        {
            _settings = settings;
            Position = position;
            OrthoSize = orthoSize;
            SetWorldBounds(worldBounds);
        }

        public Vector2 Position { get; private set; }
        public float OrthoSize { get; private set; }
        public Vector2 Velocity { get; private set; }
        public bool IsDragging => _isDragging;
        public Rect WorldBounds => _bounds;

        public void SetSettings(PanZoomSettings settings) => _settings = settings;

        public void SetWorldBounds(Rect worldBounds)
        {
            var pad = _settings.boundsPadding;
            _bounds = new Rect(worldBounds.xMin - pad, worldBounds.yMin - pad, worldBounds.width + pad * 2f, worldBounds.height + pad * 2f);
        }

        public void Tick(in PointerFrame input, Vector2 screenSize, float deltaTime)
        {
            var aspect = screenSize.y > 0f ? screenSize.x / screenSize.y : 1f;

            if (input.PressedCount != _previousCount)
                OnPointerCountChanged(input);

            if (!_gestureIgnored)
            {
                switch (input.PressedCount)
                {
                    case 0:
                        ApplyInertia(deltaTime);
                        break;
                    case 1:
                        UpdateDrag(input.Primary, screenSize, deltaTime);
                        break;
                    default:
                        UpdatePinch(input, screenSize, aspect);
                        break;
                }
            }

            if (input.PressedCount <= 1 && !input.OverUI && Mathf.Abs(input.Scroll) > 0f)
                ZoomTo(CameraMath.WheelZoom(OrthoSize, input.Scroll, _settings.wheelZoomSpeed), input.Primary, screenSize, aspect);

            ClampToBounds(aspect);
            _previousCount = input.PressedCount;
        }

        private void OnPointerCountChanged(in PointerFrame input)
        {
            if (_previousCount == 0)
                _gestureIgnored = input.OverUI;
            if (input.PressedCount == 0)
                _gestureIgnored = false;

            // Re-anchor on every count change so lifting one finger of a pinch does not cause a jump.
            _pressStart = _lastPointer = input.Primary;
            _isDragging = _isDragging && input.PressedCount == 1;

            if (input.PressedCount >= 2)
            {
                Velocity = Vector2.zero;
                _pinchStartDistance = Vector2.Distance(input.Primary, input.Secondary);
                _pinchStartSize = OrthoSize;
                _lastPointer = (input.Primary + input.Secondary) * 0.5f;
            }
            else if (input.PressedCount == 1 && _previousCount == 0)
            {
                Velocity = Vector2.zero;
            }
        }

        private void UpdateDrag(Vector2 pointer, Vector2 screenSize, float deltaTime)
        {
            if (!_isDragging && (pointer - _pressStart).magnitude >= _settings.dragThresholdPixels)
            {
                _isDragging = true;
                _lastPointer = _pressStart;
            }

            if (!_isDragging)
                return;

            // Moving the finger right drags the world right, so the camera moves left.
            var worldDelta = -(pointer - _lastPointer) * CameraMath.WorldUnitsPerPixel(OrthoSize, screenSize.y);
            Position += worldDelta;
            Velocity = deltaTime > 0f ? worldDelta / deltaTime : Vector2.zero;
            _lastPointer = pointer;
        }

        private void UpdatePinch(in PointerFrame input, Vector2 screenSize, float aspect)
        {
            var midpoint = (input.Primary + input.Secondary) * 0.5f;
            var worldDelta = -(midpoint - _lastPointer) * CameraMath.WorldUnitsPerPixel(OrthoSize, screenSize.y);
            Position += worldDelta;
            _lastPointer = midpoint;

            var distance = Vector2.Distance(input.Primary, input.Secondary);
            ZoomTo(CameraMath.PinchZoom(_pinchStartSize, _pinchStartDistance, distance), midpoint, screenSize, aspect);
        }

        private void ApplyInertia(float deltaTime)
        {
            if (Velocity == Vector2.zero)
                return;

            Position += Velocity * deltaTime;
            Velocity = CameraMath.DecayVelocity(Velocity, _settings.inertiaDamping, deltaTime, _settings.inertiaStopSpeed);
        }

        private void ZoomTo(float requestedSize, Vector2 screenFocus, Vector2 screenSize, float aspect)
        {
            var newSize = _settings.ClampOrthoSize(requestedSize, _bounds, aspect);
            var focusWorld = CameraMath.ScreenToWorld(screenFocus, Position, OrthoSize, screenSize);
            Position = CameraMath.ZoomAroundPoint(Position, focusWorld, OrthoSize, newSize);
            OrthoSize = newSize;
        }

        private void ClampToBounds(float aspect)
        {
            OrthoSize = _settings.ClampOrthoSize(OrthoSize, _bounds, aspect);
            var clamped = CameraMath.ClampToBounds(Position, CameraMath.ViewHalfExtents(OrthoSize, aspect), _bounds);

            // Kill inertia on the axis that hit the edge, otherwise the camera "sticks" to the wall.
            var velocity = Velocity;
            if (!Mathf.Approximately(clamped.x, Position.x)) velocity.x = 0f;
            if (!Mathf.Approximately(clamped.y, Position.y)) velocity.y = 0f;
            Velocity = velocity;
            Position = clamped;
        }
    }
}
