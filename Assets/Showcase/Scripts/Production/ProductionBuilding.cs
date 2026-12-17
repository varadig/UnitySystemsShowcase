using System;
using Showcase.Binding;

namespace Showcase.Production
{
    /// <summary>
    /// Runtime state of one production building. Pure C# driven by <see cref="Tick"/>, so it can
    /// run from a MonoBehaviour, a server simulation or a unit test with a fake clock.
    /// </summary>
    public sealed class ProductionBuilding
    {
        private readonly ProductionBuildingConfig _config;
        private readonly Wallet _wallet;
        private readonly Observable<int> _levelIndex = new Observable<int>(0);
        private readonly Observable<int> _stored = new Observable<int>(0);
        private readonly Observable<float> _progress = new Observable<float>(0f);
        private readonly Signal<int> _produced = new Signal<int>();
        private readonly Signal<int> _collected = new Signal<int>();
        private readonly Signal<int> _upgraded = new Signal<int>();
        private float _elapsed;

        public ProductionBuilding(ProductionBuildingConfig config, Wallet wallet)
        {
            _config = config ? config : throw new ArgumentNullException(nameof(config));
            _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            if (config.LevelCount == 0)
                throw new ArgumentException($"{config.name} has no levels.", nameof(config));
        }

        public ProductionBuildingConfig Config => _config;
        public Wallet Wallet => _wallet;

        /// <summary>Zero-based index into <see cref="ProductionBuildingConfig.Levels"/>.</summary>
        public IReadOnlyObservable<int> LevelIndex => _levelIndex;
        public IReadOnlyObservable<int> Stored => _stored;

        /// <summary>Normalized progress of the current cycle; stays at 0 while storage is full.</summary>
        public IReadOnlyObservable<float> Progress => _progress;

        /// <summary>Units added by a completed batch (or several, after a long tick).</summary>
        public ISignal<int> Produced => _produced;

        /// <summary>Coins earned by a collect.</summary>
        public ISignal<int> Collected => _collected;

        /// <summary>New zero-based level index after an upgrade.</summary>
        public ISignal<int> Upgraded => _upgraded;

        public ProductionLevel CurrentLevel => _config.Levels[_levelIndex.Value];
        public bool IsMaxLevel => _levelIndex.Value >= _config.LevelCount - 1;
        public bool IsFull => _stored.Value >= CurrentLevel.storageCapacity;

        public void Tick(float deltaTime)
        {
            if (deltaTime <= 0f)
                return;

            if (IsFull)
            {
                _elapsed = 0f;
                _progress.Value = 0f;
                return;
            }

            var level = CurrentLevel;
            var storedBefore = _stored.Value;
            _elapsed += deltaTime;

            // Loop so a long frame (or a cheat) can complete several cycles at once.
            while (_elapsed >= level.cycleSeconds && !IsFull)
            {
                _elapsed -= level.cycleSeconds;
                _stored.Value = Math.Min(_stored.Value + level.outputPerCycle, level.storageCapacity);
            }

            if (IsFull)
                _elapsed = 0f;

            _progress.Value = _elapsed / level.cycleSeconds;

            if (_stored.Value > storedBefore)
                _produced.Fire(_stored.Value - storedBefore);
        }

        /// <summary>Finishes the running cycle immediately. Used by the debug menu.</summary>
        public void CompleteCurrentCycle() => Tick(CurrentLevel.cycleSeconds - _elapsed);

        /// <returns>Coins earned.</returns>
        public int Collect()
        {
            var units = _stored.Value;
            if (units == 0)
                return 0;

            var coins = units * _config.CoinsPerUnit;
            _stored.Value = 0;
            _wallet.Add(coins);
            _collected.Fire(coins);
            return coins;
        }

        public int UpgradeCost => IsMaxLevel ? 0 : CurrentLevel.upgradeCost;

        public bool CanUpgrade(int coins) => !IsMaxLevel && coins >= UpgradeCost;

        public bool TryUpgrade()
        {
            if (IsMaxLevel || !_wallet.TrySpend(UpgradeCost))
                return false;

            _levelIndex.Value++;
            _progress.Value = _elapsed / CurrentLevel.cycleSeconds;
            _upgraded.Fire(_levelIndex.Value);
            return true;
        }
    }
}
