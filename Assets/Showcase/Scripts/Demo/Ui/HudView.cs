using Showcase.Binding;
using Showcase.Binding.UGUI;
using UnityEngine;
using UnityEngine.UI;

namespace Showcase.Demo
{
    /// <summary>Root screen. Building buttons are created from a template, one per view-model.</summary>
    public sealed class HudView : BindableView<HudViewModel>
    {
        [SerializeField] private Text coinsLabel;
        [SerializeField] private Button statisticsButton;
        [SerializeField] private BuildingHudButton buttonTemplate;
        [SerializeField] private RectTransform buttonContainer;

        protected override void OnBind(HudViewModel viewModel, DisposeBag bindings)
        {
            coinsLabel.BindText(viewModel.Coins).AddTo(bindings);
            statisticsButton.BindCommand(viewModel.Statistics).AddTo(bindings);

            foreach (var building in viewModel.Buildings)
            {
                var button = Instantiate(buttonTemplate, buttonContainer);
                button.gameObject.SetActive(true);
                button.Bind(building);
                bindings.Add(new Subscription(() => Destroy(button.gameObject)));
            }
        }
    }
}
