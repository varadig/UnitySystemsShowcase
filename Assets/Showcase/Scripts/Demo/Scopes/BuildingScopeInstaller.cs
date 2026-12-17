using Showcase.Production;
using VContainer;
using VContainer.Unity;

namespace Showcase.Demo
{
    /// <summary>
    /// Registrations for one building's child scope. Lifetimes are deliberate:
    /// <list type="bullet">
    /// <item>Config: instance, so each scope sees its own asset.</item>
    /// <item><see cref="ProductionBuilding"/>: Scoped, one per building, shared by its ticker, cheats and view-model.</item>
    /// <item><see cref="ProductionBuildingViewModel"/>: Transient, one per view (panel, HUD button, floating status, board visual); whoever shows the view owns and disposes it.</item>
    /// <item><see cref="BuildingUiController"/>: Scoped, opens this building's panel and creates its view-models.</item>
    /// </list>
    /// Wallet and the debug registry resolve from the root scope.
    /// </summary>
    public sealed class BuildingScopeInstaller : IInstaller
    {
        private readonly ProductionBuildingConfig _config;
        private readonly BuildingVisualView _visual;

        public BuildingScopeInstaller(ProductionBuildingConfig config, BuildingVisualView visual = null)
        {
            _config = config;
            _visual = visual;
        }

        public void Install(IContainerBuilder builder)
        {
            InstallServices(builder);
            builder.RegisterEntryPoint<ProductionTicker>();
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            builder.RegisterEntryPoint<BuildingCheats>();
#endif
            builder.Register<BuildingUiController>(Lifetime.Scoped);
            if (_visual != null)
                builder.RegisterComponent(_visual);
        }

        /// <summary>Model and view-model only, without entry points or scene components.</summary>
        public void InstallServices(IContainerBuilder builder)
        {
            builder.RegisterInstance(_config);
            builder.Register<ProductionBuilding>(Lifetime.Scoped);
            builder.Register<ProductionBuildingViewModel>(Lifetime.Transient);
        }
    }
}
