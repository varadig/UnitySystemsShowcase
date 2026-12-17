using System;
using System.Collections;
using System.Collections.Generic;

namespace Showcase.UI
{
    /// <summary>
    /// Ordered stack, bottom to top. With <c>protectRoot</c> the first pushed item is the root and
    /// can never be popped or replaced (the HUD screen). Pushing an item that is already in the
    /// stack brings it to the top instead of adding a second copy.
    /// </summary>
    public sealed class UiStack<T> : IReadOnlyList<T> where T : class
    {
        private readonly List<T> _items = new List<T>();
        private readonly bool _protectRoot;

        public UiStack(bool protectRoot) => _protectRoot = protectRoot;

        public int Count => _items.Count;
        public T this[int index] => _items[index];
        public T Top => _items.Count > 0 ? _items[_items.Count - 1] : null;
        public T Root => _protectRoot && _items.Count > 0 ? _items[0] : null;
        public void Clear() => _items.Clear();

        public bool Contains(T item) => _items.Contains(item);

        /// <returns>True if the item was added, false if an existing one was moved to the top.</returns>
        public bool Push(T item)
        {
            if (item == null) throw new ArgumentNullException(nameof(item));

            var index = _items.IndexOf(item);
            if (index < 0)
            {
                _items.Add(item);
                return true;
            }

            if (!IsRoot(index))
            {
                _items.RemoveAt(index);
                _items.Add(item);
            }
            return false;
        }

        /// <returns>The removed item, or null if only a protected root is left.</returns>
        public T Pop()
        {
            if (!CanRemoveAt(_items.Count - 1))
                return null;

            var item = _items[_items.Count - 1];
            _items.RemoveAt(_items.Count - 1);
            return item;
        }

        /// <summary>Removes everything except a protected root.</summary>
        /// <returns>The removed items, top first.</returns>
        public List<T> PopToRoot()
        {
            var removed = new List<T>();
            while (Pop() is T item)
                removed.Add(item);
            return removed;
        }

        /// <returns>The replaced item.</returns>
        public T Replace(T item)
        {
            if (item == null) throw new ArgumentNullException(nameof(item));
            if (!CanRemoveAt(_items.Count - 1))
                throw new InvalidOperationException("There is nothing to replace: the root cannot be replaced.");

            var replaced = Pop();
            Push(item);
            return replaced;
        }

        /// <summary>Removes an item from anywhere in the stack, except a protected root.</summary>
        public bool Remove(T item)
        {
            var index = _items.IndexOf(item);
            if (!CanRemoveAt(index))
                return false;

            _items.RemoveAt(index);
            return true;
        }

        public IEnumerator<T> GetEnumerator() => _items.GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        private bool IsRoot(int index) => _protectRoot && index == 0;

        private bool CanRemoveAt(int index) => index >= 0 && !IsRoot(index);
    }
}
