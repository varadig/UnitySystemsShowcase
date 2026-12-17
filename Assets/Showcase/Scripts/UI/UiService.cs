using System;
using System.Collections.Generic;
using UnityEngine;

namespace Showcase.UI
{
    /// <summary>
    /// Creates UI from a catalog by view-model and manages the three element types: pooled
    /// <see cref="Floating"/> elements that follow world anchors, a <see cref="Screens"/> stack
    /// with a protected root, and an <see cref="Overlays"/> stack with modal and close options.
    /// Container-agnostic: views are created through <see cref="IUiViewFactory"/>.
    /// </summary>
    public sealed class UiService : IUiService, IDisposable
    {
        private readonly UiRoot _root;
        private readonly IUiViewFactory _factory;
        private readonly UiCatalog _catalog;
        private readonly IUiInput _input;
        private readonly UiTransitions _transitions = new UiTransitions();

        private UiVisibility _visibility;
        private bool _wasPressed;
        private bool _worldLockedUntilRelease;

        public UiService(UiRoot root, IUiViewFactory factory, UiCatalog catalog, IUiInput input = null)
        {
            _root = root ?? throw new ArgumentNullException(nameof(root));
            _factory = factory ?? throw new ArgumentNullException(nameof(factory));
            _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            _input = input ?? new LegacyUiInput();

            Floating = new UiFloating(this, root);
            Screens = new UiScreens(this, root);
            Overlays = new UiOverlays(this, root);
            Refresh();

            _root.Updated += OnUpdate;
            _root.LateUpdated += Floating.Reposition;
        }

        public Camera WorldCamera
        {
            get => _root.WorldCamera;
            set => _root.WorldCamera = value;
        }

        public UiFloating Floating { get; }
        public UiScreens Screens { get; }
        public UiOverlays Overlays { get; }

        /// <summary>The overlay closed by the pointer press that is still held or was just released; null after the next press.</summary>
        public OverlayHandle ClosedByCurrentPress { get; private set; }

        /// <summary>True while a modal overlay is open, so camera pan/zoom and board taps must be ignored.</summary>
        public bool BlocksWorldInput => _visibility.BlocksWorldInput || _worldLockedUntilRelease;

        /// <summary>True while a view fades or scales in or out; pointer input is locked meanwhile.</summary>
        public bool IsTransitioning => _transitions.IsRunning;

        public float TransitionSeconds
        {
            get => _transitions.Seconds;
            set => _transitions.Seconds = value;
        }

        /// <summary>Closes the top overlay, otherwise the top screen; the root screen stays.</summary>
        /// <returns>True if something was closed.</returns>
        public bool Back() => Overlays.Pop() || Screens.Pop();

        public void Dispose()
        {
            _root.Updated -= OnUpdate;
            _root.LateUpdated -= Floating.Reposition;
            Overlays.Clear();
            Screens.Reset();
            Floating.Clear();
        }

        internal UiCatalog.Entry Resolve(Type viewModelType, UiElementKind expected)
        {
            var entry = _catalog.Find(viewModelType);
            if (entry.kind != expected)
                throw new InvalidOperationException($"{viewModelType.Name} is a {entry.kind} in the catalog, not a {expected}.");
            return entry;
        }

        internal GameObject CreateView(UiCatalog.Entry entry, Transform parent) => _factory.Create(entry.prefab, parent);

        internal void Play(UiElement element, bool show, bool animate, Action onDone) =>
            _transitions.Play(element.Group, element.Content, show, animate, onDone);

        internal void Refresh()
        {
            _visibility = UiVisibilityPolicy.Compute(Screens.OptionsList(), Overlays.OptionsList(), Floating.Count);
            Screens.Apply(_visibility.Screens);
            Overlays.Apply(_visibility.Overlays);
            Floating.Apply(_visibility.Floating);
        }

        private void OnUpdate()
        {
            _transitions.Tick(Time.unscaledDeltaTime);
            _root.SetInputBlocked(_transitions.IsRunning);

            var pressed = _input.TryGetPointer(out var position);
            var pressStarted = pressed && !_wasPressed;
            _wasPressed = pressed;
            if (!pressed)
                _worldLockedUntilRelease = false;
            if (pressStarted)
                ClosedByCurrentPress = null;

            if (_transitions.IsRunning)
                return;

            if (_input.BackPressed())
                Back();
            else if (pressStarted)
                HandlePress(position);
        }

        /// <summary>
        /// Applies a pointer press: closes the top overlay if the press is on its content or
        /// outside it and the overlay's options say so. Called by the frame tick; public so tests can press without a device.
        /// </summary>
        public void HandlePress(Vector2 position)
        {
            var top = Overlays.TopElement;
            if (top == null)
                return;

            var inside = RectTransformUtility.RectangleContainsScreenPoint(top.Content, position, _root.UiCamera);
            var index = UiClosePolicy.OverlayToClose(Overlays.OptionsList(), inside ? ClickArea.Content : ClickArea.Outside);
            if (index < 0)
                return;

            ClosedByCurrentPress = top.Handle;
            // The release of this press must not reach the world once the backdrop is gone.
            _worldLockedUntilRelease = top.OverlayOptions.modal;
            top.Handle.Close();
        }
    }
}
