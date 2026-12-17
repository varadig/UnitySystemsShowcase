using System.Collections;
using System.Linq;
using NUnit.Framework;
using Showcase.DebugTools;
using Showcase.Demo;
using Showcase.Production;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using VContainer;
using VContainer.Unity;

namespace Showcase.Tests
{
    /// <summary>
    /// Loads the real demo scene and checks that the scope hierarchy, configs, models, views and
    /// cheats are wired together. Catches broken registrations and serialized references that
    /// EditMode tests cannot see.
    /// </summary>
    public class DemoSceneSmokeTests
    {
        private LifetimeScope _sceneScope;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync("Demo", LoadSceneMode.Single);
            // Building scopes are created by an IStartable, and their own entry points start a frame later.
            yield return null;
            yield return null;
            _sceneScope = LifetimeScope.Find<DemoSceneScope>();
        }

        [Test]
        public void SceneScope_IsChildOfProjectRootScope()
        {
            Assert.That(_sceneScope, Is.Not.Null);
            Assert.That(_sceneScope.Parent, Is.InstanceOf<ProjectLifetimeScope>());
        }

        [UnityTest]
        public IEnumerator Building_FillAndCollect_UpdatesSharedWalletAndViews()
        {
            var wallet = Object.FindAnyObjectByType<WalletView>();
            var bakery = Panel("BakeryPanel");
            var mill = Panel("MillPanel");

            Assert.That(Label(wallet, "Coins").text, Is.EqualTo("10 coins"));
            Assert.That(Label(bakery, "Title").text, Does.StartWith("Bakery"));
            Assert.That(Label(mill, "Title").text, Does.StartWith("Mill"));

            var collect = bakery.GetComponentsInChildren<Button>(true).Single(b => b.name == "CollectButton");
            Assert.That(collect.interactable, Is.False, "nothing produced yet");

            var commands = _sceneScope.Container.Resolve<DebugCommandRegistry>();
            Assert.That(commands.TryExecute("Bakery/Fill storage"), Is.True);
            Assert.That(collect.interactable, Is.True);
            Assert.That(Label(mill, "Storage").text, Does.Contain(": 0 /"), "buildings have separate scoped state");

            collect.onClick.Invoke();
            yield return null;

            Assert.That(Label(wallet, "Coins").text, Is.Not.EqualTo("10 coins"));
            Assert.That(collect.interactable, Is.False);
        }

        [Test]
        public void Panels_StartHidden_AndHudButtonOpensOneAtATime()
        {
            var bakery = Panel("BakeryPanel");
            var mill = Panel("MillPanel");
            Assert.That(bakery.gameObject.activeSelf, Is.False, "board must be visible at start");
            Assert.That(mill.gameObject.activeSelf, Is.False);

            HudButton("BakeryHudButton").onClick.Invoke();
            Assert.That(bakery.gameObject.activeSelf, Is.True);

            HudButton("MillHudButton").onClick.Invoke();
            Assert.That(bakery.gameObject.activeSelf, Is.False);
            Assert.That(mill.gameObject.activeSelf, Is.True);

            mill.GetComponentsInChildren<Button>(true).Single(b => b.name == "CloseButton").onClick.Invoke();
            Assert.That(mill.gameObject.activeSelf, Is.False);
        }

        [Test]
        public void BuildingVisuals_AreOnTheBoard_AndTappableThroughTheDirectory()
        {
            var visuals = Object.FindObjectsByType<BuildingVisualView>(FindObjectsSortMode.None);
            Assert.That(visuals.Select(v => v.name), Is.EquivalentTo(new[] { "Bakery Building", "Mill Building" }));

            var directory = _sceneScope.Container.Resolve<BuildingDirectory>();
            var bakery = visuals.Single(v => v.name == "Bakery Building");
            var hit = directory.HitTest(bakery.transform.position);
            Assert.That(hit, Is.SameAs(bakery));
            Assert.That(hit.Popup, Is.SameAs(Panel("BakeryPanel")));
        }

        [Test]
        public void Wallet_IsProjectSingleton()
        {
            var fromScene = _sceneScope.Container.Resolve<Wallet>();
            var fromRoot = _sceneScope.Parent.Container.Resolve<Wallet>();
            Assert.That(fromScene, Is.SameAs(fromRoot));
        }

        private static BuildingPanelView Panel(string name) =>
            Object.FindObjectsByType<BuildingPanelView>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single(p => p.name == name);

        private static Button HudButton(string name) =>
            Object.FindObjectsByType<BuildingHudButton>(FindObjectsSortMode.None).Single(b => b.name == name).GetComponent<Button>();

        private static Text Label(Component root, string name) =>
            root.GetComponentsInChildren<Text>(true).Single(t => t.name == name);
    }
}
