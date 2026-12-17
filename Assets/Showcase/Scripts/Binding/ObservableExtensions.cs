using System;

namespace Showcase.Binding
{
    public static class ObservableExtensions
    {
        /// <summary>
        /// Derives a read-only observable from <paramref name="source"/>. The derived value is
        /// recomputed eagerly on every source change; dispose it to detach from the source.
        /// </summary>
        public static DerivedObservable<TResult> Select<TSource, TResult>(
            this IReadOnlyObservable<TSource> source, Func<TSource, TResult> selector)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            if (selector == null) throw new ArgumentNullException(nameof(selector));

            var derived = new DerivedObservable<TResult>(selector(source.Value));
            derived.Track(source.Subscribe(value => derived.Set(selector(value)), invokeImmediately: false));
            return derived;
        }

        /// <summary>Combines two observables into one derived value (e.g. "can afford" = coins >= cost).</summary>
        public static DerivedObservable<TResult> CombineWith<TA, TB, TResult>(
            this IReadOnlyObservable<TA> a, IReadOnlyObservable<TB> b, Func<TA, TB, TResult> combiner)
        {
            if (a == null) throw new ArgumentNullException(nameof(a));
            if (b == null) throw new ArgumentNullException(nameof(b));
            if (combiner == null) throw new ArgumentNullException(nameof(combiner));

            var derived = new DerivedObservable<TResult>(combiner(a.Value, b.Value));
            derived.Track(a.Subscribe(value => derived.Set(combiner(value, b.Value)), invokeImmediately: false));
            derived.Track(b.Subscribe(value => derived.Set(combiner(a.Value, value)), invokeImmediately: false));
            return derived;
        }
    }
}
