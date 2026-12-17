using UnityEngine;

namespace Showcase.UI
{
    /// <summary>
    /// What game code injects to show UI. Any manager or presenter, in any scope, opens its views
    /// through this and never touches prefabs or the scene.
    /// </summary>
    public interface IUiService
    {
        UiFloating Floating { get; }
        UiScreens Screens { get; }
        UiOverlays Overlays { get; }

        /// <summary>Camera that floating UI projects through; the current scene sets it, since scenes come and go.</summary>
        Camera WorldCamera { get; set; }

        /// <summary>The overlay closed by the pointer press that is still held or was just released; null after the next press.</summary>
        OverlayHandle ClosedByCurrentPress { get; }

        /// <summary>True while a modal overlay is open, so camera pan/zoom and board taps must be ignored.</summary>
        bool BlocksWorldInput { get; }

        bool IsTransitioning { get; }
        float TransitionSeconds { get; set; }

        /// <summary>Closes the top overlay, otherwise the top screen; the root screen stays.</summary>
        bool Back();

        void HandlePress(Vector2 screenPosition);
    }
}
