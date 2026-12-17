using Showcase.Binding;
using Showcase.Binding.UGUI;
using UnityEngine;
using UnityEngine.UI;

namespace Showcase.Demo
{
    /// <summary>HUD shortcut for one building: name and live storage badge; opens the building's panel.</summary>
    public sealed class BuildingHudButton : BindableView<BuildingButtonViewModel>
    {
        private static readonly Color BadgeNormal = new Color(0f, 0f, 0f, 0.45f);
        private static readonly Color BadgeFull = new Color(0.95f, 0.65f, 0.15f);

        [SerializeField] private Button button;
        [SerializeField] private Image accent;
        [SerializeField] private Text nameLabel;
        [SerializeField] private Text badgeLabel;
        [SerializeField] private Image badgeBackground;

        protected override void OnBind(BuildingButtonViewModel viewModel, DisposeBag bindings)
        {
            accent.color = viewModel.Tint;
            nameLabel.BindText(viewModel.Name).AddTo(bindings);
            badgeLabel.BindText(viewModel.Badge).AddTo(bindings);

            var badgeColor = viewModel.IsFull.Select(full => full ? BadgeFull : BadgeNormal).AddTo(bindings);
            badgeBackground.BindColor(badgeColor).AddTo(bindings);

            button.BindCommand(viewModel.Open).AddTo(bindings);
        }
    }
}
