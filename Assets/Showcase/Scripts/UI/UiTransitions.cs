using System;
using System.Collections.Generic;
using UnityEngine;

namespace Showcase.UI
{
    /// <summary>Fade and scale for views appearing and disappearing, driven by the service's tick; no tween package.</summary>
    internal sealed class UiTransitions
    {
        private sealed class Running
        {
            public CanvasGroup Group;
            public Transform Target;
            public bool Show;
            public float Elapsed;
            public Action OnDone;
        }

        private const float HiddenScale = 0.92f;

        private readonly List<Running> _running = new List<Running>();

        public float Seconds = 0.18f;

        public bool IsRunning => _running.Count > 0;

        public void Play(CanvasGroup group, Transform target, bool show, bool animate, Action onDone)
        {
            if (!animate || Seconds <= 0f)
            {
                Apply(group, target, show ? 1f : 0f);
                onDone?.Invoke();
                return;
            }

            var running = new Running { Group = group, Target = target, Show = show, OnDone = onDone };
            Apply(group, target, show ? 0f : 1f);
            _running.Add(running);
        }

        public void Tick(float deltaTime)
        {
            for (var i = _running.Count - 1; i >= 0; i--)
            {
                var running = _running[i];
                if (running.Group == null)
                {
                    _running.RemoveAt(i);
                    continue;
                }

                running.Elapsed += deltaTime;
                var t = Mathf.Clamp01(running.Elapsed / Seconds);
                Apply(running.Group, running.Target, running.Show ? t : 1f - t);
                if (t < 1f)
                    continue;

                _running.RemoveAt(i);
                running.OnDone?.Invoke();
            }
        }

        private static void Apply(CanvasGroup group, Transform target, float visibility)
        {
            group.alpha = visibility;
            target.localScale = Vector3.one * Mathf.Lerp(HiddenScale, 1f, visibility);
        }
    }
}
