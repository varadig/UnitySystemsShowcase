using System;
using Showcase.Production;
using UnityEngine;

namespace Showcase.Demo
{
    /// <summary>Scene-authored placement of one building: which config, which tile, which panel shows it.</summary>
    [Serializable]
    public sealed class BuildingSlot
    {
        public ProductionBuildingConfig config;
        public Vector2Int tile;
        public BuildingPanelView panel;
    }
}
