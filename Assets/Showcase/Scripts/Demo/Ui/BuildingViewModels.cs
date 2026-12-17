using System;
using Showcase.Binding;
using Showcase.Production;
using Showcase.UI;
using UnityEngine;

namespace Showcase.Demo
{
    /// <summary>The building's detail overlay: production state plus UI actions (close, ask to upgrade).</summary>
    public sealed class BuildingPanelViewModel : IDisposable
    {
        private readonly ProductionBuildingViewModel _production;
        private readonly ProductionBuilding _building;
        private readonly IUiService _ui;

        public BuildingPanelViewModel(ProductionBuildingViewModel production, ProductionBuilding building, IUiService ui, Action close)
        {
            _production = production;
            _building = building;
            _ui = ui;
            Upgrade = new Command(RequestUpgrade, production.Upgrade.CanExecute);
            Close = new Command(close);
        }

        public IReadOnlyObservable<string> Title => _production.Title;
        public IReadOnlyObservable<string> Rate => _production.Rate;
        public IReadOnlyObservable<string> Storage => _production.Storage;
        public IReadOnlyObservable<float> Progress => _production.Progress;
        public IReadOnlyObservable<string> UpgradeLabel => _production.UpgradeLabel;
        public Command Collect => _production.Collect;
        public Command Upgrade { get; }
        public Command Close { get; }

        public void Dispose() => _production.Dispose();

        private void RequestUpgrade()
        {
            var message = $"Upgrade {_building.Config.DisplayName} to level {_building.LevelIndex.Value + 2}\nfor {_building.UpgradeCost:N0} coins?";
            OverlayHandle handle = null;
            var confirm = new UpgradeConfirmViewModel(
                message,
                () =>
                {
                    _production.Upgrade.TryExecute();
                    _ui.Overlays.PopToRoot();
                },
                () => handle.Close());

            handle = _ui.Overlays.Push(confirm, new OverlayOptions { modal = true, hideOtherUi = true, closeOnBackdropClick = true });
        }
    }

    public sealed class UpgradeConfirmViewModel
    {
        public UpgradeConfirmViewModel(string message, Action confirm, Action cancel)
        {
            Message = new Observable<string>(message);
            Confirm = new Command(confirm);
            Cancel = new Command(cancel);
        }

        public IReadOnlyObservable<string> Message { get; }
        public Command Confirm { get; }
        public Command Cancel { get; }
    }

    /// <summary>HUD shortcut for one building.</summary>
    public sealed class BuildingButtonViewModel : IDisposable
    {
        private readonly ProductionBuildingViewModel _production;

        public BuildingButtonViewModel(ProductionBuildingViewModel production, Action open)
        {
            _production = production;
            Open = new Command(open);
        }

        public IReadOnlyObservable<string> Name => _production.Name;
        public Color Tint => _production.Tint;
        public IReadOnlyObservable<string> Badge => _production.Badge;
        public IReadOnlyObservable<bool> IsFull => _production.IsFull;
        public Command Open { get; }

        public void Dispose() => _production.Dispose();
    }

    /// <summary>What floats above a building: the progress bar, or a "!" bubble while storage is full.</summary>
    public sealed class BuildingStatusViewModel : IDisposable
    {
        private readonly ProductionBuildingViewModel _production;

        public BuildingStatusViewModel(ProductionBuildingViewModel production) => _production = production;

        public Color Tint => _production.Tint;
        public IReadOnlyObservable<float> Progress => _production.Progress;
        public IReadOnlyObservable<bool> IsFull => _production.IsFull;

        public void Dispose() => _production.Dispose();
    }
}
