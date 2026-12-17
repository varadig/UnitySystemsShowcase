#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System;
using Showcase.DebugTools;
using Showcase.Production;
using UnityEngine;

namespace Showcase.Demo
{
    /// <summary>
    /// Demo cheats. Instance methods keep cheats close to the state they touch without any
    /// global singletons; the registry discovers them through <see cref="DebugCommandAttribute"/>.
    /// </summary>
    public sealed class DemoCheats
    {
        private readonly Wallet _wallet;
        private readonly ProductionBuilding _building;

        private DemoCheats(Wallet wallet, ProductionBuilding building)
        {
            _wallet = wallet;
            _building = building;
        }

        public static IDisposable Register(Wallet wallet, ProductionBuilding building) =>
            DebugMenu.Commands.RegisterMethods(new DemoCheats(wallet, building));

        [DebugCommand("Economy/Add 100 coins", KeyCode.F2)]
        private void AddCoins() => _wallet.Add(100);

        [DebugCommand("Production/Finish current cycle", KeyCode.F3)]
        private void FinishCycle() => _building.CompleteCurrentCycle();

        [DebugCommand("Production/Fill storage", KeyCode.F4)]
        private void FillStorage()
        {
            while (!_building.IsFull)
                _building.CompleteCurrentCycle();
        }

        [DebugCommand("Production/Upgrade for free")]
        private void FreeUpgrade()
        {
            _wallet.Add(_building.UpgradeCost);
            _building.TryUpgrade();
        }

        [DebugCommand("Time/Toggle 10x speed", KeyCode.F5)]
        private static void ToggleFastForward() => Time.timeScale = Mathf.Approximately(Time.timeScale, 1f) ? 10f : 1f;
    }
}
#endif
