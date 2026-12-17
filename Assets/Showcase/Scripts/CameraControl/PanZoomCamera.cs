using UnityEngine;

namespace Showcase.CameraControl
{
    /// <summary>
    /// Applies <see cref="PanZoomController"/> to an orthographic camera. All gesture logic lives
    /// in the controller; this component only moves the transform and sets the ortho size.
    /// Inactive until <see cref="Initialize"/> is called (by the scene's composition root).
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class PanZoomCamera : MonoBehaviour
    {
        private Camera _camera;
        private CameraRigConfig _config;
        private PanZoomController _controller;
        private IPointerInput _input;

        public PanZoomController Controller => _controller;

        public Vector2 ScreenToWorld(Vector2 screenPoint) =>
            CameraMath.ScreenToWorld(screenPoint, transform.position, _camera.orthographicSize, new Vector2(Screen.width, Screen.height));

        public void Initialize(CameraRigConfig config, IPointerInput input, Rect worldBounds)
        {
            _camera = GetComponent<Camera>();
            _camera.orthographic = true;
            _config = config;
            _input = input;

            var settings = config != null ? config.Settings : PanZoomSettings.Default;
            _controller = new PanZoomController(settings, worldBounds, transform.position, _camera.orthographicSize);
        }

        private void LateUpdate()
        {
            if (_controller == null)
                return;
#if UNITY_EDITOR
            // Live-tune the config asset in play mode.
            if (_config != null)
                _controller.SetSettings(_config.Settings);
#endif
            _controller.Tick(_input.Read(), new Vector2(Screen.width, Screen.height), Time.unscaledDeltaTime);

            var position = _controller.Position;
            transform.position = new Vector3(position.x, position.y, transform.position.z);
            _camera.orthographicSize = _controller.OrthoSize;
        }

        private void OnDrawGizmosSelected()
        {
            if (_controller == null)
                return;
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireCube(_controller.WorldBounds.center, _controller.WorldBounds.size);
        }
    }
}
