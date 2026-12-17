using System;
using System.Collections.Generic;
using UnityEngine;

namespace Showcase.UI
{
    public sealed class FloatingHandle : IDisposable
    {
        private readonly UiFloating _owner;

        internal FloatingHandle(UiFloating owner, UiElement element, Transform anchor, FloatingOptions options, float referenceOrthoSize)
        {
            _owner = owner;
            Element = element;
            Anchor = anchor;
            Options = options;
            ReferenceOrthoSize = referenceOrthoSize;
            IsActive = true;
        }

        internal UiElement Element { get; }
        internal Transform Anchor { get; }
        internal FloatingOptions Options { get; }
        internal float ReferenceOrthoSize { get; }

        public bool IsActive { get; internal set; }

        /// <summary>Hides the element and returns its view to the pool.</summary>
        public void Dispose() => _owner.Release(this);
    }

    /// <summary>
    /// UI attached to a world anchor, any number at once. Views are pooled per view-model type.
    /// Positions are recomputed after the camera moved; a destroyed anchor hides its element.
    /// </summary>
    public sealed class UiFloating
    {
        private readonly UiService _ui;
        private readonly UiRoot _root;
        private readonly List<FloatingHandle> _active = new List<FloatingHandle>();
        private readonly Dictionary<Type, Stack<UiElement>> _pool = new Dictionary<Type, Stack<UiElement>>();

        internal UiFloating(UiService ui, UiRoot root)
        {
            _ui = ui;
            _root = root;
        }

        public int Count => _active.Count;

        public int PooledCount
        {
            get
            {
                var count = 0;
                foreach (var stack in _pool.Values)
                    count += stack.Count;
                return count;
            }
        }

        public FloatingHandle Show<TViewModel>(TViewModel viewModel, Transform anchor, FloatingOptions options = null, bool owned = false)
            where TViewModel : class
        {
            if (viewModel == null) throw new ArgumentNullException(nameof(viewModel));
            if (anchor == null) throw new ArgumentNullException(nameof(anchor));

            var element = Take(typeof(TViewModel));
            element.Bind(viewModel, owned);

            var camera = _root.WorldCamera;
            var reference = camera != null && camera.orthographic ? camera.orthographicSize : 1f;
            var handle = new FloatingHandle(this, element, anchor, options ?? new FloatingOptions(), reference);
            _active.Add(handle);
            _ui.Refresh();
            Place(handle);
            return handle;
        }

        internal void Release(FloatingHandle handle)
        {
            if (!handle.IsActive)
                return;

            handle.IsActive = false;
            _active.Remove(handle);

            var element = handle.Element;
            var type = element.View.ViewModelType;
            element.Release();

            // The scene may already be gone when the container disposes its services.
            if (element.Root == null)
                return;

            element.Root.SetActive(false);
            _pool[type].Push(element);
        }

        internal void Apply(LayerState[] states)
        {
            for (var i = 0; i < _active.Count; i++)
                _active[i].Element.Apply(states[i]);
        }

        internal void Reposition()
        {
            for (var i = _active.Count - 1; i >= 0; i--)
            {
                var handle = _active[i];
                if (handle.Anchor == null)
                    Release(handle);
                else if (handle.Element.Root.activeSelf)
                    Place(handle);
            }
        }

        internal void Clear()
        {
            for (var i = _active.Count - 1; i >= 0; i--)
                Release(_active[i]);

            foreach (var stack in _pool.Values)
            {
                foreach (var element in stack)
                {
                    if (element.Root != null)
                        UnityEngine.Object.Destroy(element.Root);
                }
            }
            _pool.Clear();
        }

        private UiElement Take(Type viewModelType)
        {
            if (!_pool.TryGetValue(viewModelType, out var stack))
                _pool[viewModelType] = stack = new Stack<UiElement>();

            if (stack.Count > 0)
            {
                var pooled = stack.Pop();
                pooled.Root.SetActive(true);
                return pooled;
            }

            var entry = _ui.Resolve(viewModelType, UiElementKind.Floating);
            var instance = _ui.CreateView(entry, _root.FloatingLayer);
            var content = (RectTransform)instance.transform;
            UiLayout.Center(content);
            return new UiElement
            {
                Root = instance,
                Content = content,
                View = instance.GetComponent<Showcase.Binding.UGUI.IBindableView>(),
                Group = UiElement.EnsureGroup(instance)
            };
        }

        private void Place(FloatingHandle handle)
        {
            var camera = _root.WorldCamera;
            if (camera == null)
                return;

            var options = handle.Options;
            var projected = camera.WorldToScreenPoint(handle.Anchor.position + options.worldOffset);
            var screenSize = new Vector2(camera.pixelWidth, camera.pixelHeight);
            var placement = FloatingProjection.Place(projected, projected.z > 0f, screenSize, options);

            var group = handle.Element.Group;
            group.alpha = placement.Visible ? 1f : 0f;
            group.blocksRaycasts = placement.Visible && handle.Element.Interactive;
            if (!placement.Visible)
                return;

            RectTransformUtility.ScreenPointToLocalPointInRectangle(_root.FloatingLayer, placement.ScreenPosition, _root.UiCamera, out var local);
            handle.Element.Content.anchoredPosition = local;

            var zoom = camera.orthographic ? camera.orthographicSize : handle.ReferenceOrthoSize;
            handle.Element.Content.localScale = Vector3.one * FloatingProjection.ZoomScale(handle.ReferenceOrthoSize, zoom, options);
        }
    }
}
