using Showcase.Binding;
using Showcase.Binding.UGUI;
using UnityEngine;
using UnityEngine.UI;

namespace Showcase.Demo
{
    public sealed class UpgradeConfirmView : BindableView<UpgradeConfirmViewModel>
    {
        [SerializeField] private Text message;
        [SerializeField] private Button confirmButton;
        [SerializeField] private Button cancelButton;

        protected override void OnBind(UpgradeConfirmViewModel viewModel, DisposeBag bindings)
        {
            message.BindText(viewModel.Message).AddTo(bindings);
            confirmButton.BindCommand(viewModel.Confirm).AddTo(bindings);
            cancelButton.BindCommand(viewModel.Cancel).AddTo(bindings);
        }
    }
}
