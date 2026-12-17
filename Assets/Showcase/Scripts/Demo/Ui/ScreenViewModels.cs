using System;
using System.Collections.Generic;
using System.Linq;
using Showcase.Binding;
using Showcase.Production;

namespace Showcase.Demo
{
    /// <summary>Root screen: coins, one button per building and a way to the statistics screen.</summary>
    public sealed class HudViewModel : IDisposable
    {
        private readonly DerivedObservable<string> _coins;

        public HudViewModel(Wallet wallet, IReadOnlyList<BuildingButtonViewModel> buildings, Action openStatistics)
        {
            _coins = wallet.Coins.Select(value => $"{value:N0} coins");
            Buildings = buildings;
            Statistics = new Command(openStatistics);
        }

        public IReadOnlyObservable<string> Coins => _coins;
        public IReadOnlyList<BuildingButtonViewModel> Buildings { get; }
        public Command Statistics { get; }

        public void Dispose()
        {
            _coins.Dispose();
            foreach (var building in Buildings)
                building.Dispose();
        }
    }

    public sealed class StatisticsViewModel : IDisposable
    {
        private readonly DisposeBag _disposables = new DisposeBag();

        public StatisticsViewModel(ProductionStatistics statistics, Action close)
        {
            Total = statistics.TotalEarned.Select(coins => $"Total earned: {coins:N0} coins").AddTo(_disposables);
            Lines = statistics.Rows
                .Select(row => (IReadOnlyObservable<string>)row.Produced
                    .CombineWith(row.Earned, (produced, earned) => $"{row.Name}: {produced} {row.ProductName} produced, {earned:N0} c earned")
                    .AddTo(_disposables))
                .ToList();
            Close = new Command(close);
        }

        public IReadOnlyObservable<string> Total { get; }
        public IReadOnlyList<IReadOnlyObservable<string>> Lines { get; }
        public Command Close { get; }

        public void Dispose() => _disposables.Dispose();
    }
}
