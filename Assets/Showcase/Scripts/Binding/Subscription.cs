using System;

namespace Showcase.Binding
{
    /// <summary>Disposable that runs an action exactly once.</summary>
    public sealed class Subscription : IDisposable
    {
        private Action _onDispose;

        public Subscription(Action onDispose) => _onDispose = onDispose;

        public void Dispose()
        {
            _onDispose?.Invoke();
            _onDispose = null;
        }
    }
}
