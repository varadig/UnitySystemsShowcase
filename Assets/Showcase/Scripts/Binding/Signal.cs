using System;
using System.Collections.Generic;

namespace Showcase.Binding
{
    /// <summary>
    /// Read side of a one-shot event stream. Use it for things that happen (a batch was produced,
    /// coins were collected) rather than state, so late subscribers do not replay old events.
    /// </summary>
    public interface ISignal<out T>
    {
        IDisposable Subscribe(Action<T> onFired);
    }

    public sealed class Signal<T> : ISignal<T>
    {
        private readonly List<Action<T>> _subscribers = new List<Action<T>>();

        public int SubscriberCount => _subscribers.Count;

        public IDisposable Subscribe(Action<T> onFired)
        {
            if (onFired == null)
                throw new ArgumentNullException(nameof(onFired));

            _subscribers.Add(onFired);
            return new Subscription(() => _subscribers.Remove(onFired));
        }

        public void Fire(T value)
        {
            foreach (var subscriber in _subscribers.ToArray())
                subscriber(value);
        }
    }

    public static class SignalExtensions
    {
        /// <summary>Maps a signal; the returned handle owns the upstream subscription.</summary>
        public static DerivedSignal<TResult> Select<TSource, TResult>(this ISignal<TSource> source, Func<TSource, TResult> selector)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            if (selector == null) throw new ArgumentNullException(nameof(selector));

            var derived = new DerivedSignal<TResult>();
            derived.Track(source.Subscribe(value => derived.Fire(selector(value))));
            return derived;
        }
    }

    public sealed class DerivedSignal<T> : ISignal<T>, IDisposable
    {
        private readonly Signal<T> _inner = new Signal<T>();
        private readonly DisposeBag _upstream = new DisposeBag();

        internal DerivedSignal() { }

        public IDisposable Subscribe(Action<T> onFired) => _inner.Subscribe(onFired);

        internal void Fire(T value) => _inner.Fire(value);

        internal void Track(IDisposable subscription) => _upstream.Add(subscription);

        public void Dispose() => _upstream.Dispose();
    }
}
