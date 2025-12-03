namespace CustomControl
{
    public class CircularArray<T>
    {
        private T[] array;
        private int size;
        private int writeIndex = 0;
        private int readIndex = 0;

        public CircularArray(int size = 8)
        {
            this.size = size;
            array = new T[size];
        }

        public T this[int index]
        {
            get
            {
                if (index < Count)
                    return array[index];
                throw new System.ArgumentOutOfRangeException();
            }
            //set
            //{
            //    if (index < size)
            //        array[index] = value;
            //}
        }

        public bool IsFull { get => this.Count >= size; }
        public int Count { get; private set; }

        public T Next()
        {
            if (this.Count <= 0)
            {
                throw new System.IndexOutOfRangeException();
            }

            T t = this[readIndex];
            readIndex += 1;
            if (readIndex >= this.Count)
            {
                readIndex = 0;
            }

            return t;
        }

        public void Add(T item)
        {
            if (IsFull)
                return;

            array[writeIndex] = item;
            writeIndex += 1;
            this.Count += 1;
        }

        public void Clear()
        {
            Count = 0;
            writeIndex = 0;
            readIndex = 0;
        }

        public bool Contains(T t)
        {
            if (this.Count <= 0)
            {
                return false;
            }

            for (int i = 0; i < Count; i++)
            {
                if (array[i]?.GetHashCode() == t?.GetHashCode())
                    return true;
            }

            return false;
        }
    }
}
