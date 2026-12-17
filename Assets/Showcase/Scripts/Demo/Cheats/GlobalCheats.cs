#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System;
using Showcase.DebugTools;
using Showcase.Production;
using UnityEngine;
using VContainer.Unity;

namespace Showcase.Demo
{
    /// <summary>
    /// Project-wide cheats, discovered through <see cref="DebugCommandAttribute"/>. Lives in the
    /// root scope, so the commands exist for the whole session.
    /// </summary>
    public sealed class GlobalCheats : IStartable, IDisposable
    {
        private readonly DebugCommandRegistry _registry;
        private readonly Wallet _wallet;
        private IDisposable _registration;

        public GlobalCheats(DebugCommandRegistry registry, Wallet wallet)
        {
            _registry = registry;
            _wallet = wallet;
        }

        public void Start() => _registration = _registry.RegisterMethods(this);

        public void Dispose() => _registration?.Dispose();

        [DebugCommand("Economy/Add 100 coins", KeyCode.F2)]
        private void AddCoins() => _wallet.Add(100);

        [DebugCommand("Time/Toggle 10x speed", KeyCode.F5)]
        private static void ToggleFastForward() => Time.timeScale = Mathf.Approximately(Time.timeScale, 1f) ? 10f : 1f;
    }
}
#endif
