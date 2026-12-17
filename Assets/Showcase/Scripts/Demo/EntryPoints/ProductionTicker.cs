using Showcase.Production;
using UnityEngine;
using VContainer.Unity;

namespace Showcase.Demo
{
    /// <summary>Drives a building's simulation from VContainer's player loop instead of a MonoBehaviour Update.</summary>
    public sealed class ProductionTicker : ITickable
    {
        private readonly ProductionBuilding _building;

        public ProductionTicker(ProductionBuilding building) => _building = building;

        public void Tick() => _building.Tick(Time.deltaTime);
    }
}
