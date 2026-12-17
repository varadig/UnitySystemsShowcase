using System.Collections.Generic;

namespace Showcase.UI
{
    public readonly struct LayerState
    {
        public readonly bool Visible;
        public readonly bool Interactive;

        public LayerState(bool visible, bool interactive)
        {
            Visible = visible;
            Interactive = interactive;
        }
    }

    /// <summary>What to show and what may receive input; every list is ordered bottom to top.</summary>
    public sealed class UiVisibility
    {
        public LayerState[] Screens;
        public LayerState[] Overlays;
        public bool[] Backdrops;
        public LayerState[] Floating;

        /// <summary>True while a modal overlay is open: camera pan/zoom and board taps must be ignored.</summary>
        public bool BlocksWorldInput;
    }

    /// <summary>
    /// Pure rules for layering. Overlays are always visible; a modal one makes everything below it
    /// non-interactive, and <c>hideOtherUi</c> hides the floating and screen layers outright.
    /// </summary>
    public static class UiVisibilityPolicy
    {
        public static UiVisibility Compute(IReadOnlyList<ScreenOptions> screens, IReadOnlyList<OverlayOptions> overlays, int floatingCount)
        {
            var topModal = -1;
            var hideOtherUi = false;
            for (var i = 0; i < overlays.Count; i++)
            {
                if (overlays[i].modal)
                    topModal = i;
                hideOtherUi |= overlays[i].hideOtherUi;
            }

            var worldBlocked = topModal >= 0;
            var visibility = new UiVisibility
            {
                Screens = new LayerState[screens.Count],
                Overlays = new LayerState[overlays.Count],
                Backdrops = new bool[overlays.Count],
                Floating = new LayerState[floatingCount],
                BlocksWorldInput = worldBlocked
            };

            // The top screen shows; each one below shows only while the screen above keeps it visible.
            var show = !hideOtherUi;
            for (var i = screens.Count - 1; i >= 0; i--)
            {
                visibility.Screens[i] = new LayerState(show, show && !worldBlocked);
                show &= screens[i].keepPreviousVisible;
            }

            for (var i = 0; i < overlays.Count; i++)
            {
                visibility.Overlays[i] = new LayerState(true, i >= topModal);
                visibility.Backdrops[i] = overlays[i].modal;
            }

            var floating = new LayerState(!hideOtherUi, !hideOtherUi && !worldBlocked);
            for (var i = 0; i < floatingCount; i++)
                visibility.Floating[i] = floating;

            return visibility;
        }
    }

    public enum ClickArea
    {
        Content,

        /// <summary>Anywhere outside the content; for a modal overlay that is the backdrop.</summary>
        Outside
    }

    public static class UiClosePolicy
    {
        public static bool ShouldClose(OverlayOptions options, ClickArea area)
        {
            if (area == ClickArea.Content)
                return options.closeOnContentClick;

            return options.modal
                ? options.closeOnBackdropClick || options.closeOnOutsideClick
                : options.closeOnOutsideClick;
        }

        /// <summary>Only the top overlay reacts, so one click closes at most one overlay.</summary>
        /// <returns>Index of the overlay to close, or -1.</returns>
        public static int OverlayToClose(IReadOnlyList<OverlayOptions> overlays, ClickArea areaOnTop)
        {
            var top = overlays.Count - 1;
            return top >= 0 && ShouldClose(overlays[top], areaOnTop) ? top : -1;
        }
    }
}
