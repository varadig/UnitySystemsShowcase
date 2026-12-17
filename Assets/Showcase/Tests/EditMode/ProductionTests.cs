using System.Linq;
using NUnit.Framework;
using Showcase.Production;
using UnityEngine;

namespace Showcase.Tests
{
    public class ProductionTests
    {
        private ProductionBuildingConfig _config;

        [SetUp]
        public void SetUp()
        {
            _config = ProductionBuildingConfig.CreateRuntime("Bakery", 3,
                new ProductionLevel(2f, 1, 3, 10),
                new ProductionLevel(1f, 2, 6, 0));
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        [Test]
        public void ValidConfig_HasNoErrors()
        {
            Assert.That(_config.Validate(), Is.Empty);
        }

        [Test]
        public void Validator_ReportsEveryBrokenRule()
        {
            var errors = ProductionConfigValidator.Validate("", 0, new[]
            {
                new ProductionLevel(0f, 0, 5, 0),
                new ProductionLevel(1f, 5, 4, 0),
            });

            Assert.That(errors, Has.Some.Contains("Display name"));
            Assert.That(errors, Has.Some.Contains("Coins per unit"));
            Assert.That(errors, Has.Some.Contains("Level 1: cycle time"));
            Assert.That(errors, Has.Some.Contains("Level 1: output per cycle"));
            Assert.That(errors, Has.Some.Contains("Level 1: upgrade cost"));
            Assert.That(errors, Has.Some.Contains("Level 2: storage (4) cannot hold"));
            Assert.That(errors, Has.Some.Contains("Level 2: storage is smaller"));
            Assert.That(errors.Any(e => e.StartsWith("Level 2: upgrade cost")), Is.False, "last level may be free");
        }

        [Test]
        public void Validator_RequiresAtLeastOneLevel()
        {
            Assert.That(ProductionConfigValidator.Validate("X", 1, new ProductionLevel[0]), Has.Some.Contains("At least one level"));
        }

        [Test]
        public void Tick_ProducesPerCycleAndReportsProgress()
        {
            var building = new ProductionBuilding(_config, new Wallet());

            building.Tick(1f);
            Assert.That(building.Stored.Value, Is.Zero);
            Assert.That(building.Progress.Value, Is.EqualTo(0.5f).Within(1e-4f));

            building.Tick(1f);
            Assert.That(building.Stored.Value, Is.EqualTo(1));
        }

        [Test]
        public void LongTick_CompletesSeveralCycles_AndStopsAtCapacity()
        {
            var building = new ProductionBuilding(_config, new Wallet());

            building.Tick(100f);

            Assert.That(building.Stored.Value, Is.EqualTo(3));
            Assert.That(building.IsFull, Is.True);
            Assert.That(building.Progress.Value, Is.Zero);
        }

        [Test]
        public void Collect_ConvertsStoredUnitsToCoins()
        {
            var wallet = new Wallet();
            var building = new ProductionBuilding(_config, wallet);
            building.Tick(4f);

            var earned = building.Collect();

            Assert.That(earned, Is.EqualTo(6));
            Assert.That(wallet.Coins.Value, Is.EqualTo(6));
            Assert.That(building.Stored.Value, Is.Zero);
        }

        [Test]
        public void Upgrade_RequiresCoins_AndStopsAtMaxLevel()
        {
            var wallet = new Wallet(5);
            var building = new ProductionBuilding(_config, wallet);

            Assert.That(building.TryUpgrade(), Is.False);

            wallet.Add(5);
            Assert.That(building.TryUpgrade(), Is.True);
            Assert.That(building.LevelIndex.Value, Is.EqualTo(1));
            Assert.That(wallet.Coins.Value, Is.Zero);

            wallet.Add(1000);
            Assert.That(building.IsMaxLevel, Is.True);
            Assert.That(building.TryUpgrade(), Is.False);
        }

        [Test]
        public void ViewModel_UpdatesWhenModelChanges()
        {
            var wallet = new Wallet();
            var building = new ProductionBuilding(_config, wallet);
            using var viewModel = new ProductionBuildingViewModel(building);

            Assert.That(viewModel.Collect.CanExecute.Value, Is.False);
            Assert.That(viewModel.Upgrade.CanExecute.Value, Is.False);

            building.Tick(2f);
            Assert.That(viewModel.Storage.Value, Is.EqualTo("Bread: 1 / 3"));
            Assert.That(viewModel.Collect.CanExecute.Value, Is.True);

            wallet.Add(10);
            Assert.That(viewModel.Upgrade.CanExecute.Value, Is.True);

            viewModel.Upgrade.TryExecute();
            Assert.That(viewModel.Title.Value, Does.Contain("Lv 2/2"));
            Assert.That(viewModel.UpgradeLabel.Value, Is.EqualTo("Max level"));
            Assert.That(viewModel.Storage.Value, Does.EndWith("1 / 6"));
        }
    }
}
