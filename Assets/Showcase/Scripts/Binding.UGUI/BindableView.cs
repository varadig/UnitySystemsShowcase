using System;
using UnityEngine;

namespace Showcase.Binding.UGUI
{
    /// <summary>Non-generic face of <see cref="BindableView{TViewModel}"/>, for code that creates views by view-model type.</summary>
    public interface IBindableView
    {
        Type ViewModelType { get; }
        void BindViewModel(object viewModel);
        void Unbind();
    }

    /// <summary>
    /// Base class for views bound to a view-model. Calling <see cref="Bind"/> again releases
    /// the previous bindings first, so pooled/reused views never leak subscriptions.
    /// </summary>
    public abstract class BindableView<TViewModel> : MonoBehaviour, IBindableView where TViewModel : class
    {
        private readonly DisposeBag _bindings = new DisposeBag();

        protected TViewModel ViewModel { get; private set; }

        public Type ViewModelType => typeof(TViewModel);

        void IBindableView.BindViewModel(object viewModel) => Bind((TViewModel)viewModel);

        public void Bind(TViewModel viewModel)
        {
            Unbind();
            ViewModel = viewModel;
            if (viewModel != null)
                OnBind(viewModel, _bindings);
        }

        public void Unbind()
        {
            _bindings.Dispose();
            ViewModel = null;
        }

        protected abstract void OnBind(TViewModel viewModel, DisposeBag bindings);

        protected virtual void OnDestroy() => Unbind();
    }
}
