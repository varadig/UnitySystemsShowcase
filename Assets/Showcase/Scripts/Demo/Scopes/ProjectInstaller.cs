using Showcase.CameraControl;
using Showcase.DebugTools;
using Showcase.Production;
using Showcase.UI;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace Showcase.Demo
{
    /// <summary>
    /// Every project-wide service, registered in one place. They live in the root scope, which sits
    /// on a prefab kept across scene loads, so any scene or subsystem can inject them. Each is a
    /// Singleton because it must outlive scenes: the player's coins, the input backend, the UI
    /// service with its canvas, global configs and the debug command registry.
    /// Kept separate from <see cref="ProjectLifetimeScope"/> so tests can install it into a plain container.
    /// </summary>
    public sealed class ProjectInstaller : IInstaller
    {
        private readonly CameraRigConfig _cameraConfig;
        private readonly int _startingCoins;
        private readonly UiCatalog _uiCatalog;
        private readonly UiRoot _uiRoot;

        public ProjectInstaller(CameraRigConfig cameraConfig, int startingCoins, UiCatalog uiCatalog = null, UiRoot uiRoot = null)
        {
            _cameraConfig = cameraConfig;
            _startingCoins = startingCoins;
            _uiCatalog = uiCatalog;
            _uiRoot = uiRoot;
        }

        public void Install(IContainerBuilder builder)
        {
            InstallServices(builder);
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            builder.RegisterEntryPoint<GlobalCheats>();
            builder.RegisterComponentOnNewGameObject<DebugMenu>(Lifetime.Singleton, nameof(DebugMenu)).DontDestroyOnLoad();
            builder.RegisterBuildCallback(resolver =>
                resolver.Resolve<DebugMenu>().Initialize(resolver.Resolve<DebugCommandRegistry>()));
#endif
        }

        /// <summary>Services only, without entry points, so tests can build a container outside the player loop.</summary>
        public void InstallServices(IContainerBuilder builder)
        {
            if (_cameraConfig != null)
                builder.RegisterInstance(_cameraConfig);

            builder.Register<Wallet>(Lifetime.Singleton).WithParameter(_startingCoins);
            builder.Register<IPointerInput, LegacyPointerInput>(Lifetime.Singleton);
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            builder.Register<DebugCommandRegistry>(Lifetime.Singleton);
#endif
            if (_uiCatalog != null && _uiRoot != null)
                InstallUi(builder);
        }

        // The canvas is a child of the root scope prefab, so it survives scene loads with it.
        // Views are created by the root container: they can inject root services only.
        private void InstallUi(IContainerBuilder builder)
        {
            builder.RegisterInstance(_uiCatalog);
            builder.RegisterComponent(_uiRoot);
            builder.Register<IUiViewFactory, ContainerUiViewFactory>(Lifetime.Singleton);
            builder.Register<IUiInput, LegacyUiInput>(Lifetime.Singleton);
            builder.Register<IUiService, UiService>(Lifetime.Singleton);
            builder.Register<UiGatedInput>(Lifetime.Singleton);
        }
    }
}
