using Showcase.Production;
using UnityEditor;
using UnityEngine;

namespace Showcase.Editor
{
    /// <summary>
    /// Shows validation errors and derived balance numbers next to the raw fields, so designers
    /// see the consequence of a change (throughput, time to fill, payback) without running the game.
    /// </summary>
    [CustomEditor(typeof(ProductionBuildingConfig))]
    public sealed class ProductionBuildingConfigEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            var config = (ProductionBuildingConfig)target;

            var errors = config.Validate();
            foreach (var error in errors)
                EditorGUILayout.HelpBox(error, MessageType.Error);
            if (errors.Count == 0)
                EditorGUILayout.HelpBox("Config is valid.", MessageType.Info);

            DrawDefaultInspector();

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Balance preview", EditorStyles.boldLabel);
            using (new EditorGUI.DisabledScope(true))
            {
                for (var i = 0; i < config.LevelCount; i++)
                {
                    var level = config.Levels[i];
                    var coinsPerMinute = level.UnitsPerMinute * config.CoinsPerUnit;
                    var secondsToFill = level.outputPerCycle > 0
                        ? Mathf.Ceil((float)level.storageCapacity / level.outputPerCycle) * level.cycleSeconds
                        : 0f;
                    var payback = i < config.LevelCount - 1 && coinsPerMinute > 0f
                        ? $"{level.upgradeCost / coinsPerMinute:0.0} min to afford next level"
                        : "max level";

                    EditorGUILayout.LabelField(
                        $"Lv {i + 1}",
                        $"{level.UnitsPerMinute:0.#}/min  ·  {coinsPerMinute:0.#} c/min  ·  full in {secondsToFill:0}s  ·  {payback}");
                }
            }
        }
    }
}
