#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Showcase.DebugTools
{
    /// <summary>
    /// In-game cheat menu (IMGUI, so it needs no prefab or canvas). The whole file is compiled
    /// out of release builds. It knows nothing about DI: whoever creates it hands it a registry.
    /// Toggle with the backquote key, F1 or a three-finger tap.
    /// </summary>
    public sealed class DebugMenu : MonoBehaviour
    {
        private static readonly KeyCode[] ToggleKeys = { KeyCode.BackQuote, KeyCode.F1 };

        private readonly List<KeyCode> _hotkeys = new List<KeyCode>();
        private DebugCommandRegistry _commands;
        private Vector2 _scroll;
        private bool _visible;
        private string _lastExecuted;

        public void Initialize(DebugCommandRegistry commands)
        {
            if (_commands != null)
                _commands.Changed -= CacheHotkeys;

            _commands = commands;
            _commands.Changed += CacheHotkeys;
            CacheHotkeys();
        }

        private void OnDestroy()
        {
            if (_commands != null)
                _commands.Changed -= CacheHotkeys;
        }

        private void CacheHotkeys()
        {
            _hotkeys.Clear();
            _hotkeys.AddRange(_commands.Hotkeys);
        }

        private void Update()
        {
            if (_commands == null)
                return;

            if (ToggleKeys.Any(Input.GetKeyDown) || ThreeFingerTap())
                _visible = !_visible;

            // Iterate a cached list: a command may register/unregister others while executing.
            for (var i = 0; i < _hotkeys.Count; i++)
            {
                var key = _hotkeys[i];
                if (Input.GetKeyDown(key) && _commands.TryExecuteHotkey(key))
                    _lastExecuted = key.ToString();
            }
        }

        private static bool ThreeFingerTap() =>
            Input.touchCount == 3 && Input.GetTouch(2).phase == TouchPhase.Began;

        private void OnGUI()
        {
            if (!_visible || _commands == null)
                return;

            var scale = Mathf.Max(1f, Screen.dpi / 160f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            var area = new Rect(10f, 10f, 320f, Screen.height / scale - 20f);

            GUILayout.BeginArea(area, "Debug Menu", GUI.skin.window);
            _scroll = GUILayout.BeginScrollView(_scroll);

            foreach (var group in _commands.Commands.GroupBy(command => command.Category))
            {
                GUILayout.Label(group.Key, GUI.skin.box);
                foreach (var command in group)
                {
                    if (GUILayout.Button(command.Label))
                    {
                        command.Execute();
                        _lastExecuted = command.Path;
                    }
                }
            }

            GUILayout.EndScrollView();
            if (!string.IsNullOrEmpty(_lastExecuted))
                GUILayout.Label($"Last: {_lastExecuted}");
            if (GUILayout.Button("Close"))
                _visible = false;
            GUILayout.EndArea();
        }
    }
}
#endif
