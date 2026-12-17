using System;
using Showcase.Production;
using UnityEngine;

namespace Showcase.Demo
{
    /// <summary>Scene-authored placement of one building: its config and board tile.</summary>
    [Serializable]
    public sealed class BuildingSlot
    {
        public ProductionBuildingConfig config;
        public Vector2Int tile;
    }
}
