using System;

namespace Showcase.Binding
{
    /// <summary>
    /// A value that notifies subscribers when it changes. Views depend on this read-only
    /// side so only the owner (model / view-model) can write.
    /// </summary>
    public interface IReadOnlyObservable<out T>
    {
        T Value { get; }

        /// <summary>
        /// Subscribes to changes. When <paramref name="invokeImmediately"/> is true the callback
        /// also receives the current value, so a freshly bound view never shows stale data.
        /// Dispose the returned handle to unsubscribe.
        /// </summary>
        IDisposable Subscribe(Action<T> onChanged, bool invokeImmediately = true);
    }
}
