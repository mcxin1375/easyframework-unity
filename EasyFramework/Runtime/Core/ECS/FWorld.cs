using System;
using System.Collections.Generic;

namespace EasyFramework
{
    public sealed class FWorld
    {
        private static int _nextWorldId;
        private readonly List<FSystem> _systems = new();

        public readonly FEntityManager EntityManager;
        public bool Alive { get; private set; } = true;

        public FWorld(int entityCapacity = 128)
        {
            if (entityCapacity < 0) throw new ArgumentOutOfRangeException(nameof(entityCapacity));
            EntityManager = new FEntityManager(++_nextWorldId, entityCapacity);
        }

        public T CreateSystem<T>() where T : FSystem, new()
        {
            if (!Alive) return null;
            foreach (var system in _systems)
                if (system.GetType() == typeof(T)) return (T)system;

            var created = new T();
            try { created.Create(this); }
            catch (Exception exception)
            {
                FDebug.LogException(exception);
                return null;
            }

            _systems.Add(created);
            return created;
        }

        public void Update()
        {
            if (!Alive) return;
            for (int i = 0; i < _systems.Count; i++) _systems[i].Update();
        }

        public void Destroy()
        {
            if (!Alive) return;
            Alive = false;
            foreach (var system in _systems)
            {
                try { system.Destroy(); }
                catch (Exception exception) { FDebug.LogException(exception); }
            }
            _systems.Clear();
            EntityManager.DestroyWorld();
        }
    }
}
