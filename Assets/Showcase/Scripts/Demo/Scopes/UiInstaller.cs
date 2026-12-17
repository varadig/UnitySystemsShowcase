using Showcase.UI;
using VContainer;
using VContainer.Unity;

namespace Showcase.Demo
{
    /// <summary>
    /// UI registrations for the root scope. <see cref="IUiService"/> is a Singleton that outlives
    /// scenes, like its canvas (a prefab kept across loads); the catalog is a designer asset,
    /// registered as an instance. Views are created by the root container, so they can inject root services.
    /// </summary>
    public sealed class UiInstaller : IInstaller
    {
        private readonly UiCatalog _catalog;
        private readonly UiRoot _root;
        private readonly bool _instantiate;

        /// <param name="instantiate">True when <paramref name="root"/> is a prefab to instantiate and keep across scene loads.</param>
        public UiInstaller(UiCatalog catalog, UiRoot root, bool instantiate = false)
        {
            _catalog = catalog;
            _root = root;
            _instantiate = instantiate;
        }

        public void Install(IContainerBuilder builder)
        {
            builder.RegisterInstance(_catalog);
            if (_instantiate)
                builder.RegisterComponentInNewPrefab(_root, Lifetime.Singleton).DontDestroyOnLoad();
            else
                builder.RegisterComponent(_root);
            builder.Register<IUiViewFactory, ContainerUiViewFactory>(Lifetime.Singleton);
            builder.Register<IUiInput, LegacyUiInput>(Lifetime.Singleton);
            builder.Register<IUiService, UiService>(Lifetime.Singleton);
            builder.Register<UiGatedInput>(Lifetime.Singleton);
        }
    }
}
