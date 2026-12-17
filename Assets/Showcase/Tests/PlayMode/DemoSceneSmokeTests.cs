using System.Collections;
using System.Linq;
using NUnit.Framework;
using Showcase.DebugTools;
using Showcase.Demo;
using Showcase.Production;
using Showcase.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using VContainer;
using VContainer.Unity;

namespace Showcase.Tests
{
    /// <summary>
    /// Loads the real demo scene and checks that the scope hierarchy, configs, models and the UI
    /// system are wired together: HUD as the root screen, overlays opened from buildings, the
    /// modal confirmation, Back and PopToRoot. Catches broken registrations and serialized
    /// references that EditMode tests cannot see.
    /// </summary>
    public class DemoSceneSmokeTests
    {
        private LifetimeScope _sceneScope;
        private IUiService _ui;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync("Main", LoadSceneMode.Single);
            // Building scopes are created by an IStartable, and their own entry points start a frame later.
            yield return null;
            yield return null;
            _sceneScope = LifetimeScope.Find<DemoSceneScope>();
            _ui = _sceneScope.Container.Resolve<IUiService>();
            _ui.TransitionSeconds = 0f;
        }

        [Test]
        public void SceneScope_IsChildOfProjectRootScope()
        {
            Assert.That(_sceneScope, Is.Not.Null);
            Assert.That(_sceneScope.Parent, Is.InstanceOf<ProjectLifetimeScope>());
        }

        [Test]
        public void Hud_IsTheRootScreen_AndCannotBePopped()
        {
            Assert.That(_ui.Screens.Count, Is.EqualTo(1));
            Assert.That(_ui.Screens.Top, Is.InstanceOf<HudViewModel>());
            Assert.That(_ui.Screens.Pop(), Is.False);
            Assert.That(_ui.Back(), Is.False);
            Assert.That(Object.FindObjectsByType<BuildingPanelView>(FindObjectsInactive.Include, FindObjectsSortMode.None), Is.Empty,
                "no panel is placed in the scene; overlays come from the catalog");
        }

        [Test]
        public void Wallet_IsProjectSingleton()
        {
            var fromScene = _sceneScope.Container.Resolve<Wallet>();
            var fromRoot = _sceneScope.Parent.Container.Resolve<Wallet>();
            Assert.That(fromScene, Is.SameAs(fromRoot));
        }

        [Test]
        public void BuildingVisuals_AreOnTheBoard_AndTappableThroughTheDirectory()
        {
            var visuals = Object.FindObjectsByType<BuildingVisualView>(FindObjectsSortMode.None);
            Assert.That(visuals.Select(v => v.name), Is.EquivalentTo(new[] { "Bakery Building", "Mill Building" }));

            var directory = _sceneScope.Container.Resolve<BuildingDirectory>();
            var bakery = Visual("Bakery Building");
            Assert.That(directory.HitTest(bakery.transform.position), Is.SameAs(bakery));
        }

        [Test]
        public void EachBuilding_HasAFloatingStatus_FromTheCatalog()
        {
            Assert.That(_ui.Floating.Count, Is.EqualTo(2));
            Assert.That(Object.FindObjectsByType<BuildingStatusView>(FindObjectsSortMode.None), Has.Length.EqualTo(2));
        }

        [UnityTest]
        public IEnumerator DestroyedAnchor_HidesItsFloatingElement_AndReturnsTheViewToThePool()
        {
            var config = ProductionBuildingConfig.CreateRuntime("Test", 1, new ProductionLevel(1f, 1, 5, 0));
            var viewModel = new BuildingStatusViewModel(new ProductionBuildingViewModel(new ProductionBuilding(config, new Wallet())));
            var anchor = new GameObject("Anchor");

            var before = _ui.Floating.Count;
            var handle = _ui.Floating.Show(viewModel, anchor.transform, owned: true);
            Assert.That(_ui.Floating.Count, Is.EqualTo(before + 1));

            Object.Destroy(anchor);
            yield return null;
            yield return null;

            Assert.That(handle.IsActive, Is.False);
            Assert.That(_ui.Floating.Count, Is.EqualTo(before));
            Assert.That(_ui.Floating.PooledCount, Is.GreaterThanOrEqualTo(1));
            Object.Destroy(config);
        }

        [Test]
        public void TappingABuilding_OpensItsOverlay_AndTappingAgainClosesIt()
        {
            Visual("Bakery Building").Tap();
            Assert.That(_ui.Overlays.Count, Is.EqualTo(1));
            Assert.That(_ui.Overlays.Top, Is.InstanceOf<BuildingPanelViewModel>());
            Assert.That(Label(Panel(), "Title").text, Does.StartWith("Bakery"));

            Visual("Bakery Building").Tap();
            Assert.That(_ui.Overlays.Count, Is.EqualTo(0));
        }

        [UnityTest]
        public IEnumerator OpeningAnotherBuilding_ReplacesThePanel()
        {
            HudButton("Bakery").onClick.Invoke();
            HudButton("Mill").onClick.Invoke();
            yield return null;

            Assert.That(_ui.Overlays.Count, Is.EqualTo(1));
            Assert.That(Label(Panel(), "Title").text, Does.StartWith("Mill"));
        }

        [Test]
        public void OutsideClick_ClosesThePanel_ButAClickOnItDoesNot()
        {
            Visual("Bakery Building").Tap();
            var content = Panel().GetComponent<RectTransform>();

            _ui.HandlePress(ScreenPoint(content, Vector2.zero));
            Assert.That(_ui.Overlays.Count, Is.EqualTo(1), "a press inside the content keeps it open");

            _ui.HandlePress(ScreenPoint(content, new Vector2(8000f, 8000f)));
            Assert.That(_ui.Overlays.Count, Is.EqualTo(0));
        }

        [UnityTest]
        public IEnumerator Building_FillAndCollect_UpdatesSharedWalletAndViews()
        {
            var wallet = _sceneScope.Container.Resolve<Wallet>();
            var coinsBefore = wallet.Coins.Value;
            Assert.That(Label(Hud(), "CoinsLabel").text, Is.EqualTo($"{coinsBefore:N0} coins"));

            HudButton("Bakery").onClick.Invoke();
            var panel = Panel();
            var collect = panel.GetComponentsInChildren<Button>(true).Single(b => b.name == "CollectButton");
            Assert.That(collect.interactable, Is.False, "nothing produced yet");

            var commands = _sceneScope.Container.Resolve<DebugCommandRegistry>();
            Assert.That(commands.TryExecute("Bakery/Fill storage"), Is.True);
            Assert.That(collect.interactable, Is.True);
            Assert.That(HudButtonBadge("Mill"), Does.StartWith("0/"), "buildings have separate scoped state");

            collect.onClick.Invoke();
            yield return null;

            Assert.That(wallet.Coins.Value, Is.GreaterThan(coinsBefore));
            Assert.That(Label(Hud(), "CoinsLabel").text, Is.EqualTo($"{wallet.Coins.Value:N0} coins"));
            Assert.That(collect.interactable, Is.False);
        }

        [Test]
        public void ModalConfirmation_HidesHudAndFloating_AndRestoresThemWhenClosed()
        {
            Run("Economy/Add 100 coins");
            Visual("Bakery Building").Tap();
            Click("UpgradeButton");

            Assert.That(_ui.Overlays.Count, Is.EqualTo(2));
            Assert.That(_ui.Overlays.Top, Is.InstanceOf<UpgradeConfirmViewModel>());
            Assert.That(Hud().gameObject.activeSelf, Is.False);
            Assert.That(Object.FindObjectsByType<BuildingStatusView>(FindObjectsSortMode.None), Is.Empty, "floating elements are inactive");
            Assert.That(_ui.BlocksWorldInput, Is.True);

            _ui.Overlays.Pop();

            Assert.That(Hud().gameObject.activeSelf, Is.True);
            Assert.That(Object.FindObjectsByType<BuildingStatusView>(FindObjectsSortMode.None), Has.Length.EqualTo(2));
            Assert.That(_ui.BlocksWorldInput, Is.False);
            Assert.That(_ui.Overlays.Count, Is.EqualTo(1), "the building panel below stays");
        }

        [Test]
        public void BackdropClick_ClosesOnlyTheConfirmation()
        {
            Run("Economy/Add 100 coins");
            Visual("Bakery Building").Tap();
            Click("UpgradeButton");

            _ui.HandlePress(ScreenPoint(Object.FindAnyObjectByType<UpgradeConfirmView>().GetComponent<RectTransform>(), new Vector2(8000f, 8000f)));

            Assert.That(_ui.Overlays.Count, Is.EqualTo(1));
            Assert.That(_ui.Overlays.Top, Is.InstanceOf<BuildingPanelViewModel>());
            Assert.That(_ui.BlocksWorldInput, Is.True, "the press that closed the backdrop must not reach the world");
        }

        [Test]
        public void Back_PopsOverlaysFirst_ThenTheTopScreen_NeverTheRoot()
        {
            Run("Economy/Add 100 coins");
            Click("StatisticsButton");
            Visual("Bakery Building").Tap();
            Click("UpgradeButton");
            Assert.That(_ui.Screens.Count, Is.EqualTo(2));
            Assert.That(_ui.Overlays.Count, Is.EqualTo(2));

            Assert.That(_ui.Back(), Is.True);
            Assert.That(_ui.Overlays.Count, Is.EqualTo(1), "confirmation closed first");
            Assert.That(_ui.Back(), Is.True);
            Assert.That(_ui.Overlays.Count, Is.EqualTo(0));
            Assert.That(_ui.Screens.Count, Is.EqualTo(2), "screens are only popped once no overlay is left");

            Assert.That(_ui.Back(), Is.True);
            Assert.That(_ui.Screens.Count, Is.EqualTo(1));
            Assert.That(_ui.Back(), Is.False);
        }

        [Test]
        public void ConfirmingTheUpgrade_UpgradesAndClosesEverything()
        {
            Run("Economy/Add 100 coins");
            var wallet = _sceneScope.Container.Resolve<Wallet>();
            var before = wallet.Coins.Value;
            Visual("Bakery Building").Tap();
            Click("UpgradeButton");

            Click("ConfirmButton");

            Assert.That(_ui.Overlays.Count, Is.EqualTo(0));
            Assert.That(wallet.Coins.Value, Is.EqualTo(before - 20));
        }

        [Test]
        public void StatisticsScreen_ReplacesTheHudUntilClosed()
        {
            Click("StatisticsButton");

            Assert.That(_ui.Screens.Top, Is.InstanceOf<StatisticsViewModel>());
            Assert.That(Hud().gameObject.activeSelf, Is.False);

            Click("CloseButton");

            Assert.That(_ui.Screens.Count, Is.EqualTo(1));
            Assert.That(Hud().gameObject.activeSelf, Is.True);
        }

        private void Run(string command) => _sceneScope.Container.Resolve<DebugCommandRegistry>().TryExecute(command);

        private static BuildingVisualView Visual(string name) =>
            Object.FindObjectsByType<BuildingVisualView>(FindObjectsSortMode.None).Single(v => v.name == name);

        private static HudView Hud() => Object.FindAnyObjectByType<HudView>(FindObjectsInactive.Include);

        private static BuildingPanelView Panel() => Object.FindAnyObjectByType<BuildingPanelView>();

        private static Vector2 ScreenPoint(RectTransform rect, Vector2 offset) =>
            (Vector2)RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center)) + offset;

        private static Button HudButton(string buildingName) =>
            Object.FindObjectsByType<BuildingHudButton>(FindObjectsSortMode.None)
                .Single(b => b.gameObject.activeSelf && b.GetComponentsInChildren<Text>().Any(t => t.name == "Name" && t.text == buildingName))
                .GetComponent<Button>();

        private static string HudButtonBadge(string buildingName) =>
            HudButton(buildingName).GetComponentsInChildren<Text>().Single(t => t.name == "BadgeLabel").text;

        private static void Click(string buttonName) =>
            Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Single(b => b.name == buttonName).onClick.Invoke();

        private static Text Label(Component root, string name) =>
            root.GetComponentsInChildren<Text>(true).Single(t => t.name == name);
    }
}
