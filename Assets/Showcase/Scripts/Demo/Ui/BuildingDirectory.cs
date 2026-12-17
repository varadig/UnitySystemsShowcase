using System;
using System.Collections.Generic;
using Showcase.Binding;
using UnityEngine;

namespace Showcase.Demo
{
    /// <summary>
    /// Scene-wide lookup from a world position to the building there. Building scopes add
    /// themselves on start and remove themselves on dispose.
    /// </summary>
    public sealed class BuildingDirectory
    {
        public interface IEntry
        {
            bool Contains(Vector2 worldPoint);
            /// <summary>The building was tapped on the board.</summary>
            void Tap();

            /// <summary>A HUD shortcut view-model for this building; the caller owns it.</summary>
            BuildingButtonViewModel CreateHudButton();
        }

        private readonly List<IEntry> _entries = new List<IEntry>();

        public int Count => _entries.Count;

        /// <summary>In the order they were added.</summary>
        public IReadOnlyList<IEntry> Entries => _entries;

        public IDisposable Add(IEntry entry)
        {
            _entries.Add(entry);
            return new Subscription(() => _entries.Remove(entry));
        }

        public IEntry HitTest(Vector2 worldPoint)
        {
            // Last added is drawn on top, so test in reverse.
            for (var i = _entries.Count - 1; i >= 0; i--)
            {
                if (_entries[i].Contains(worldPoint))
                    return _entries[i];
            }
            return null;
        }
    }
}
