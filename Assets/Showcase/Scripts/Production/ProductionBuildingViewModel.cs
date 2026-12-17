using System;
using Showcase.Binding;

namespace Showcase.Production
{
    /// <summary>
    /// Presentation state for a production building panel. Exposes only display-ready values
    /// and commands, so the view contains no formatting or game rules.
    /// </summary>
    public sealed class ProductionBuildingViewModel : IDisposable
    {
        private readonly DisposeBag _disposables = new DisposeBag();

        public ProductionBuildingViewModel(ProductionBuilding building)
        {
            if (building == null)
                throw new ArgumentNullException(nameof(building));

            var config = building.Config;

            Title = building.LevelIndex
                .Select(index => $"{config.DisplayName}  ·  Lv {index + 1}/{config.LevelCount}")
                .AddTo(_disposables);

            Progress = building.Progress;

            Storage = building.Stored
                .CombineWith(building.LevelIndex, (stored, _) => $"{config.ProductName}: {stored} / {building.CurrentLevel.storageCapacity}")
                .AddTo(_disposables);

            Rate = building.LevelIndex
                .Select(_ => $"{building.CurrentLevel.UnitsPerMinute:0.#} {config.ProductName}/min")
                .AddTo(_disposables);

            UpgradeLabel = building.LevelIndex
                .Select(_ => building.IsMaxLevel ? "Max level" : $"Upgrade ({building.UpgradeCost:N0} c)")
                .AddTo(_disposables);

            var canCollect = building.Stored.Select(stored => stored > 0).AddTo(_disposables);
            var canUpgrade = building.Wallet.Coins
                .CombineWith(building.LevelIndex, (coins, _) => building.CanUpgrade(coins))
                .AddTo(_disposables);

            Collect = new Command(() => building.Collect(), canCollect);
            Upgrade = new Command(() => building.TryUpgrade(), canUpgrade);
        }

        public IReadOnlyObservable<string> Title { get; }
        public IReadOnlyObservable<float> Progress { get; }
        public IReadOnlyObservable<string> Storage { get; }
        public IReadOnlyObservable<string> Rate { get; }
        public IReadOnlyObservable<string> UpgradeLabel { get; }
        public Command Collect { get; }
        public Command Upgrade { get; }

        public void Dispose() => _disposables.Dispose();
    }
}
