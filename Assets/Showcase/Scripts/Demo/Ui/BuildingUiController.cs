using Showcase.Production;
using Showcase.UI;
using VContainer;

namespace Showcase.Demo
{
    /// <summary>
    /// Opens one building's UI: the detail overlay and the view-models for its HUD button and
    /// floating status. Scoped to the building, so it resolves a fresh Transient view-model per view.
    /// </summary>
    public sealed class BuildingUiController
    {
        private readonly ProductionBuilding _building;
        private readonly IObjectResolver _resolver;
        private readonly IUiService _ui;
        private OverlayHandle _panel;

        public BuildingUiController(ProductionBuilding building, IObjectResolver resolver, IUiService ui)
        {
            _building = building;
            _resolver = resolver;
            _ui = ui;
        }

        public void TogglePanel()
        {
            if (_panel != null && !_panel.IsClosed)
            {
                _panel.Close();
                return;
            }

            // A press outside the panel already closed it; the tap that follows must not reopen it.
            if (_panel != null && _ui.ClosedByCurrentPress == _panel)
                return;

            // One building panel at a time, even when opened without a pointer press (cheats, tests).
            _ui.Overlays.PopToRoot();

            var viewModel = new BuildingPanelViewModel(_resolver.Resolve<ProductionBuildingViewModel>(), _building, _ui, () => _panel?.Close());
            _panel = _ui.Overlays.Push(viewModel, new OverlayOptions { closeOnOutsideClick = true }, owned: true);
        }

        public BuildingButtonViewModel CreateHudButton() => new BuildingButtonViewModel(_resolver.Resolve<ProductionBuildingViewModel>(), TogglePanel);

        public BuildingStatusViewModel CreateStatus() => new BuildingStatusViewModel(_resolver.Resolve<ProductionBuildingViewModel>());
    }
}
