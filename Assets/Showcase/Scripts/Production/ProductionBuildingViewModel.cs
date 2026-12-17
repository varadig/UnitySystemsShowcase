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

            Name = new Observable<string>(config.DisplayName);
            Tint = config.Tint;

            Badge = building.Stored
                .CombineWith(building.LevelIndex, (stored, _) => building.IsFull ? "FULL" : $"{stored}/{building.CurrentLevel.storageCapacity}")
                .AddTo(_disposables);

            IsFull = building.Stored
                .CombineWith(building.LevelIndex, (_, __) => building.IsFull)
                .AddTo(_disposables);

            LevelNumber = building.LevelIndex.Select(index => index + 1).AddTo(_disposables);

            Produced = building.Produced.Select(units => $"+{units} {config.ProductName}").AddTo(_disposables);
            Collected = building.Collected.Select(coins => $"+{coins:N0} c").AddTo(_disposables);
            Upgraded = building.Upgraded.Select(index => index + 1).AddTo(_disposables);

            var canCollect = building.Stored.Select(stored => stored > 0).AddTo(_disposables);
            var canUpgrade = building.Wallet.Coins
                .CombineWith(building.LevelIndex, (coins, _) => building.CanUpgrade(coins))
                .AddTo(_disposables);

            Collect = new Command(() => building.Collect(), canCollect);
            Upgrade = new Command(() => building.TryUpgrade(), canUpgrade);
        }

        public IReadOnlyObservable<string> Name { get; }
        public UnityEngine.Color Tint { get; }
        public IReadOnlyObservable<string> Title { get; }
        public IReadOnlyObservable<float> Progress { get; }
        public IReadOnlyObservable<string> Storage { get; }
        public IReadOnlyObservable<string> Rate { get; }
        public IReadOnlyObservable<string> UpgradeLabel { get; }
        public IReadOnlyObservable<string> Badge { get; }
        public IReadOnlyObservable<bool> IsFull { get; }
        public IReadOnlyObservable<int> LevelNumber { get; }
        public ISignal<string> Produced { get; }
        public ISignal<string> Collected { get; }
        public ISignal<int> Upgraded { get; }
        public Command Collect { get; }
        public Command Upgrade { get; }

        public void Dispose() => _disposables.Dispose();
    }
}
