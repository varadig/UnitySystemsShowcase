using System.Collections;
using System.Linq;
using NUnit.Framework;
using Showcase.DebugTools;
using Showcase.Demo;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Showcase.Tests
{
    /// <summary>
    /// Loads the real demo scene and checks that config, model, view-model, views and cheats
    /// are wired together. Catches broken serialized references that EditMode tests cannot see.
    /// </summary>
    public class DemoSceneSmokeTests
    {
        [UnityTest]
        public IEnumerator DemoScene_BindsUiAndReactsToCheats()
        {
            yield return SceneManager.LoadSceneAsync("Demo", LoadSceneMode.Single);
            yield return null;

            var panel = Object.FindAnyObjectByType<BuildingPanelView>();
            var wallet = Object.FindAnyObjectByType<WalletView>();
            Assert.That(panel, Is.Not.Null);
            Assert.That(wallet, Is.Not.Null);

            Assert.That(Label(wallet, "Coins").text, Is.EqualTo("10 coins"));
            Assert.That(Label(panel, "Title").text, Does.Contain("Lv 1/"));

            var collect = panel.GetComponentsInChildren<Button>().Single(b => b.name == "CollectButton");
            Assert.That(collect.interactable, Is.False, "nothing produced yet");

            Assert.That(DebugMenu.Commands.TryExecute("Production/Fill storage"), Is.True);
            Assert.That(collect.interactable, Is.True);

            collect.onClick.Invoke();
            Assert.That(Label(wallet, "Coins").text, Is.Not.EqualTo("10 coins"));
            Assert.That(collect.interactable, Is.False);
        }

        private static Text Label(Component root, string name) =>
            root.GetComponentsInChildren<Text>().Single(t => t.name == name);
    }
}
