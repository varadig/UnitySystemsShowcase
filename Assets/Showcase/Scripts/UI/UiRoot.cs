using System;
using UnityEngine;
using UnityEngine.UI;

namespace Showcase.UI
{
    /// <summary>
    /// Scene side of the UI system: the three layers (back to front: floating, screen, overlay),
    /// a blocker that swallows pointer input during transitions, and the frame callbacks the
    /// service needs. Place it on the canvas; it holds no UI logic of its own.
    /// </summary>
    [DefaultExecutionOrder(100)]
    [RequireComponent(typeof(Canvas))]
    public sealed class UiRoot : MonoBehaviour
    {
        private GameObject _inputBlocker;

        /// <summary>Set by the current scene; null (or destroyed) hides floating UI.</summary>
        public Camera WorldCamera { get; set; }

        /// <summary>The camera that renders the canvas, or null for a screen-space overlay canvas.</summary>
        public Camera UiCamera
        {
            get
            {
                var canvas = GetComponent<Canvas>();
                return canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            }
        }
        public RectTransform FloatingLayer { get; private set; }
        public RectTransform ScreenLayer { get; private set; }
        public RectTransform OverlayLayer { get; private set; }

        public event Action Updated;

        /// <summary>Runs after the camera's own LateUpdate, so floating elements follow the final camera position.</summary>
        public event Action LateUpdated;

        public void SetInputBlocked(bool blocked) => _inputBlocker.SetActive(blocked);

        private void Awake()
        {
            FloatingLayer = CreateLayer("Floating");
            ScreenLayer = CreateLayer("Screens");
            OverlayLayer = CreateLayer("Overlays");

            _inputBlocker = CreateLayer("Input Blocker").gameObject;
            _inputBlocker.AddComponent<Image>().color = Color.clear;
            _inputBlocker.SetActive(false);
        }

        private void Update() => Updated?.Invoke();

        private void LateUpdate() => LateUpdated?.Invoke();

        private RectTransform CreateLayer(string layerName)
        {
            var layer = new GameObject(layerName, typeof(RectTransform)).GetComponent<RectTransform>();
            layer.SetParent(transform, false);
            UiLayout.Stretch(layer);
            return layer;
        }
    }

    internal static class UiLayout
    {
        public static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        public static void Center(RectTransform rect)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
        }
    }
}
