using System;
using System.Collections.Generic;
using Showcase.Binding.UGUI;

namespace Showcase.UI
{
    /// <summary>Rules a <see cref="UiCatalog"/> must satisfy; used by the inspector and unit tests.</summary>
    public static class UiCatalogValidator
    {
        public static Type ResolveType(string typeName) =>
            string.IsNullOrWhiteSpace(typeName) ? null : Type.GetType(typeName, throwOnError: false);

        public static List<string> Validate(IReadOnlyList<UiCatalog.Entry> entries)
        {
            var errors = new List<string>();
            var seen = new HashSet<Type>();

            for (var i = 0; i < entries.Count; i++)
            {
                var entry = entries[i];
                var label = $"Entry {i + 1}";

                var viewModelType = ResolveType(entry.viewModelType);
                if (viewModelType == null)
                {
                    errors.Add($"{label}: view-model type '{entry.viewModelType}' cannot be resolved.");
                }
                else if (!seen.Add(viewModelType))
                {
                    errors.Add($"{label}: {viewModelType.Name} is already mapped by another entry.");
                }

                if (entry.prefab == null)
                {
                    errors.Add($"{label}: prefab is missing.");
                    continue;
                }

                if (viewModelType != null && !HasMatchingView(entry, viewModelType))
                    errors.Add($"{label}: prefab '{entry.prefab.name}' has no BindableView<{viewModelType.Name}> component.");
            }

            return errors;
        }

        private static bool HasMatchingView(UiCatalog.Entry entry, Type viewModelType)
        {
            foreach (var view in entry.prefab.GetComponents<IBindableView>())
            {
                if (view.ViewModelType == viewModelType)
                    return true;
            }
            return false;
        }
    }
}
