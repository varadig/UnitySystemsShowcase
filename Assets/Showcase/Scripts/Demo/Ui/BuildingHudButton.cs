using Showcase.Binding;
using Showcase.Binding.UGUI;
using Showcase.Production;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace Showcase.Demo
{
    /// <summary>HUD shortcut for one building: name, live storage badge, opens the building's panel.</summary>
    public sealed class BuildingHudButton : BindableView<ProductionBuildingViewModel>
    {
        private static readonly Color BadgeNormal = new Color(0f, 0f, 0f, 0.45f);
        private static readonly Color BadgeFull = new Color(0.95f, 0.65f, 0.15f);

        [SerializeField] private Button button;
        [SerializeField] private Image accent;
        [SerializeField] private Text nameLabel;
        [SerializeField] private Text badgeLabel;
        [SerializeField] private Image badgeBackground;

        private ProductionBuildingViewModel _ownedViewModel;
        private IPopup _panel;
        private UiPopups _popups;

        [Inject]
        public void Construct(ProductionBuildingViewModel viewModel, BuildingPanelView panel, UiPopups popups)
        {
            _panel = panel;
            _popups = popups;
            _ownedViewModel?.Dispose();
            _ownedViewModel = viewModel;
            Bind(viewModel);
        }

        protected override void OnBind(ProductionBuildingViewModel viewModel, DisposeBag bindings)
        {
            accent.color = viewModel.Tint;
            nameLabel.BindText(viewModel.Name).AddTo(bindings);
            badgeLabel.BindText(viewModel.Badge).AddTo(bindings);

            var badgeColor = viewModel.IsFull.Select(full => full ? BadgeFull : BadgeNormal).AddTo(bindings);
            badgeBackground.BindColor(badgeColor).AddTo(bindings);

            button.BindCommand(new Command(() => _popups.Toggle(_panel))).AddTo(bindings);
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            _ownedViewModel?.Dispose();
        }
    }
}
