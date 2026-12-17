using System;
using System.Diagnostics;
using UnityEngine;

namespace Showcase.DebugTools
{
    /// <summary>
    /// Marks a parameterless method as a debug command. The attribute is [Conditional], so in
    /// release builds the compiler drops every usage and no cheat metadata ships.
    /// </summary>
    /// <example>
    /// <code>[DebugCommand("Economy/Add 100 coins", KeyCode.F2)] void AddCoins() => wallet.Add(100);</code>
    /// </example>
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
    [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
    public sealed class DebugCommandAttribute : Attribute
    {
        public DebugCommandAttribute(string path, KeyCode hotkey = KeyCode.None)
        {
            Path = path;
            Hotkey = hotkey;
        }

        /// <summary>"Category/Name". The category groups buttons in the menu.</summary>
        public string Path { get; }
        public KeyCode Hotkey { get; }
    }
}
