using Showcase.Binding;
using Showcase.Binding.UGUI;
using UnityEngine;
using UnityEngine.UI;

namespace Showcase.Demo
{
    /// <summary>Floating status above a building: progress bar while producing, "!" bubble while full.</summary>
    public sealed class BuildingStatusView : BindableView<BuildingStatusViewModel>
    {
        [SerializeField] private GameObject progressBar;
        [SerializeField] private Image progressFill;
        [SerializeField] private GameObject fullBubble;

        protected override void OnBind(BuildingStatusViewModel viewModel, DisposeBag bindings)
        {
            progressFill.color = viewModel.Tint;
            progressFill.BindFill(viewModel.Progress).AddTo(bindings);

            var producing = viewModel.IsFull.Select(full => !full).AddTo(bindings);
            progressBar.BindActive(producing).AddTo(bindings);
            fullBubble.BindActive(viewModel.IsFull).AddTo(bindings);
        }
    }
}
