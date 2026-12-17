#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace Showcase.DebugTools
{
    /// <summary>
    /// Holds debug commands registered explicitly or discovered via <see cref="DebugCommandAttribute"/>.
    /// Duplicate paths and hotkey clashes throw at registration time instead of silently
    /// shadowing each other during a QA session.
    /// </summary>
    public sealed class DebugCommandRegistry
    {
        private const BindingFlags MethodFlags =
            BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        private readonly SortedDictionary<string, DebugCommand> _byPath =
            new SortedDictionary<string, DebugCommand>(StringComparer.Ordinal);
        private readonly Dictionary<KeyCode, DebugCommand> _byHotkey = new Dictionary<KeyCode, DebugCommand>();

        public event Action Changed;

        public IEnumerable<DebugCommand> Commands => _byPath.Values;
        public IEnumerable<KeyCode> Hotkeys => _byHotkey.Keys;
        public int Count => _byPath.Count;

        public IDisposable Register(string path, Action execute, KeyCode hotkey = KeyCode.None) =>
            Register(new DebugCommand(path, execute, hotkey));

        public IDisposable Register(DebugCommand command)
        {
            if (_byPath.ContainsKey(command.Path))
                throw new InvalidOperationException($"Debug command '{command.Path}' is already registered.");

            if (command.Hotkey != KeyCode.None && _byHotkey.TryGetValue(command.Hotkey, out var clash))
                throw new InvalidOperationException(
                    $"Hotkey {command.Hotkey} of '{command.Path}' is already used by '{clash.Path}'.");

            _byPath.Add(command.Path, command);
            if (command.Hotkey != KeyCode.None)
                _byHotkey.Add(command.Hotkey, command);

            Changed?.Invoke();
            return new Unregistration(this, command);
        }

        /// <summary>
        /// Registers every <see cref="DebugCommandAttribute"/> method on <paramref name="target"/>'s
        /// type (instance and static). Dispose the result to remove them all, e.g. when the owner
        /// is destroyed.
        /// </summary>
        public IDisposable RegisterMethods(object target)
        {
            if (target == null)
                throw new ArgumentNullException(nameof(target));

            var registrations = new List<IDisposable>();
            try
            {
                foreach (var method in target.GetType().GetMethods(MethodFlags))
                {
                    var attribute = method.GetCustomAttribute<DebugCommandAttribute>();
                    if (attribute == null)
                        continue;

                    if (method.GetParameters().Length != 0)
                        throw new InvalidOperationException(
                            $"[DebugCommand] method {method.DeclaringType?.Name}.{method.Name} must be parameterless.");

                    var instance = method.IsStatic ? null : target;
                    var invoke = (Action)Delegate.CreateDelegate(typeof(Action), instance, method);
                    registrations.Add(Register(attribute.Path, invoke, attribute.Hotkey));
                }
            }
            catch
            {
                // All-or-nothing: a half-registered object would leave orphaned commands behind.
                foreach (var registration in registrations)
                    registration.Dispose();
                throw;
            }

            return new Unregistration(registrations);
        }

        public bool TryExecute(string path)
        {
            if (!_byPath.TryGetValue(path, out var command))
                return false;
            command.Execute();
            return true;
        }

        public bool TryExecuteHotkey(KeyCode key)
        {
            if (!_byHotkey.TryGetValue(key, out var command))
                return false;
            command.Execute();
            return true;
        }

        public void Clear()
        {
            _byPath.Clear();
            _byHotkey.Clear();
            Changed?.Invoke();
        }

        private void Remove(DebugCommand command)
        {
            if (!_byPath.TryGetValue(command.Path, out var registered) || registered != command)
                return;

            _byPath.Remove(command.Path);
            if (command.Hotkey != KeyCode.None)
                _byHotkey.Remove(command.Hotkey);
            Changed?.Invoke();
        }

        private sealed class Unregistration : IDisposable
        {
            private DebugCommandRegistry _registry;
            private DebugCommand _command;
            private List<IDisposable> _children;

            public Unregistration(DebugCommandRegistry registry, DebugCommand command)
            {
                _registry = registry;
                _command = command;
            }

            public Unregistration(List<IDisposable> children) => _children = children;

            public void Dispose()
            {
                _registry?.Remove(_command);
                _registry = null;
                _command = null;

                if (_children == null)
                    return;
                foreach (var child in _children)
                    child.Dispose();
                _children = null;
            }
        }
    }
}
#endif
