using System;
using Showcase.Production;
using UnityEngine;

namespace Showcase.Demo
{
    /// <summary>Scene-authored placement of one building: config, tile, and the UI that shows it.</summary>
    [Serializable]
    public sealed class BuildingSlot
    {
        public ProductionBuildingConfig config;
        public Vector2Int tile;
        public BuildingPanelView panel;
        public BuildingHudButton hudButton;
    }
}
