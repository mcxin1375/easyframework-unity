/*----------------------------------------------------------------
// author:Cookie(mcx)
// date:2018/3/1
// describe:
//----------------------------------------------------------------*/

using System;
using System.Collections.Generic;

namespace EasyFramework
{
    public interface IObjectPoolEvent
    {
        void OnRent() { }
        void OnReturn() { }
        void OnCreate() { }
        void OnDispose() { }
    }
    
    public sealed class ObjectPool<T> : IPoolDebug where T : class, new()
    {
        private static ObjectPool<T> _shared;
        public static ObjectPool<T> Shared
        {
            get
            {
                _shared ??= new ObjectPool<T>();
                return _shared;
            }
        }
        
        public int MaxSize { get; set; } = 128;
        public Func<T> CreateFunc { get; set; }

        public int CreatedCount { get; private set; }
        public int PooledCount => _pool.Count;
        public Type ObjectType { get; } = typeof(T);

        private readonly Queue<T> _pool = new();
        private readonly object _locker = new();

        private ObjectPool()
        {
            this.AddDebug();
#if UNITY_EDITOR
            // 离开 Play 时 Unity 已销毁这些原生对象，不再对它们执行池回调。
            if (typeof(UnityEngine.Object).IsAssignableFrom(typeof(T))) F.ResetPlayState += _pool.Clear;
#endif
        }

        /// <summary>租用已重置的对象，调用者负责在结束使用后归还一次。</summary>
        public T Rent()
        {
            var item = TakeOrCreate();
            if (item is IObjectPoolEvent e) e.OnRent();
            return item;
        }

        private T TakeOrCreate()
        {
            lock (_locker)
            {
                if (_pool.Count > 0) return _pool.Dequeue();
            }
            CreatedCount++;
            var item = CreateFunc?.Invoke() ?? new T();
            if (item is IObjectPoolEvent e) e.OnCreate();
            return item;
        }

        /// <summary>归还前触发 OnReturn，已满时触发 OnDispose。归还后调用者不能继续使用该对象。</summary>
        public void Return(T item)
        {
            lock (_locker)
            {
                if (_pool.Contains(item))
                {
                    FDebug.LogError($"Object pool already contains item {item}");
                    return;
                }

                var e = item as IObjectPoolEvent;
                e?.OnReturn();
                if (_pool.Count < MaxSize) _pool.Enqueue(item);
                else e?.OnDispose();
            }
        }

        public void Clear()
        {
            lock (_locker)
            {
                foreach (var t in _pool)
                {
                    if (t is IObjectPoolEvent e) e.OnDispose();
                }
                _pool.Clear();
            }
        }
    }
}