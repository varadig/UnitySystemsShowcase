using Showcase.UI;
using VContainer;
using VContainer.Unity;

namespace Showcase.Demo
{
    /// <summary>
    /// UI registrations for the scene scope. <see cref="UiService"/> is a scene Singleton because
    /// its layers live in the scene; the catalog is a designer asset, registered as an instance.
    /// </summary>
    public sealed class UiInstaller : IInstaller
    {
        private readonly UiCatalog _catalog;
        private readonly UiRoot _root;

        public UiInstaller(UiCatalog catalog, UiRoot root)
        {
            _catalog = catalog;
            _root = root;
        }

        public void Install(IContainerBuilder builder)
        {
            builder.RegisterInstance(_catalog);
            builder.RegisterComponent(_root);
            builder.Register<IUiViewFactory, ContainerUiViewFactory>(Lifetime.Singleton);
            builder.Register<IUiInput, LegacyUiInput>(Lifetime.Singleton);
            builder.Register<UiService>(Lifetime.Singleton);
            builder.Register<UiGatedInput>(Lifetime.Singleton);
            builder.Register<ProductionStatistics>(Lifetime.Singleton);
        }
    }
}
