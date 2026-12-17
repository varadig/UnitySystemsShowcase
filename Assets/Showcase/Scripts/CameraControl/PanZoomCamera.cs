using UnityEngine;

namespace Showcase.CameraControl
{
    /// <summary>
    /// Applies <see cref="PanZoomController"/> to an orthographic camera. All gesture logic lives
    /// in the controller; this component only moves the transform and sets the ortho size.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class PanZoomCamera : MonoBehaviour
    {
        [SerializeField] private CameraRigConfig config;
        [SerializeField] private Rect worldBounds = new Rect(-10f, -10f, 20f, 20f);

        private Camera _camera;
        private PanZoomController _controller;
        private IPointerInput _input;

        public PanZoomController Controller => _controller;

        /// <summary>Lets tests or alternative input backends replace the default legacy input.</summary>
        public void SetInput(IPointerInput input) => _input = input;

        public void SetWorldBounds(Rect bounds)
        {
            worldBounds = bounds;
            _controller?.SetWorldBounds(bounds);
        }

        private void Awake()
        {
            _camera = GetComponent<Camera>();
            _camera.orthographic = true;
            _input ??= new LegacyPointerInput();

            var settings = config != null ? config.Settings : PanZoomSettings.Default;
            _controller = new PanZoomController(settings, worldBounds, transform.position, _camera.orthographicSize);
        }

        private void LateUpdate()
        {
#if UNITY_EDITOR
            // Live-tune the config asset in play mode.
            if (config != null)
                _controller.SetSettings(config.Settings);
#endif
            _controller.Tick(_input.Read(), new Vector2(Screen.width, Screen.height), Time.unscaledDeltaTime);

            var position = _controller.Position;
            transform.position = new Vector3(position.x, position.y, transform.position.z);
            _camera.orthographicSize = _controller.OrthoSize;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireCube(worldBounds.center, worldBounds.size);
        }
    }
}
