using System;
using System.Linq;
using Showcase.Production;
using Showcase.UI;
using VContainer.Unity;

namespace Showcase.Demo
{
    /// <summary>
    /// Opens the HUD as the root screen through the injected <see cref="IUiService"/>. Every
    /// feature shows its UI like this: an entry point that receives the service. The UI service
    /// outlives the scene, so the screens are removed again when the scene scope is disposed.
    /// Registered after <see cref="DemoSceneStartup"/>, which creates the buildings it lists
    /// (VContainer starts entry points in registration order).
    /// </summary>
    public sealed class HudPresenter : IStartable, IDisposable
    {
        private readonly IUiService _ui;
        private readonly Wallet _wallet;
        private readonly BuildingDirectory _buildings;
        private readonly ProductionStatistics _statistics;

        public HudPresenter(IUiService ui, Wallet wallet, BuildingDirectory buildings, ProductionStatistics statistics)
        {
            _ui = ui;
            _wallet = wallet;
            _buildings = buildings;
            _statistics = statistics;
        }

        public void Start()
        {
            var buttons = _buildings.Entries.Select(entry => entry.CreateHudButton()).ToList();
            _ui.Screens.SetRoot(new HudViewModel(_wallet, buttons, OpenStatistics), owned: true);
        }

        public void Dispose()
        {
            _ui.Overlays.PopToRoot();
            _ui.Screens.Reset();
        }

        private void OpenStatistics() =>
            _ui.Screens.Push(new StatisticsViewModel(_statistics, () => _ui.Screens.Pop()), owned: true);
    }
}
