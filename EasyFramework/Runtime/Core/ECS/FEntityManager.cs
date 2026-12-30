using System;
using System.Collections.Generic;

namespace EasyFramework
{
    public sealed class FEntityManager
    {
        private readonly int _worldId;
        private readonly Dictionary<Type, FComponentPool> _pools = new();
        private uint[] _versions;
        private bool[] _aliveEntities;
        private int[] _freeIds;
        private int _nextId;
        private int _freeCount;
        private bool _alive = true;

        internal FEntityManager(int worldId, int capacity)
        {
            _worldId = worldId;
            _versions = new uint[capacity];
            _aliveEntities = new bool[capacity];
            _freeIds = new int[capacity];
        }

        public FEntity Create()
        {
            if (!_alive) throw new InvalidOperationException("The world has been destroyed.");
            int id;
            if (_freeCount > 0)
            {
                id = _freeIds[--_freeCount];
            }
            else
            {
                id = _nextId++;
                if (id == _versions.Length)
                {
                    int capacity = Math.Max(id + 1, _versions.Length * 2);
                    Array.Resize(ref _versions, capacity);
                    Array.Resize(ref _aliveEntities, capacity);
                    Array.Resize(ref _freeIds, capacity);
                }
                _versions[id] = 1;
            }

            _aliveEntities[id] = true;
            return new FEntity(_worldId, id, _versions[id]);
        }

        public bool Destroy(FEntity entity)
        {
            if (!IsAlive(entity)) return false;
            foreach (var pool in _pools.Values) pool.Remove(entity.Id);
            _aliveEntities[entity.Id] = false;
            _versions[entity.Id]++;
            _freeIds[_freeCount++] = entity.Id;
            return true;
        }

        public bool IsAlive(FEntity entity) =>
            _alive && entity.WorldId == _worldId && (uint)entity.Id < (uint)_nextId &&
            _aliveEntities[entity.Id] && _versions[entity.Id] == entity.Version;

        public void ReserveComponents<T>(int capacity) where T : struct
        {
            if (!_alive) throw new InvalidOperationException("The world has been destroyed.");
            if (capacity < 0) throw new ArgumentOutOfRangeException(nameof(capacity));
            GetOrCreatePool<T>().Reserve(capacity, _versions.Length);
        }

        public void AddComponent<T>(FEntity entity, T value) where T : struct
        {
            Validate(entity);
            var pool = GetOrCreatePool<T>();
            if (pool.IndexOf(entity.Id) >= 0)
                throw new InvalidOperationException("The entity already has this component.");
            pool.Add(entity, value);
        }

        /// <summary>返回组件引用，只在所属池没有扩容或结构变化时有效。</summary>
        public ref T GetComponent<T>(FEntity entity) where T : struct
        {
            Validate(entity);
            var pool = GetPool<T>();
            int index = pool?.IndexOf(entity.Id) ?? -1;
            if (index < 0) throw new InvalidOperationException("The entity does not have this component.");
            return ref pool.Data[index];
        }

        public bool HasComponent<T>(FEntity entity) where T : struct =>
            IsAlive(entity) && (GetPool<T>()?.IndexOf(entity.Id) ?? -1) >= 0;

        public bool RemoveComponent<T>(FEntity entity) where T : struct
        {
            Validate(entity);
            var pool = GetPool<T>();
            return pool != null && pool.Remove(entity.Id);
        }

        /// <summary>借用连续组件数据。遍历期间不要增删组件或销毁实体。</summary>
        public Span<T> GetComponents<T>() where T : struct
        {
            var pool = GetPool<T>();
            return pool == null ? Span<T>.Empty : new Span<T>(pool.Data, 0, pool.Count);
        }

        /// <summary>与同类型组件一一对应。增删组件或销毁实体后需要重新获取。</summary>
        public ReadOnlySpan<FEntity> GetEntities<T>() where T : struct
        {
            var pool = GetPool<T>();
            return pool == null ? ReadOnlySpan<FEntity>.Empty : new ReadOnlySpan<FEntity>(pool.Entities, 0, pool.Count);
        }

        /// <summary>以最小组件池驱动遍历。记录增删请求，在遍历结束后执行。</summary>
        public FQuery<T1, T2> Query<T1, T2>() where T1 : struct where T2 : struct =>
            new(GetPool<T1>(), GetPool<T2>());

        /// <summary>只遍历具备全部组件的实体。遍历结束后再增删组件或销毁实体。</summary>
        public FQuery<T1, T2, T3> Query<T1, T2, T3>()
            where T1 : struct where T2 : struct where T3 : struct =>
            new(GetPool<T1>(), GetPool<T2>(), GetPool<T3>());

        /// <summary>只遍历具备全部组件的实体。遍历结束后再增删组件或销毁实体。</summary>
        public FQuery<T1, T2, T3, T4> Query<T1, T2, T3, T4>()
            where T1 : struct where T2 : struct where T3 : struct where T4 : struct =>
            new(GetPool<T1>(), GetPool<T2>(), GetPool<T3>(), GetPool<T4>());

        internal void DestroyWorld()
        {
            _alive = false;
            _pools.Clear();
            _versions = Array.Empty<uint>();
            _aliveEntities = Array.Empty<bool>();
            _freeIds = Array.Empty<int>();
        }

        private void Validate(FEntity entity)
        {
            if (!IsAlive(entity)) throw new InvalidOperationException("The entity is not alive in this world.");
        }

        private FComponentPool<T> GetPool<T>() where T : struct =>
            _pools.TryGetValue(typeof(T), out var pool) ? (FComponentPool<T>)pool : null;

        private FComponentPool<T> GetOrCreatePool<T>() where T : struct
        {
            var pool = GetPool<T>();
            if (pool != null) return pool;
            pool = new FComponentPool<T>(_versions.Length);
            _pools.Add(typeof(T), pool);
            return pool;
        }
    }
}
