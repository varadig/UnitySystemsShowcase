using Showcase.CameraControl;
using Showcase.UI;
using UnityEngine;
using VContainer;
using VContainer.Unity;
#if DEVELOPMENT_BUILD || UNITY_EDITOR
using Showcase.DebugTools;
#endif

namespace Showcase.Demo
{
    /// <summary>
    /// Root scope, instantiated once from a prefab referenced by VContainerSettings and kept
    /// across scene loads. Every scene scope gets it as its parent automatically.
    /// </summary>
    public sealed class ProjectLifetimeScope : LifetimeScope
    {
        [SerializeField] private CameraRigConfig cameraConfig;
        [SerializeField, Min(0)] private int startingCoins = 10;
        [SerializeField] private UiCatalog uiCatalog;
        [SerializeField] private UiRoot uiRootPrefab;

        protected override void Configure(IContainerBuilder builder)
        {
            new ProjectInstaller(cameraConfig, startingCoins).Install(builder);
            new UiInstaller(uiCatalog, uiRootPrefab, instantiate: true).Install(builder);

#if DEVELOPMENT_BUILD || UNITY_EDITOR
            builder.RegisterComponentOnNewGameObject<DebugMenu>(Lifetime.Singleton, nameof(DebugMenu)).DontDestroyOnLoad();
            builder.RegisterBuildCallback(resolver =>
                resolver.Resolve<DebugMenu>().Initialize(resolver.Resolve<DebugCommandRegistry>()));
#endif
        }
    }
}
