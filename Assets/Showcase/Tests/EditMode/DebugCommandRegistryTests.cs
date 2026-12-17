using System;
using System.Linq;
using NUnit.Framework;
using Showcase.DebugTools;
using UnityEngine;

namespace Showcase.Tests
{
    public class DebugCommandRegistryTests
    {
        private sealed class Cheats
        {
            public int Coins;
            public static int StaticRuns;

            [DebugCommand("Economy/Add coins", KeyCode.F2)]
            private void AddCoins() => Coins += 100;

            [DebugCommand("Misc/Static")]
            private static void Static() => StaticRuns++;
        }

        private sealed class BrokenCheats
        {
            [DebugCommand("A/Ok")]
            private void Ok() { }

            [DebugCommand("A/Takes args")]
            private void TakesArgs(int value) { }
        }

        [Test]
        public void Path_IsSplitIntoCategoryAndName()
        {
            var command = new DebugCommand("Economy/Coins/Add 100", () => { });
            Assert.That(command.Category, Is.EqualTo("Economy/Coins"));
            Assert.That(command.Name, Is.EqualTo("Add 100"));
            Assert.That(new DebugCommand("Solo", () => { }).Category, Is.EqualTo("General"));
        }

        [Test]
        public void RegisterMethods_DiscoversInstanceAndStaticCommands()
        {
            var registry = new DebugCommandRegistry();
            var cheats = new Cheats();
            Cheats.StaticRuns = 0;

            registry.RegisterMethods(cheats);

            Assert.That(registry.Commands.Select(c => c.Path), Is.EqualTo(new[] { "Economy/Add coins", "Misc/Static" }));
            Assert.That(registry.TryExecuteHotkey(KeyCode.F2), Is.True);
            Assert.That(registry.TryExecute("Misc/Static"), Is.True);
            Assert.That(cheats.Coins, Is.EqualTo(100));
            Assert.That(Cheats.StaticRuns, Is.EqualTo(1));
        }

        [Test]
        public void DisposingRegistration_RemovesCommands()
        {
            var registry = new DebugCommandRegistry();
            var registration = registry.RegisterMethods(new Cheats());

            registration.Dispose();

            Assert.That(registry.Count, Is.Zero);
            Assert.That(registry.TryExecuteHotkey(KeyCode.F2), Is.False);
        }

        [Test]
        public void DuplicatePath_Throws()
        {
            var registry = new DebugCommandRegistry();
            registry.Register("A/B", () => { });
            Assert.Throws<InvalidOperationException>(() => registry.Register("A/B", () => { }));
        }

        [Test]
        public void HotkeyClash_ThrowsAndNamesBothCommands()
        {
            var registry = new DebugCommandRegistry();
            registry.Register("A/First", () => { }, KeyCode.F5);

            var exception = Assert.Throws<InvalidOperationException>(() => registry.Register("A/Second", () => { }, KeyCode.F5));
            StringAssert.Contains("A/First", exception.Message);
            StringAssert.Contains("A/Second", exception.Message);
        }

        [Test]
        public void InvalidMethod_RollsBackWholeRegistration()
        {
            var registry = new DebugCommandRegistry();
            Assert.Throws<InvalidOperationException>(() => registry.RegisterMethods(new BrokenCheats()));
            Assert.That(registry.Count, Is.Zero);
        }
    }
}
