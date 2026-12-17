using Showcase.Binding;
using Showcase.Binding.UGUI;
using Showcase.Production;
using UnityEngine;
using UnityEngine.UI;

namespace Showcase.Demo
{
    /// <summary>
    /// Pure view: wires serialized widgets to view-model properties. No game logic, no string
    /// formatting, no Update loop; everything is pushed through bindings.
    /// </summary>
    public sealed class BuildingPanelView : BindableView<ProductionBuildingViewModel>
    {
        [SerializeField] private Text title;
        [SerializeField] private Text rate;
        [SerializeField] private Text storage;
        [SerializeField] private Image progressFill;
        [SerializeField] private Button collectButton;
        [SerializeField] private Button upgradeButton;
        [SerializeField] private Text upgradeLabel;

        protected override void OnBind(ProductionBuildingViewModel viewModel, DisposeBag bindings)
        {
            title.BindText(viewModel.Title).AddTo(bindings);
            rate.BindText(viewModel.Rate).AddTo(bindings);
            storage.BindText(viewModel.Storage).AddTo(bindings);
            progressFill.BindFill(viewModel.Progress).AddTo(bindings);
            upgradeLabel.BindText(viewModel.UpgradeLabel).AddTo(bindings);
            collectButton.BindCommand(viewModel.Collect).AddTo(bindings);
            upgradeButton.BindCommand(viewModel.Upgrade).AddTo(bindings);
        }
    }
}
