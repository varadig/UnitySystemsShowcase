using NUnit.Framework;
using Showcase.Demo;
using Showcase.Production;
using Showcase.UI;
using UnityEngine;
using VContainer;

namespace Showcase.Tests
{
    public class DemoUiTests
    {
        private ProductionBuildingConfig _config;

        [SetUp]
        public void SetUp() => _config = ProductionBuildingConfig.CreateRuntime("Bakery", 2, new ProductionLevel(1f, 1, 5, 0));

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        private sealed class FakeEntry : BuildingDirectory.IEntry
        {
            private readonly Rect _area;
            public int Taps;
            public FakeEntry(Rect area) => _area = area;
            public bool Contains(Vector2 worldPoint) => _area.Contains(worldPoint);
            public void Tap() => Taps++;
            public BuildingButtonViewModel CreateHudButton() => null;
        }

        [Test]
        public void BuildingDirectory_HitTestsAndForgetsRemovedEntries()
        {
            var directory = new BuildingDirectory();
            var entry = new FakeEntry(new Rect(0f, 0f, 1f, 1f));
            var handle = directory.Add(entry);

            Assert.That(directory.HitTest(new Vector2(0.5f, 0.5f)), Is.SameAs(entry));
            Assert.That(directory.HitTest(new Vector2(5f, 5f)), Is.Null);

            handle.Dispose();
            Assert.That(directory.HitTest(new Vector2(0.5f, 0.5f)), Is.Null);
        }

        [Test]
        public void ProductionStatistics_CountsProducedUnitsAndCollectedCoinsPerBuilding()
        {
            var statistics = new ProductionStatistics();
            var building = new ProductionBuilding(_config, new Wallet());
            using (statistics.Track(building))
            {
                building.Tick(3f);
                building.Collect();
                building.Tick(1f);
            }
            building.Tick(1f);

            var row = statistics.Rows[0];
            Assert.That(row.Name, Is.EqualTo("Bakery"));
            Assert.That(row.Produced.Value, Is.EqualTo(4), "the tick after Dispose is not counted");
            Assert.That(row.Earned.Value, Is.EqualTo(6));
            Assert.That(statistics.TotalEarned.Value, Is.EqualTo(6));
        }

        [Test]
        public void UiInstaller_RegistersTheInterfaceAsSingletonAndTheCatalogAsInstance()
        {
            var rootObject = new GameObject("UiRoot", typeof(Canvas), typeof(UiRoot));
            var catalog = UiCatalog.CreateRuntime();
            var builder = new ContainerBuilder();
            new ProjectInstaller(cameraConfig: null, startingCoins: 0).InstallServices(builder);
            new UiInstaller(catalog, rootObject.GetComponent<UiRoot>()).Install(builder);

            using var container = builder.Build();
            try
            {
                var service = container.Resolve<IUiService>();
                Assert.That(service, Is.SameAs(container.Resolve<IUiService>()));
                Assert.That(container.Resolve<UiCatalog>(), Is.SameAs(catalog));
                Assert.That(container.Resolve<UiGatedInput>(), Is.Not.Null);
                Assert.That(service.BlocksWorldInput, Is.False);
            }
            finally
            {
                container.Dispose();
                Object.DestroyImmediate(rootObject);
                Object.DestroyImmediate(catalog);
            }
        }
    }
}
