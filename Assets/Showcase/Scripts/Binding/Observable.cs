using System;
using System.Collections.Generic;

namespace Showcase.Binding
{
    /// <summary>
    /// Mutable observable value. Setting an equal value is a no-op, which keeps UI rebuilds
    /// and derived recalculations to a minimum.
    /// </summary>
    public sealed class Observable<T> : IReadOnlyObservable<T>
    {
        private readonly IEqualityComparer<T> _comparer;
        private readonly List<Action<T>> _subscribers = new List<Action<T>>();
        private T _value;

        public Observable(T initialValue = default, IEqualityComparer<T> comparer = null)
        {
            _value = initialValue;
            _comparer = comparer ?? EqualityComparer<T>.Default;
        }

        public T Value
        {
            get => _value;
            set
            {
                if (_comparer.Equals(_value, value))
                    return;

                _value = value;
                Notify();
            }
        }

        public int SubscriberCount => _subscribers.Count;

        public IDisposable Subscribe(Action<T> onChanged, bool invokeImmediately = true)
        {
            if (onChanged == null)
                throw new ArgumentNullException(nameof(onChanged));

            _subscribers.Add(onChanged);
            if (invokeImmediately)
                onChanged(_value);

            return new Subscription(() => _subscribers.Remove(onChanged));
        }

        /// <summary>Re-sends the current value, e.g. after mutating a reference-type value in place.</summary>
        public void ForceNotify() => Notify();

        private void Notify()
        {
            // Snapshot: a subscriber may unsubscribe (or subscribe) while we are iterating.
            var snapshot = _subscribers.ToArray();
            foreach (var subscriber in snapshot)
                subscriber(_value);
        }

        public override string ToString() => $"Observable({_value})";
    }
}
