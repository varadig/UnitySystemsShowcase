using Showcase.Binding;
using Showcase.Binding.UGUI;
using Showcase.Production;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace Showcase.Demo
{
    /// <summary>
    /// Pure view: wires serialized widgets to view-model properties. No game logic, no string
    /// formatting, no Update loop; everything is pushed through bindings. The view-model is
    /// Transient, so this view owns it and disposes it on destroy. Shown as a popup so the board
    /// stays visible.
    /// </summary>
    public sealed class BuildingPanelView : BindableView<ProductionBuildingViewModel>, IPopup
    {
        [SerializeField] private Text title;
        [SerializeField] private Text rate;
        [SerializeField] private Text storage;
        [SerializeField] private Image progressFill;
        [SerializeField] private Button collectButton;
        [SerializeField] private Button upgradeButton;
        [SerializeField] private Text upgradeLabel;
        [SerializeField] private Button closeButton;

        private ProductionBuildingViewModel _ownedViewModel;
        private UiPopups _popups;

        [Inject]
        public void Construct(ProductionBuildingViewModel viewModel, UiPopups popups)
        {
            _popups = popups;
            _ownedViewModel?.Dispose();
            _ownedViewModel = viewModel;
            Bind(viewModel);
        }

        protected override void OnBind(ProductionBuildingViewModel viewModel, DisposeBag bindings)
        {
            title.BindText(viewModel.Title).AddTo(bindings);
            rate.BindText(viewModel.Rate).AddTo(bindings);
            storage.BindText(viewModel.Storage).AddTo(bindings);
            progressFill.BindFill(viewModel.Progress).AddTo(bindings);
            upgradeLabel.BindText(viewModel.UpgradeLabel).AddTo(bindings);
            collectButton.BindCommand(viewModel.Collect).AddTo(bindings);
            upgradeButton.BindCommand(viewModel.Upgrade).AddTo(bindings);
            closeButton.BindCommand(new Command(_popups.Close)).AddTo(bindings);
        }

        public void Show() => gameObject.SetActive(true);

        public void Hide() => gameObject.SetActive(false);

        protected override void OnDestroy()
        {
            base.OnDestroy();
            _ownedViewModel?.Dispose();
            _ownedViewModel = null;
        }
    }
}
