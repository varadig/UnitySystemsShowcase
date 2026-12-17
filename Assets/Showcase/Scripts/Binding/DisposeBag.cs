using System;
using System.Collections.Generic;

namespace Showcase.Binding
{
    /// <summary>
    /// Collects subscriptions so a view can release all of its bindings in one call
    /// (typically from OnDestroy or when it is re-bound to another view-model).
    /// </summary>
    public sealed class DisposeBag : IDisposable
    {
        private readonly List<IDisposable> _items = new List<IDisposable>();

        public int Count => _items.Count;

        public void Add(IDisposable item)
        {
            if (item != null)
                _items.Add(item);
        }

        public void Dispose()
        {
            for (var i = _items.Count - 1; i >= 0; i--)
                _items[i].Dispose();
            _items.Clear();
        }
    }

    public static class DisposeBagExtensions
    {
        public static T AddTo<T>(this T disposable, DisposeBag bag) where T : IDisposable
        {
            bag.Add(disposable);
            return disposable;
        }
    }
}
