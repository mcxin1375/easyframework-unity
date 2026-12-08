using System;

namespace EasyFramework
{
    internal abstract class FComponentPool
    {
        internal FEntity[] Entities = Array.Empty<FEntity>();
        internal int[] Sparse;
        internal int Count;

        protected FComponentPool(int entityCapacity)
        {
            Sparse = new int[entityCapacity];
        }

        internal int IndexOf(int entityId) =>
            entityId < Sparse.Length ? Sparse[entityId] - 1 : -1;

        internal abstract bool Remove(int entityId);
    }

    internal sealed class FComponentPool<T> : FComponentPool where T : struct
    {
        internal T[] Data = Array.Empty<T>();

        internal FComponentPool(int entityCapacity) : base(entityCapacity) { }

        internal void Reserve(int componentCapacity, int entityCapacity)
        {
            if (componentCapacity > Data.Length)
            {
                Array.Resize(ref Data, componentCapacity);
                Array.Resize(ref Entities, componentCapacity);
            }
            if (entityCapacity > Sparse.Length) Array.Resize(ref Sparse, entityCapacity);
        }

        internal void Add(FEntity entity, T value)
        {
            int entityCapacity = entity.Id + 1;
            if (entityCapacity > Sparse.Length)
                Array.Resize(ref Sparse, Math.Max(entityCapacity, Sparse.Length * 2));
            if (Count == Data.Length)
                Reserve(Math.Max(Count + 1, Data.Length * 2), Sparse.Length);

            Data[Count] = value;
            Entities[Count] = entity;
            Sparse[entity.Id] = ++Count;
        }

        internal override bool Remove(int entityId)
        {
            int index = IndexOf(entityId);
            if (index < 0) return false;

            int last = --Count;
            if (index != last)
            {
                Data[index] = Data[last];
                Entities[index] = Entities[last];
                Sparse[Entities[index].Id] = index + 1;
            }
            Data[last] = default;
            Entities[last] = default;
            Sparse[entityId] = 0;
            return true;
        }
    }
}
