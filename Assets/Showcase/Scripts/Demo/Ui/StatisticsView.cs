using Showcase.Binding;
using Showcase.Binding.UGUI;
using UnityEngine;
using UnityEngine.UI;

namespace Showcase.Demo
{
    public sealed class StatisticsView : BindableView<StatisticsViewModel>
    {
        [SerializeField] private Text total;
        [SerializeField] private Text lineTemplate;
        [SerializeField] private RectTransform lineContainer;
        [SerializeField] private Button closeButton;

        protected override void OnBind(StatisticsViewModel viewModel, DisposeBag bindings)
        {
            total.BindText(viewModel.Total).AddTo(bindings);
            closeButton.BindCommand(viewModel.Close).AddTo(bindings);

            foreach (var line in viewModel.Lines)
            {
                var label = Instantiate(lineTemplate, lineContainer);
                label.gameObject.SetActive(true);
                label.BindText(line).AddTo(bindings);
                bindings.Add(new Subscription(() => Destroy(label.gameObject)));
            }
        }
    }
}
