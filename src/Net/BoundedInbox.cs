using System;
using System.Collections.Generic;

namespace RDR2Coop.Net
{
    /// <summary>A queue with a fixed size: a full one drops its oldest item instead of growing. Safe across
    /// threads (the receiver pushes, the tick pops).</summary>
    public sealed class BoundedInbox<T>
    {
        readonly object _lock = new object();
        readonly Queue<T> _items;
        readonly int _capacity;
        long _dropped;

        public BoundedInbox(int capacity)
        {
            _capacity = capacity;
            _items = new Queue<T>(capacity);
        }

        public int Count { get { lock (_lock) return _items.Count; } }
        public long Dropped { get { lock (_lock) return _dropped; } }

        public void Push(T item)
        {
            lock (_lock)
            {
                if (_items.Count >= _capacity)
                {
                    _items.Dequeue();
                    _dropped++;
                }
                _items.Enqueue(item);
            }
        }

        public bool TryPop(out T item)
        {
            lock (_lock)
            {
                if (_items.Count == 0) { item = default(T); return false; }
                item = _items.Dequeue();
                return true;
            }
        }

        /// <summary>Handles at most <paramref name="max"/> items; the rest wait for the next caller.</summary>
        public int Drain(Action<T> handle, int max)
        {
            int n = 0;
            while (n < max && TryPop(out var item)) { handle(item); n++; }
            return n;
        }
    }
}
