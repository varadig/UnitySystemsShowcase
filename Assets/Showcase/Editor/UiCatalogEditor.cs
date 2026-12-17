using Showcase.UI;
using UnityEditor;
using UnityEngine;

namespace Showcase.Editor
{
    /// <summary>Shows validation errors above the entry list, so a broken mapping is visible before Play.</summary>
    [CustomEditor(typeof(UiCatalog))]
    public sealed class UiCatalogEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            var catalog = (UiCatalog)target;

            var errors = catalog.Validate();
            foreach (var error in errors)
                EditorGUILayout.HelpBox(error, MessageType.Error);
            if (errors.Count == 0)
                EditorGUILayout.HelpBox($"Catalog is valid: {catalog.Entries.Count} entries.", MessageType.Info);

            DrawDefaultInspector();
        }
    }
}
