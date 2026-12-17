using Showcase.Binding;
using Showcase.Binding.UGUI;
using UnityEngine;
using UnityEngine.UI;

namespace Showcase.Demo
{
    /// <summary>Shows that a view can bind straight to a model observable when no view-model is needed.</summary>
    public sealed class WalletView : BindableView<IReadOnlyObservable<int>>
    {
        [SerializeField] private Text coinsLabel;

        protected override void OnBind(IReadOnlyObservable<int> coins, DisposeBag bindings)
        {
            coinsLabel.BindText(coins, value => $"{value:N0} coins").AddTo(bindings);
        }
    }
}
