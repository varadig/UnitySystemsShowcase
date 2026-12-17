using NUnit.Framework;
using Showcase.Demo;
using Showcase.Production;
using UnityEngine;
using VContainer;

namespace Showcase.Tests
{
    /// <summary>
    /// Verifies the installers' lifetime choices with a plain VContainer container, no scene needed:
    /// project services are shared, building state is per scope, view-models are per view.
    /// </summary>
    public class CompositionTests
    {
        private ProductionBuildingConfig _bakery;
        private ProductionBuildingConfig _mill;
        private IObjectResolver _root;

        [SetUp]
        public void SetUp()
        {
            _bakery = ProductionBuildingConfig.CreateRuntime("Bakery", 2, new ProductionLevel(1f, 1, 5, 0));
            _mill = ProductionBuildingConfig.CreateRuntime("Mill", 5, new ProductionLevel(2f, 1, 5, 0));

            var builder = new ContainerBuilder();
            new ProjectInstaller(cameraConfig: null, startingCoins: 42).InstallServices(builder);
            _root = builder.Build();
        }

        [TearDown]
        public void TearDown()
        {
            _root.Dispose();
            Object.DestroyImmediate(_bakery);
            Object.DestroyImmediate(_mill);
        }

        [Test]
        public void Wallet_IsSingletonWithConfiguredStartingCoins()
        {
            Assert.That(_root.Resolve<Wallet>(), Is.SameAs(_root.Resolve<Wallet>()));
            Assert.That(_root.Resolve<Wallet>().Coins.Value, Is.EqualTo(42));
        }

        [Test]
        public void EachBuildingScope_HasItsOwnBuilding_ButSharesTheWallet()
        {
            using var bakeryScope = _root.CreateScope(new BuildingScopeInstaller(_bakery).InstallServices);
            using var millScope = _root.CreateScope(new BuildingScopeInstaller(_mill).InstallServices);

            var bakery = bakeryScope.Resolve<ProductionBuilding>();
            var mill = millScope.Resolve<ProductionBuilding>();

            Assert.That(bakery, Is.SameAs(bakeryScope.Resolve<ProductionBuilding>()), "Scoped within one building");
            Assert.That(bakery, Is.Not.SameAs(mill));
            Assert.That(bakery.Config, Is.SameAs(_bakery));
            Assert.That(mill.Config, Is.SameAs(_mill));
            Assert.That(bakery.Wallet, Is.SameAs(mill.Wallet));
        }

        [Test]
        public void ViewModel_IsTransient_ButWrapsTheScopedBuilding()
        {
            using var scope = _root.CreateScope(new BuildingScopeInstaller(_bakery).InstallServices);

            using var first = scope.Resolve<ProductionBuildingViewModel>();
            using var second = scope.Resolve<ProductionBuildingViewModel>();
            Assert.That(first, Is.Not.SameAs(second));

            scope.Resolve<ProductionBuilding>().Tick(1f);
            Assert.That(first.Storage.Value, Is.EqualTo("Bread: 1 / 5"));
            Assert.That(second.Storage.Value, Is.EqualTo("Bread: 1 / 5"));
        }
    }
}
