using System;
using System.Collections.Generic;
using Showcase.Binding;
using Showcase.Production;

namespace Showcase.Demo
{
    /// <summary>Running totals of what the buildings produced and earned, for the statistics screen.</summary>
    public sealed class ProductionStatistics
    {
        public sealed class Row
        {
            private readonly Observable<int> _produced = new Observable<int>(0);
            private readonly Observable<int> _earned = new Observable<int>(0);

            public Row(string name, string productName)
            {
                Name = name;
                ProductName = productName;
            }

            public string Name { get; }
            public string ProductName { get; }
            public IReadOnlyObservable<int> Produced => _produced;
            public IReadOnlyObservable<int> Earned => _earned;

            internal void AddProduced(int units) => _produced.Value += units;
            internal void AddEarned(int coins) => _earned.Value += coins;
        }

        private readonly List<Row> _rows = new List<Row>();
        private readonly Observable<int> _totalEarned = new Observable<int>(0);

        public IReadOnlyList<Row> Rows => _rows;
        public IReadOnlyObservable<int> TotalEarned => _totalEarned;

        /// <returns>Dispose to stop counting.</returns>
        public IDisposable Track(ProductionBuilding building)
        {
            var row = new Row(building.Config.DisplayName, building.Config.ProductName);
            _rows.Add(row);

            var subscriptions = new DisposeBag();
            building.Produced.Subscribe(row.AddProduced).AddTo(subscriptions);
            building.Collected.Subscribe(coins =>
            {
                row.AddEarned(coins);
                _totalEarned.Value += coins;
            }).AddTo(subscriptions);
            return subscriptions;
        }
    }
}
