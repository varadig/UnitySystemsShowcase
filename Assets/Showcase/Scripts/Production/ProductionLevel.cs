using System;
using UnityEngine;

namespace Showcase.Production
{
    [Serializable]
    public struct ProductionLevel
    {
        [Tooltip("Seconds to produce one batch.")]
        public float cycleSeconds;

        [Tooltip("Units produced per completed cycle.")]
        public int outputPerCycle;

        [Tooltip("Production pauses when this many units are waiting to be collected.")]
        public int storageCapacity;

        [Tooltip("Coins needed to upgrade FROM this level to the next. Ignored on the last level.")]
        public int upgradeCost;

        public ProductionLevel(float cycleSeconds, int outputPerCycle, int storageCapacity, int upgradeCost)
        {
            this.cycleSeconds = cycleSeconds;
            this.outputPerCycle = outputPerCycle;
            this.storageCapacity = storageCapacity;
            this.upgradeCost = upgradeCost;
        }

        public float UnitsPerMinute => cycleSeconds > 0f ? outputPerCycle * 60f / cycleSeconds : 0f;
    }
}
