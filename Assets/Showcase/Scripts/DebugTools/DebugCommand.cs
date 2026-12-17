#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System;
using UnityEngine;

namespace Showcase.DebugTools
{
    public sealed class DebugCommand
    {
        public DebugCommand(string path, Action execute, KeyCode hotkey = KeyCode.None)
        {
            if (string.IsNullOrWhiteSpace(path))
                throw new ArgumentException("Debug command path is empty.", nameof(path));

            Path = path.Trim();
            Execute = execute ?? throw new ArgumentNullException(nameof(execute));
            Hotkey = hotkey;

            var slash = Path.LastIndexOf('/');
            Category = slash > 0 ? Path.Substring(0, slash) : "General";
            Name = slash > 0 ? Path.Substring(slash + 1) : Path;
        }

        public string Path { get; }
        public string Category { get; }
        public string Name { get; }
        public KeyCode Hotkey { get; }
        public Action Execute { get; }

        public string Label => Hotkey == KeyCode.None ? Name : $"{Name}  [{Hotkey}]";
    }
}
#endif
