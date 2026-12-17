using Showcase.CameraControl;
using UnityEngine;
using VContainer.Unity;

namespace Showcase.Demo
{
    /// <summary>Tapping a building opens its panel; tapping empty board closes the open panel.</summary>
    public sealed class BoardTapRouter : ITickable
    {
        private readonly IPointerInput _input;
        private readonly PanZoomCamera _camera;
        private readonly BuildingDirectory _buildings;
        private readonly UiPopups _popups;
        private readonly TapDetector _tapDetector;

        public BoardTapRouter(IPointerInput input, PanZoomCamera camera, BuildingDirectory buildings, UiPopups popups, CameraRigConfig cameraConfig)
        {
            _input = input;
            _camera = camera;
            _buildings = buildings;
            _popups = popups;
            _tapDetector = new TapDetector(cameraConfig.Settings.dragThresholdPixels);
        }

        public void Tick()
        {
            if (!_tapDetector.Tick(_input.Read(), Time.unscaledDeltaTime, out var screenPoint))
                return;

            var hit = _buildings.HitTest(_camera.ScreenToWorld(screenPoint));
            if (hit != null)
                _popups.Toggle(hit.Popup);
            else
                _popups.Close();
        }
    }
}
