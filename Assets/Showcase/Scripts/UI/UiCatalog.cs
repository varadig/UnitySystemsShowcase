using System;
using System.Collections.Generic;
using UnityEngine;

namespace Showcase.UI
{
    /// <summary>
    /// Designer-authored map from view-model type to the prefab that shows it and the kind of UI
    /// element it is. Game code asks for UI by view-model and never sees a prefab or a path.
    /// </summary>
    [CreateAssetMenu(menuName = "Showcase/UI Catalog", fileName = "UiCatalog")]
    public sealed class UiCatalog : ScriptableObject
    {
        [Serializable]
        public sealed class Entry
        {
            /// <summary>Written by <see cref="TypeName"/>; the inspector shows it as text.</summary>
            public string viewModelType;
            public GameObject prefab;
            public UiElementKind kind;
        }

        [SerializeField] private List<Entry> entries = new List<Entry>();

        private Dictionary<Type, Entry> _lookup;

        public IReadOnlyList<Entry> Entries => entries;

        public static string TypeName(Type type) => $"{type.FullName}, {type.Assembly.GetName().Name}";

        public static UiCatalog CreateRuntime(params (Type viewModel, GameObject prefab, UiElementKind kind)[] items)
        {
            var catalog = CreateInstance<UiCatalog>();
            foreach (var (viewModel, prefab, kind) in items)
                catalog.entries.Add(new Entry { viewModelType = TypeName(viewModel), prefab = prefab, kind = kind });
            return catalog;
        }

        public List<string> Validate() => UiCatalogValidator.Validate(entries);

        public Entry Find(Type viewModelType)
        {
            if (_lookup == null)
                BuildLookup();

            if (!_lookup.TryGetValue(viewModelType, out var entry))
                throw new KeyNotFoundException($"{name} has no entry for view-model {viewModelType.Name}.");
            return entry;
        }

        private void BuildLookup()
        {
            _lookup = new Dictionary<Type, Entry>();
            foreach (var entry in entries)
            {
                var type = UiCatalogValidator.ResolveType(entry.viewModelType);
                if (type != null)
                    _lookup[type] = entry;
            }
        }

        private void OnValidate() => _lookup = null;
    }
}
