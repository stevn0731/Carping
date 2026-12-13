using System.Collections.Generic;

namespace NatureGame
{
    public class MinHeap<T>
    {
        readonly List<(T item, float priority)> items = new();

        public int Count => items.Count;

        public void Clear() => items.Clear();

        public void Push(T item, float priority)
        {
            items.Add((item, priority));
            int i = items.Count - 1;

            while (i > 0)
            {
                int parent = (i - 1) / 2;
                if (items[parent].priority <= items[i].priority) break;
                (items[parent], items[i]) = (items[i], items[parent]);
                i = parent;
            }
        }

        public T Pop()
        {
            T top = items[0].item;
            int last = items.Count - 1;
            items[0] = items[last];
            items.RemoveAt(last);

            int i = 0;
            while (true)
            {
                int left = i * 2 + 1;
                int right = left + 1;
                int smallest = i;

                if (left < items.Count && items[left].priority < items[smallest].priority) smallest = left;
                if (right < items.Count && items[right].priority < items[smallest].priority) smallest = right;
                if (smallest == i) break;

                (items[smallest], items[i]) = (items[i], items[smallest]);
                i = smallest;
            }
            return top;
        }
    }
}
