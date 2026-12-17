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

            var collect = bakery.GetComponentsInChildren<Button>().Single(b => b.name == "CollectButton");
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
        public void Wallet_IsProjectSingleton()
        {
            var fromScene = _sceneScope.Container.Resolve<Wallet>();
            var fromRoot = _sceneScope.Parent.Container.Resolve<Wallet>();
            Assert.That(fromScene, Is.SameAs(fromRoot));
        }

        private static Component Panel(string name) =>
            Object.FindObjectsByType<BuildingPanelView>(FindObjectsSortMode.None).Single(p => p.name == name);

        private static Text Label(Component root, string name) =>
            root.GetComponentsInChildren<Text>().Single(t => t.name == name);
    }
}
