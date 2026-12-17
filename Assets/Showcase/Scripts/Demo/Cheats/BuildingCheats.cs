#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System;
using Showcase.Binding;
using Showcase.DebugTools;
using Showcase.Production;
using VContainer.Unity;

namespace Showcase.Demo
{
    /// <summary>
    /// Per-building cheats. Registered explicitly because the command paths depend on the
    /// building's name; the commands disappear when the building's scope is disposed.
    /// </summary>
    public sealed class BuildingCheats : IStartable, IDisposable
    {
        private readonly DebugCommandRegistry _registry;
        private readonly ProductionBuilding _building;
        private readonly DisposeBag _registrations = new DisposeBag();

        public BuildingCheats(DebugCommandRegistry registry, ProductionBuilding building)
        {
            _registry = registry;
            _building = building;
        }

        public void Start()
        {
            var prefix = _building.Config.DisplayName;
            _registrations.Add(_registry.Register($"{prefix}/Finish current cycle", _building.CompleteCurrentCycle));
            _registrations.Add(_registry.Register($"{prefix}/Fill storage", FillStorage));
            _registrations.Add(_registry.Register($"{prefix}/Upgrade for free", FreeUpgrade));
        }

        public void Dispose() => _registrations.Dispose();

        private void FillStorage()
        {
            while (!_building.IsFull)
                _building.CompleteCurrentCycle();
        }

        private void FreeUpgrade()
        {
            _building.Wallet.Add(_building.UpgradeCost);
            _building.TryUpgrade();
        }
    }
}
#endif
