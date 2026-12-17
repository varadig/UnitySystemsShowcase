using Showcase.CameraControl;
using UnityEngine;
using VContainer.Unity;

namespace Showcase.Demo
{
    /// <summary>Tapping a building toggles its panel. Closing on an outside tap is the overlay's own rule.</summary>
    public sealed class BoardTapRouter : ITickable
    {
        private readonly UiGatedInput _input;
        private readonly PanZoomCamera _camera;
        private readonly BuildingDirectory _buildings;
        private readonly TapDetector _tapDetector;

        public BoardTapRouter(UiGatedInput input, PanZoomCamera camera, BuildingDirectory buildings, CameraRigConfig cameraConfig)
        {
            _input = input;
            _camera = camera;
            _buildings = buildings;
            _tapDetector = new TapDetector(cameraConfig.Settings.dragThresholdPixels);
        }

        public void Tick()
        {
            if (!_tapDetector.Tick(_input.Read(), Time.unscaledDeltaTime, out var screenPoint))
                return;

            _buildings.HitTest(_camera.ScreenToWorld(screenPoint))?.Tap();
        }
    }
}
