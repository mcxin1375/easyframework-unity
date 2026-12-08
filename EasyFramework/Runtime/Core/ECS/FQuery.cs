namespace EasyFramework
{
    internal struct FQueryIterator
    {
        private readonly FEntity[] _entities;
        private readonly int[] _sparse1;
        private readonly int[] _sparse2;
        private readonly int[] _sparse3;
        private readonly int[] _sparse4;
        private readonly int _count;
        private readonly int _driver;
        private readonly int _componentCount;
        private int _cursor;

        internal int Index1;
        internal int Index2;
        internal int Index3;
        internal int Index4;
        internal FEntity Entity => _entities[_cursor];

        internal FQueryIterator(FComponentPool pool1, FComponentPool pool2,
            FComponentPool pool3 = null, FComponentPool pool4 = null, int componentCount = 2)
        {
            if (pool1 == null || pool2 == null ||
                (componentCount >= 3 && pool3 == null) || (componentCount >= 4 && pool4 == null))
            {
                this = default;
                return;
            }

            var smallest = pool1;
            int driver = 1;
            if (pool2.Count < smallest.Count) { smallest = pool2; driver = 2; }
            if (componentCount >= 3 && pool3.Count < smallest.Count) { smallest = pool3; driver = 3; }
            if (componentCount >= 4 && pool4.Count < smallest.Count) { smallest = pool4; driver = 4; }

            _entities = smallest.Entities;
            _sparse1 = pool1.Sparse;
            _sparse2 = pool2.Sparse;
            _sparse3 = pool3?.Sparse;
            _sparse4 = pool4?.Sparse;
            _count = smallest.Count;
            _driver = driver;
            _componentCount = componentCount;
            _cursor = -1;
            Index1 = Index2 = Index3 = Index4 = -1;
        }

        internal bool MoveNext()
        {
            while (++_cursor < _count)
            {
                int id = _entities[_cursor].Id;
                int index1 = _driver == 1 ? _cursor : Find(_sparse1, id);
                if (index1 < 0) continue;
                int index2 = _driver == 2 ? _cursor : Find(_sparse2, id);
                if (index2 < 0) continue;
                int index3 = _componentCount < 3 ? -1 : _driver == 3 ? _cursor : Find(_sparse3, id);
                if (_componentCount >= 3 && index3 < 0) continue;
                int index4 = _componentCount < 4 ? -1 : _driver == 4 ? _cursor : Find(_sparse4, id);
                if (_componentCount >= 4 && index4 < 0) continue;

                Index1 = index1;
                Index2 = index2;
                Index3 = index3;
                Index4 = index4;
                return true;
            }
            return false;
        }

        private static int Find(int[] sparse, int id) => id < sparse.Length ? sparse[id] - 1 : -1;
    }

    public readonly ref struct FQuery<T1, T2> where T1 : struct where T2 : struct
    {
        private readonly FComponentPool<T1> _pool1;
        private readonly FComponentPool<T2> _pool2;

        internal FQuery(FComponentPool<T1> pool1, FComponentPool<T2> pool2)
        {
            _pool1 = pool1;
            _pool2 = pool2;
        }

        public Enumerator GetEnumerator() => new Enumerator(_pool1, _pool2);

        public ref struct Enumerator
        {
            private readonly FComponentPool<T1> _pool1;
            private readonly FComponentPool<T2> _pool2;
            private FQueryIterator _iterator;

            internal Enumerator(FComponentPool<T1> pool1, FComponentPool<T2> pool2)
            {
                _pool1 = pool1;
                _pool2 = pool2;
                _iterator = new FQueryIterator(pool1, pool2, null, null, 2);
            }

            public Item Current => new Item(_iterator.Entity, _pool1.Data, _iterator.Index1, _pool2.Data, _iterator.Index2);
            public bool MoveNext() => _iterator.MoveNext();
        }

        public readonly ref struct Item
        {
            private readonly T1[] _data1;
            private readonly int _index1;
            private readonly T2[] _data2;
            private readonly int _index2;
            public readonly FEntity Entity;

            internal Item(FEntity entity, T1[] data1, int index1, T2[] data2, int index2)
            {
                Entity = entity;
                _data1 = data1;
                _index1 = index1;
                _data2 = data2;
                _index2 = index2;
            }

            public ref T1 Component1 => ref _data1[_index1];
            public ref T2 Component2 => ref _data2[_index2];
        }
    }

    public readonly ref struct FQuery<T1, T2, T3> where T1 : struct where T2 : struct where T3 : struct
    {
        private readonly FComponentPool<T1> _pool1;
        private readonly FComponentPool<T2> _pool2;
        private readonly FComponentPool<T3> _pool3;

        internal FQuery(FComponentPool<T1> pool1, FComponentPool<T2> pool2, FComponentPool<T3> pool3)
        {
            _pool1 = pool1;
            _pool2 = pool2;
            _pool3 = pool3;
        }

        public Enumerator GetEnumerator() => new Enumerator(_pool1, _pool2, _pool3);

        public ref struct Enumerator
        {
            private readonly FComponentPool<T1> _pool1;
            private readonly FComponentPool<T2> _pool2;
            private readonly FComponentPool<T3> _pool3;
            private FQueryIterator _iterator;

            internal Enumerator(FComponentPool<T1> pool1, FComponentPool<T2> pool2, FComponentPool<T3> pool3)
            {
                _pool1 = pool1;
                _pool2 = pool2;
                _pool3 = pool3;
                _iterator = new FQueryIterator(pool1, pool2, pool3, null, 3);
            }

            public Item Current => new Item(_iterator.Entity, _pool1.Data, _iterator.Index1, _pool2.Data, _iterator.Index2, _pool3.Data, _iterator.Index3);
            public bool MoveNext() => _iterator.MoveNext();
        }

        public readonly ref struct Item
        {
            private readonly T1[] _data1;
            private readonly int _index1;
            private readonly T2[] _data2;
            private readonly int _index2;
            private readonly T3[] _data3;
            private readonly int _index3;
            public readonly FEntity Entity;

            internal Item(FEntity entity, T1[] data1, int index1, T2[] data2, int index2, T3[] data3, int index3)
            {
                Entity = entity;
                _data1 = data1;
                _index1 = index1;
                _data2 = data2;
                _index2 = index2;
                _data3 = data3;
                _index3 = index3;
            }

            public ref T1 Component1 => ref _data1[_index1];
            public ref T2 Component2 => ref _data2[_index2];
            public ref T3 Component3 => ref _data3[_index3];
        }
    }

    public readonly ref struct FQuery<T1, T2, T3, T4> where T1 : struct where T2 : struct where T3 : struct where T4 : struct
    {
        private readonly FComponentPool<T1> _pool1;
        private readonly FComponentPool<T2> _pool2;
        private readonly FComponentPool<T3> _pool3;
        private readonly FComponentPool<T4> _pool4;

        internal FQuery(FComponentPool<T1> pool1, FComponentPool<T2> pool2, FComponentPool<T3> pool3, FComponentPool<T4> pool4)
        {
            _pool1 = pool1;
            _pool2 = pool2;
            _pool3 = pool3;
            _pool4 = pool4;
        }

        public Enumerator GetEnumerator() => new Enumerator(_pool1, _pool2, _pool3, _pool4);

        public ref struct Enumerator
        {
            private readonly FComponentPool<T1> _pool1;
            private readonly FComponentPool<T2> _pool2;
            private readonly FComponentPool<T3> _pool3;
            private readonly FComponentPool<T4> _pool4;
            private FQueryIterator _iterator;

            internal Enumerator(FComponentPool<T1> pool1, FComponentPool<T2> pool2, FComponentPool<T3> pool3, FComponentPool<T4> pool4)
            {
                _pool1 = pool1;
                _pool2 = pool2;
                _pool3 = pool3;
                _pool4 = pool4;
                _iterator = new FQueryIterator(pool1, pool2, pool3, pool4, 4);
            }

            public Item Current => new Item(_iterator.Entity, _pool1.Data, _iterator.Index1, _pool2.Data, _iterator.Index2, _pool3.Data, _iterator.Index3, _pool4.Data, _iterator.Index4);
            public bool MoveNext() => _iterator.MoveNext();
        }

        public readonly ref struct Item
        {
            private readonly T1[] _data1;
            private readonly int _index1;
            private readonly T2[] _data2;
            private readonly int _index2;
            private readonly T3[] _data3;
            private readonly int _index3;
            private readonly T4[] _data4;
            private readonly int _index4;
            public readonly FEntity Entity;

            internal Item(FEntity entity, T1[] data1, int index1, T2[] data2, int index2, T3[] data3, int index3, T4[] data4, int index4)
            {
                Entity = entity;
                _data1 = data1;
                _index1 = index1;
                _data2 = data2;
                _index2 = index2;
                _data3 = data3;
                _index3 = index3;
                _data4 = data4;
                _index4 = index4;
            }

            public ref T1 Component1 => ref _data1[_index1];
            public ref T2 Component2 => ref _data2[_index2];
            public ref T3 Component3 => ref _data3[_index3];
            public ref T4 Component4 => ref _data4[_index4];
        }
    }
}
