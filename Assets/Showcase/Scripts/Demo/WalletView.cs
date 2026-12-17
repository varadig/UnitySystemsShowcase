using Showcase.Binding;
using Showcase.Binding.UGUI;
using Showcase.Production;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace Showcase.Demo
{
    /// <summary>Binds straight to a model observable; no view-model is needed for a single label.</summary>
    public sealed class WalletView : BindableView<IReadOnlyObservable<int>>
    {
        [SerializeField] private Text coinsLabel;

        [Inject]
        public void Construct(Wallet wallet) => Bind(wallet.Coins);

        protected override void OnBind(IReadOnlyObservable<int> coins, DisposeBag bindings)
        {
            coinsLabel.BindText(coins, value => $"{value:N0} coins").AddTo(bindings);
        }
    }
}
