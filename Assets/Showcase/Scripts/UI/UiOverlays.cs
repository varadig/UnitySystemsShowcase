using System;
using System.Collections.Generic;
using Showcase.Binding;
using Showcase.Binding.UGUI;
using UnityEngine;
using UnityEngine.UI;

namespace Showcase.UI
{
    /// <summary>Returned by <see cref="UiOverlays.Push{TViewModel}"/>; closes the overlay and tells when it was closed.</summary>
    public sealed class OverlayHandle
    {
        private readonly UiOverlays _owner;
        private readonly Signal<object> _closed = new Signal<object>();

        internal OverlayHandle(UiOverlays owner, UiElement element)
        {
            _owner = owner;
            Element = element;
        }

        internal UiElement Element { get; }

        public bool IsClosed { get; private set; }

        /// <summary>The value the overlay was closed with, if any.</summary>
        public object Result { get; private set; }

        /// <summary>Fires once, with the result, when the overlay leaves the stack.</summary>
        public ISignal<object> Closed => _closed;

        public void Close(object result = null) => _owner.Close(this, result);

        internal void Complete(object result)
        {
            IsClosed = true;
            Result = result;
            _closed.Fire(result);
        }
    }

    /// <summary>
    /// Overlays opened over the scene and screens, centered, each on its own sub-layer. A modal
    /// overlay gets a backdrop that blocks everything behind it.
    /// </summary>
    public sealed class UiOverlays
    {
        private readonly UiService _ui;
        private readonly UiRoot _root;
        private readonly UiStack<UiElement> _stack = new UiStack<UiElement>(protectRoot: false);

        internal UiOverlays(UiService ui, UiRoot root)
        {
            _ui = ui;
            _root = root;
        }

        public int Count => _stack.Count;

        /// <summary>View-model of the top overlay, or null.</summary>
        public object Top => _stack.Top?.ViewModel;

        internal UiElement TopElement => _stack.Top;

        public bool Contains(object viewModel) => Find(viewModel) != null;

        public OverlayHandle Push<TViewModel>(TViewModel viewModel, OverlayOptions options = null, bool owned = false) where TViewModel : class
        {
            if (viewModel == null) throw new ArgumentNullException(nameof(viewModel));

            options = options ?? new OverlayOptions();
            var existing = options.allowDuplicate ? null : Find(viewModel);
            if (existing != null)
            {
                _stack.Push(existing);
                MoveToFront(existing);
                _ui.Refresh();
                return existing.Handle;
            }

            var entry = _ui.Resolve(typeof(TViewModel), UiElementKind.Overlay);
            var wrapper = new GameObject("Overlay", typeof(RectTransform)).GetComponent<RectTransform>();
            wrapper.SetParent(_root.OverlayLayer, false);
            UiLayout.Stretch(wrapper);

            if (options.modal)
            {
                var backdrop = new GameObject("Backdrop", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
                backdrop.SetParent(wrapper, false);
                UiLayout.Stretch(backdrop);
                backdrop.GetComponent<Image>().color = options.backdropColor;
            }

            var instance = _ui.CreateView(entry, wrapper);
            var content = (RectTransform)instance.transform;
            UiLayout.Center(content);

            var element = new UiElement
            {
                Root = wrapper.gameObject,
                Content = content,
                View = instance.GetComponent<IBindableView>(),
                Group = UiElement.EnsureGroup(wrapper.gameObject),
                OverlayOptions = options
            };
            element.Handle = new OverlayHandle(this, element);
            element.Bind(viewModel, owned);

            _stack.Push(element);
            _ui.Refresh();
            _ui.Play(element, show: true, options.animate, null);
            return element.Handle;
        }

        /// <returns>False when there was no overlay.</returns>
        public bool Pop()
        {
            var top = _stack.Top;
            if (top == null)
                return false;

            Close(top.Handle, null);
            return true;
        }

        /// <summary>Closes every overlay, top first.</summary>
        public void PopToRoot()
        {
            while (Pop()) { }
        }

        internal void Close(OverlayHandle handle, object result)
        {
            var element = handle.Element;
            if (handle.IsClosed || !_stack.Remove(element))
                return;

            _ui.Refresh();
            element.Group.interactable = element.Group.blocksRaycasts = false;
            _ui.Play(element, show: false, element.OverlayOptions.animate, () =>
            {
                element.Release();
                UnityEngine.Object.Destroy(element.Root);
            });
            handle.Complete(result);
        }

        internal IReadOnlyList<OverlayOptions> OptionsList()
        {
            var list = new List<OverlayOptions>(_stack.Count);
            foreach (var element in _stack)
                list.Add(element.OverlayOptions);
            return list;
        }

        internal void Apply(LayerState[] states)
        {
            for (var i = 0; i < _stack.Count; i++)
                _stack[i].Apply(states[i]);
        }

        internal void Clear()
        {
            foreach (var element in _stack)
            {
                element.Release();
                if (element.Root != null)
                    UnityEngine.Object.Destroy(element.Root);
            }
        }

        private UiElement Find(object viewModel)
        {
            foreach (var element in _stack)
            {
                if (ReferenceEquals(element.ViewModel, viewModel))
                    return element;
            }
            return null;
        }

        private static void MoveToFront(UiElement element) => element.Root.transform.SetAsLastSibling();
    }
}
