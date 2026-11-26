using System.Collections.Generic;

namespace WTFGames.Hephaestus.Grid
{
    /// <summary>Binary min-heap of cell indices keyed by an integer priority.</summary>
    internal sealed class GridPriorityQueue
    {
        private readonly List<int> _items = new List<int>();
        private readonly List<int> _priorities = new List<int>();

        public int Count => _items.Count;

        public void Clear()
        {
            _items.Clear();
            _priorities.Clear();
        }

        public void Enqueue(int item, int priority)
        {
            _items.Add(item);
            _priorities.Add(priority);

            var child = _items.Count - 1;
            while (child > 0)
            {
                var parent = (child - 1) / 2;
                if (_priorities[parent] <= _priorities[child])
                {
                    break;
                }

                Swap(parent, child);
                child = parent;
            }
        }

        public int Dequeue()
        {
            var result = _items[0];
            var last = _items.Count - 1;
            _items[0] = _items[last];
            _priorities[0] = _priorities[last];
            _items.RemoveAt(last);
            _priorities.RemoveAt(last);

            var parent = 0;
            while (true)
            {
                var left = parent * 2 + 1;
                if (left >= _items.Count)
                {
                    break;
                }

                var right = left + 1;
                var smallest = right < _items.Count && _priorities[right] < _priorities[left] ? right : left;
                if (_priorities[parent] <= _priorities[smallest])
                {
                    break;
                }

                Swap(parent, smallest);
                parent = smallest;
            }

            return result;
        }

        private void Swap(int a, int b)
        {
            (_items[a], _items[b]) = (_items[b], _items[a]);
            (_priorities[a], _priorities[b]) = (_priorities[b], _priorities[a]);
        }
    }
}
