using System.Collections.Generic;
using Showcase.CameraControl;
using Showcase.Production;
using Showcase.UI;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace Showcase.Demo
{
    /// <summary>
    /// Scene start-up in one explicit order: board, camera, a child scope per building, then the HUD.
    /// A single entry point avoids relying on the dispatch order of several IStartables.
    /// </summary>
    public sealed class DemoSceneStartup : IStartable
    {
        // VContainer registers every LifetimeScope in its own container, so this is the scene scope.
        private readonly LifetimeScope _scope;
        private readonly IReadOnlyList<BuildingSlot> _buildings;
        private readonly IsometricBoard _board;
        private readonly PanZoomCamera _camera;
        private readonly CameraRigConfig _cameraConfig;
        private readonly UiGatedInput _input;
        private readonly UiService _ui;
        private readonly Wallet _wallet;
        private readonly ProductionStatistics _statistics;

        public DemoSceneStartup(LifetimeScope scope, IReadOnlyList<BuildingSlot> buildings, IsometricBoard board,
            PanZoomCamera camera, CameraRigConfig cameraConfig, UiGatedInput input, UiService ui, Wallet wallet,
            ProductionStatistics statistics)
        {
            _ui = ui;
            _wallet = wallet;
            _statistics = statistics;
            _scope = scope;
            _buildings = buildings;
            _board = board;
            _camera = camera;
            _cameraConfig = cameraConfig;
            _input = input;
        }

        public void Start()
        {
            _board.Build();
            _camera.Initialize(_cameraConfig, _input, _board.WorldBounds);

            var hudButtons = new List<BuildingButtonViewModel>();
            foreach (var slot in _buildings)
            {
                foreach (var error in slot.config.Validate())
                    Debug.LogError($"[{slot.config.name}] {error}", slot.config);

                var visual = BuildingVisualView.Create(_board, slot.tile, slot.config.DisplayName);
                var child = _scope.CreateChild(new BuildingScopeInstaller(slot.config, visual), $"{slot.config.DisplayName} Scope");
                _statistics.Track(child.Container.Resolve<ProductionBuilding>());
                hudButtons.Add(child.Container.Resolve<BuildingUiController>().CreateHudButton());
            }

            _ui.Screens.SetRoot(new HudViewModel(_wallet, hudButtons, OpenStatistics), owned: true);
        }

        private void OpenStatistics() =>
            _ui.Screens.Push(new StatisticsViewModel(_statistics, () => _ui.Screens.Pop()), owned: true);
    }
}
