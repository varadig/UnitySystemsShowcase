using Showcase.CameraControl;
using Showcase.UI;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace Showcase.Demo
{
    /// <summary>
    /// Root scope, instantiated once from a prefab referenced by VContainerSettings and kept
    /// across scene loads. Every scene scope gets it as its parent automatically. The prefab
    /// carries what the services need (configs, the UI canvas); the registrations are in <see cref="ProjectInstaller"/>.
    /// </summary>
    public sealed class ProjectLifetimeScope : LifetimeScope
    {
        [SerializeField] private CameraRigConfig cameraConfig;
        [SerializeField, Min(0)] private int startingCoins = 10;
        [SerializeField] private UiCatalog uiCatalog;
        [SerializeField] private UiRoot uiRoot;

        protected override void Configure(IContainerBuilder builder) =>
            new ProjectInstaller(cameraConfig, startingCoins, uiCatalog, uiRoot).Install(builder);
    }
}
