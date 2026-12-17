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
    /// <item><see cref="ProductionBuildingViewModel"/>: Transient, each view gets (and disposes) its own.</item>
    /// </list>
    /// Wallet and the debug registry resolve from the root scope.
    /// </summary>
    public sealed class BuildingScopeInstaller : IInstaller
    {
        private readonly ProductionBuildingConfig _config;
        private readonly BuildingPanelView _panel;

        public BuildingScopeInstaller(ProductionBuildingConfig config, BuildingPanelView panel = null)
        {
            _config = config;
            _panel = panel;
        }

        public void Install(IContainerBuilder builder)
        {
            InstallServices(builder);
            builder.RegisterEntryPoint<ProductionTicker>();
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            builder.RegisterEntryPoint<BuildingCheats>();
#endif
            if (_panel != null)
                builder.RegisterComponent(_panel);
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
