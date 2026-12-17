using Showcase.CameraControl;
using Showcase.DebugTools;
using Showcase.Production;
using VContainer;
using VContainer.Unity;

namespace Showcase.Demo
{
    /// <summary>
    /// Project-wide services. Everything here is a Singleton because it must outlive scene loads:
    /// the player's coins, the input backend, global configs and the debug command registry.
    /// Kept separate from <see cref="ProjectLifetimeScope"/> so tests can install it into a plain container.
    /// </summary>
    public sealed class ProjectInstaller : IInstaller
    {
        private readonly CameraRigConfig _cameraConfig;
        private readonly int _startingCoins;

        public ProjectInstaller(CameraRigConfig cameraConfig, int startingCoins)
        {
            _cameraConfig = cameraConfig;
            _startingCoins = startingCoins;
        }

        public void Install(IContainerBuilder builder)
        {
            InstallServices(builder);
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            builder.RegisterEntryPoint<GlobalCheats>();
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
        }
    }
}
