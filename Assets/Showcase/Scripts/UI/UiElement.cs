using System;
using Showcase.Binding.UGUI;
using UnityEngine;

namespace Showcase.UI
{
    /// <summary>One live view: its view-model, the object that is shown or hidden, and the options it was opened with.</summary>
    internal sealed class UiElement
    {
        public object ViewModel;
        public bool Owned;
        public GameObject Root;
        public RectTransform Content;
        public IBindableView View;
        public CanvasGroup Group;
        public bool Interactive;
        public ScreenOptions ScreenOptions;
        public OverlayOptions OverlayOptions;
        public OverlayHandle Handle;

        public void Bind(object viewModel, bool owned)
        {
            ViewModel = viewModel;
            Owned = owned;
            View.BindViewModel(viewModel);
        }

        public void Apply(LayerState state)
        {
            Root.SetActive(state.Visible);
            Interactive = state.Interactive;
            Group.interactable = Group.blocksRaycasts = state.Interactive;
        }

        /// <summary>Drops the bindings and disposes the view-model if the UI owns it.</summary>
        public void Release()
        {
            View.Unbind();
            if (Owned && ViewModel is IDisposable disposable)
                disposable.Dispose();
            ViewModel = null;
        }

        public static CanvasGroup EnsureGroup(GameObject target)
        {
            var group = target.GetComponent<CanvasGroup>();
            return group != null ? group : target.AddComponent<CanvasGroup>();
        }
    }
}
