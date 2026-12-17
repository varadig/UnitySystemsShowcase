using System;
using System.Collections.Generic;
using Showcase.Binding.UGUI;
using UnityEngine;

namespace Showcase.UI
{
    /// <summary>
    /// Full-screen layers. The first screen is the root (the HUD) and cannot be popped; only the
    /// top screen is visible unless it keeps the previous one visible.
    /// </summary>
    public sealed class UiScreens
    {
        private readonly UiService _ui;
        private readonly UiRoot _root;
        private readonly UiStack<UiElement> _stack = new UiStack<UiElement>(protectRoot: true);

        internal UiScreens(UiService ui, UiRoot root)
        {
            _ui = ui;
            _root = root;
        }

        public int Count => _stack.Count;

        /// <summary>View-model of the top screen, or null.</summary>
        public object Top => _stack.Top?.ViewModel;

        public bool Contains(object viewModel) => Find(viewModel) != null;

        /// <summary>Sets the root screen once, at start-up.</summary>
        public void SetRoot<TViewModel>(TViewModel viewModel, bool owned = false) where TViewModel : class
        {
            if (_stack.Count > 0)
                throw new InvalidOperationException("The root screen is already set.");

            Add(typeof(TViewModel), viewModel, new ScreenOptions { animate = false }, owned);
        }

        public void Push<TViewModel>(TViewModel viewModel, ScreenOptions options = null, bool owned = false) where TViewModel : class
        {
            if (_stack.Count == 0)
                throw new InvalidOperationException("Set the root screen before pushing.");

            options = options ?? new ScreenOptions();
            var existing = options.allowDuplicate ? null : Find(viewModel);
            if (existing != null)
            {
                _stack.Push(existing);
                _ui.Refresh();
                return;
            }

            Add(typeof(TViewModel), viewModel, options, owned);
        }

        /// <summary>Swaps the top screen for a new one; the root cannot be replaced.</summary>
        public void Replace<TViewModel>(TViewModel viewModel, ScreenOptions options = null, bool owned = false) where TViewModel : class
        {
            if (_stack.Count <= 1)
                throw new InvalidOperationException("The root screen cannot be replaced.");

            Pop();
            Push(viewModel, options, owned);
        }

        /// <returns>False when only the root is left.</returns>
        public bool Pop()
        {
            var element = _stack.Pop();
            if (element == null)
                return false;

            _ui.Refresh();
            Retire(element);
            return true;
        }

        public void PopToRoot()
        {
            while (Pop()) { }
        }

        internal IReadOnlyList<ScreenOptions> OptionsList()
        {
            var list = new List<ScreenOptions>(_stack.Count);
            foreach (var element in _stack)
                list.Add(element.ScreenOptions);
            return list;
        }

        internal void Apply(LayerState[] states)
        {
            for (var i = 0; i < _stack.Count; i++)
                _stack[i].Apply(states[i]);
        }

        /// <summary>
        /// Removes every screen including the root, without animation. The scene that set the root
        /// calls this when it unloads, because the UI service outlives scenes.
        /// </summary>
        public void Reset()
        {
            foreach (var element in _stack)
            {
                element.Release();
                if (element.Root != null)
                    UnityEngine.Object.Destroy(element.Root);
            }

            _stack.Clear();
            _ui.Refresh();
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

        private void Add(Type viewModelType, object viewModel, ScreenOptions options, bool owned)
        {
            var entry = _ui.Resolve(viewModelType, UiElementKind.Screen);
            var instance = _ui.CreateView(entry, _root.ScreenLayer);
            var content = (RectTransform)instance.transform;
            UiLayout.Stretch(content);

            var element = new UiElement
            {
                Root = instance,
                Content = content,
                View = instance.GetComponent<IBindableView>(),
                Group = UiElement.EnsureGroup(instance),
                ScreenOptions = options
            };
            element.Bind(viewModel, owned);

            _stack.Push(element);
            _ui.Refresh();
            _ui.Play(element, show: true, options.animate, null);
        }

        private void Retire(UiElement element)
        {
            element.Group.interactable = element.Group.blocksRaycasts = false;
            _ui.Play(element, show: false, element.ScreenOptions.animate, () =>
            {
                element.Release();
                UnityEngine.Object.Destroy(element.Root);
            });
        }
    }
}
