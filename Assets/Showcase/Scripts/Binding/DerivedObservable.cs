using System;

namespace Showcase.Binding
{
    /// <summary>
    /// Read-only observable computed from other observables. Owns its upstream subscriptions,
    /// so disposing it stops recomputation and lets the sources be garbage collected.
    /// </summary>
    public sealed class DerivedObservable<T> : IReadOnlyObservable<T>, IDisposable
    {
        private readonly Observable<T> _inner;
        private readonly DisposeBag _upstream = new DisposeBag();

        internal DerivedObservable(T initialValue) => _inner = new Observable<T>(initialValue);

        public T Value => _inner.Value;

        public IDisposable Subscribe(Action<T> onChanged, bool invokeImmediately = true) =>
            _inner.Subscribe(onChanged, invokeImmediately);

        internal void Set(T value) => _inner.Value = value;

        internal void Track(IDisposable upstreamSubscription) => _upstream.Add(upstreamSubscription);

        public void Dispose() => _upstream.Dispose();
    }
}
