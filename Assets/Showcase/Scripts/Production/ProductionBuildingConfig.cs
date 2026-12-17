using System.Collections.Generic;
using UnityEngine;

namespace Showcase.Production
{
    /// <summary>
    /// Designer-facing definition of a timed production building. Everything about the
    /// building's balance lives here; no code change is needed to add levels or retune them.
    /// </summary>
    [CreateAssetMenu(menuName = "Showcase/Production Building", fileName = "ProductionBuilding")]
    public sealed class ProductionBuildingConfig : ScriptableObject
    {
        [SerializeField] private string displayName = "Bakery";
        [SerializeField] private string productName = "Bread";
        [SerializeField] private Color tint = new Color(0.95f, 0.7f, 0.35f);
        [SerializeField, Min(1)] private int coinsPerUnit = 2;
        [SerializeField] private List<ProductionLevel> levels = new List<ProductionLevel>
        {
            new ProductionLevel(5f, 1, 5, 20),
            new ProductionLevel(4f, 2, 10, 60),
            new ProductionLevel(3f, 3, 20, 0),
        };

        public string DisplayName => displayName;
        public string ProductName => productName;
        public Color Tint => tint;
        public int CoinsPerUnit => coinsPerUnit;
        public IReadOnlyList<ProductionLevel> Levels => levels;
        public int LevelCount => levels.Count;

        public List<string> Validate() => ProductionConfigValidator.Validate(displayName, coinsPerUnit, levels);

        /// <summary>Builds an in-memory config, for tests and procedural content.</summary>
        public static ProductionBuildingConfig CreateRuntime(string name, int coinsPerUnit, params ProductionLevel[] levels)
        {
            var config = CreateInstance<ProductionBuildingConfig>();
            config.name = name;
            config.displayName = name;
            config.coinsPerUnit = coinsPerUnit;
            config.levels = new List<ProductionLevel>(levels);
            return config;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            foreach (var error in Validate())
                Debug.LogWarning($"[{name}] {error}", this);
        }
#endif
    }
}
