using UnityEngine;

namespace Showcase.UI
{
    public enum UiElementKind
    {
        Floating,
        Screen,
        Overlay
    }

    public enum OffScreenMode
    {
        Hide,
        Clamp
    }

    public sealed class ScreenOptions
    {
        /// <summary>Keeps the screen below visible, for partial screens.</summary>
        public bool keepPreviousVisible;

        /// <summary>A second push of the same view-model opens another copy instead of bringing the first to the top.</summary>
        public bool allowDuplicate;
        public bool animate = true;
    }

    public sealed class OverlayOptions
    {
        /// <summary>A backdrop blocks input to everything behind the overlay, including the world.</summary>
        public bool modal;

        /// <summary>Hides FloatingUI and Screen layers while this overlay is in the stack.</summary>
        public bool hideOtherUi;

        public bool closeOnOutsideClick;

        /// <summary>Only meaningful for modal overlays, where the backdrop covers everything outside the content.</summary>
        public bool closeOnBackdropClick = true;

        public bool closeOnContentClick;
        public Color backdropColor = new Color(0f, 0f, 0f, 0.6f);
        public bool allowDuplicate;
        public bool animate = true;
    }

    public sealed class FloatingOptions
    {
        public Vector3 worldOffset;
        public Vector2 screenOffset;
        public OffScreenMode offScreen = OffScreenMode.Hide;
        public float edgeMargin = 40f;
        public bool scaleWithZoom;
        public float minScale = 0.6f;
        public float maxScale = 1.5f;
    }
}
