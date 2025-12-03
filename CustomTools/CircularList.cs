using System;
using System.Collections.Generic;
using System.Linq;

namespace CustomControl
{
    public class CircularList<T> : List<T>
    {
        private int size;
        private int iteratorIndex;
        public CircularList()
        {
            this.size = -1;
        }
        public CircularList(int size) : base(size)
        {
            this.size = size;
        }

        public bool IsFull { get => size <= 0 ? false : (this.Count >= size); }

        public T Next()
        {
            if (this.Count <= 0)
            {
                throw new System.IndexOutOfRangeException();
            }

            if (iteratorIndex >= this.Count)
            {
                iteratorIndex = 0;
            }
            T t = this[iteratorIndex];
            iteratorIndex += 1;
            return t;
        }

        public new void Add(T item)
        {
            if (IsFull)
                return;

            base.Add(item);
        }

        public new void AddRange(IEnumerable<T> collection)
        {
            if (size > 0 && (this.Count + collection.Count()) > size)
                return;

            base.AddRange(collection);
        }
    }
}
