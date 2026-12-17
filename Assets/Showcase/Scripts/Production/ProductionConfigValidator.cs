using System.Collections.Generic;

namespace Showcase.Production
{
    /// <summary>
    /// Rules a designer-authored production config must satisfy. Used by the custom inspector,
    /// OnValidate and unit tests, so a broken asset is caught before anyone presses Play.
    /// </summary>
    public static class ProductionConfigValidator
    {
        public static List<string> Validate(string displayName, int coinsPerUnit, IReadOnlyList<ProductionLevel> levels)
        {
            var errors = new List<string>();

            if (string.IsNullOrWhiteSpace(displayName))
                errors.Add("Display name is empty.");

            if (coinsPerUnit <= 0)
                errors.Add("Coins per unit must be greater than 0.");

            if (levels == null || levels.Count == 0)
            {
                errors.Add("At least one level is required.");
                return errors;
            }

            for (var i = 0; i < levels.Count; i++)
            {
                var level = levels[i];
                var label = $"Level {i + 1}";
                var isLast = i == levels.Count - 1;

                if (level.cycleSeconds <= 0f)
                    errors.Add($"{label}: cycle time must be greater than 0.");

                if (level.outputPerCycle <= 0)
                    errors.Add($"{label}: output per cycle must be greater than 0.");

                if (level.storageCapacity < level.outputPerCycle)
                    errors.Add($"{label}: storage ({level.storageCapacity}) cannot hold a single batch ({level.outputPerCycle}).");

                if (!isLast && level.upgradeCost <= 0)
                    errors.Add($"{label}: upgrade cost must be greater than 0 (only the last level may be free).");

                if (i > 0 && level.storageCapacity < levels[i - 1].storageCapacity)
                    errors.Add($"{label}: storage is smaller than level {i}; upgrading would destroy stored goods.");
            }

            return errors;
        }
    }
}
