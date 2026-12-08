using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace EasyFramework.Tests
{
    public class ECSTests
    {
        private struct Position { public int Value; }
        private struct Velocity { public int Value; }
        private struct Health { public int Value; }
        private struct Damage { public int Value; }

        private static readonly List<string> Calls = new();
        private static FEntity _systemEntity;

        public sealed class FirstSystem : FSystem
        {
            protected override void OnCreate() => Calls.Add("first-create");
            protected override void OnUpdate()
            {
                World.EntityManager.GetComponent<Position>(_systemEntity).Value++;
                Calls.Add("first-update");
            }
            protected override void OnDestroy()
            {
                Calls.Add(World.EntityManager.GetComponent<Position>(_systemEntity).Value.ToString());
            }
        }

        public sealed class SecondSystem : FSystem
        {
            protected override void OnCreate() => Calls.Add("second-create");
            protected override void OnUpdate() => Calls.Add("second-update");
            protected override void OnDestroy() => Calls.Add("second-destroy");
        }

        [Test]
        public void EntitiesAreWorldScopedAndRecycledHandlesStayInvalid()
        {
            var world = new FWorld(0);
            var other = new FWorld(0);
            var manager = world.EntityManager;
            var first = manager.Create();
            manager.AddComponent(first, new Position { Value = 5 });

            Assert.IsFalse(manager.IsAlive(default));
            Assert.IsFalse(other.EntityManager.IsAlive(first));
            Assert.IsFalse(other.EntityManager.Destroy(first));
            Assert.Throws<InvalidOperationException>(() => other.EntityManager.AddComponent(first, new Position()));
            Assert.IsTrue(manager.Destroy(first));
            Assert.IsFalse(manager.Destroy(first));
            Assert.IsFalse(manager.IsAlive(first));
            Assert.IsFalse(manager.HasComponent<Position>(first));

            var recycled = manager.Create();
            Assert.AreNotEqual(first, recycled);
            Assert.IsTrue(manager.IsAlive(recycled));
            Assert.IsFalse(manager.HasComponent<Position>(recycled));
            Assert.Throws<InvalidOperationException>(() => manager.AddComponent(first, new Position()));
            Assert.Throws<InvalidOperationException>(() => manager.GetComponent<Position>(first));

            world.Destroy();
            other.Destroy();
            Assert.IsFalse(manager.IsAlive(recycled));
            Assert.Throws<InvalidOperationException>(() => manager.Create());
        }

        [Test]
        public void ComponentRemovalKeepsDenseDataAndEntityLookupAligned()
        {
            var world = new FWorld(1);
            var manager = world.EntityManager;
            var first = manager.Create();
            var middle = manager.Create();
            var last = manager.Create();
            manager.AddComponent(first, new Position { Value = 10 });
            manager.AddComponent(middle, new Position { Value = 20 });
            manager.AddComponent(last, new Position { Value = 30 });

            Assert.Throws<InvalidOperationException>(() => manager.AddComponent(first, new Position()));
            Assert.IsTrue(manager.RemoveComponent<Position>(middle));
            Assert.IsFalse(manager.RemoveComponent<Position>(middle));
            var data = manager.GetComponents<Position>();
            var owners = manager.GetEntities<Position>();
            Assert.AreEqual(2, data.Length);
            Assert.AreEqual(data.Length, owners.Length);
            Assert.AreEqual(first, owners[0]);
            Assert.AreEqual(last, owners[1]);
            Assert.AreEqual(30, data[1].Value);
            Assert.AreEqual(30, manager.GetComponent<Position>(last).Value);
            Assert.Throws<InvalidOperationException>(() => manager.GetComponent<Position>(middle));

            data[1].Value = 42;
            Assert.AreEqual(42, manager.GetComponent<Position>(last).Value);
            Assert.IsTrue(manager.Destroy(first));
            Assert.AreEqual(1, manager.GetComponents<Position>().Length);
            Assert.AreEqual(last, manager.GetEntities<Position>()[0]);
            Assert.AreEqual(42, manager.GetComponent<Position>(last).Value);
            world.Destroy();
        }

        [Test]
        public void QueriesHandleMissingPoolsSparseIdsAndWriteBothOriginalComponents()
        {
            var world = new FWorld(1);
            var manager = world.EntityManager;
            var first = manager.Create();
            manager.AddComponent(first, new Position { Value = 4 });
            var last = first;
            for (int i = 0; i < 9; i++) last = manager.Create();
            manager.AddComponent(last, new Velocity { Value = 7 });

            int matches = 0;
            foreach (var item in manager.Query<Position, Velocity>()) matches++;
            Assert.AreEqual(0, matches);
            foreach (var item in manager.Query<Position, Velocity, Health>()) matches++;
            foreach (var item in manager.Query<Position, Velocity, Health, Damage>()) matches++;
            Assert.AreEqual(0, matches);

            manager.AddComponent(last, new Position { Value = 10 });
            foreach (var item in manager.Query<Position, Velocity>())
            {
                Assert.AreEqual(last, item.Entity);
                item.Component1.Value += item.Component2.Value;
                item.Component2.Value++;
                matches++;
            }
            Assert.AreEqual(1, matches);
            Assert.AreEqual(17, manager.GetComponent<Position>(last).Value);
            Assert.AreEqual(8, manager.GetComponent<Velocity>(last).Value);

            manager.AddComponent(last, new Health { Value = 3 });
            matches = 0;
            foreach (var item in manager.Query<Position, Velocity, Health>())
            {
                Assert.AreEqual(last, item.Entity);
                ref var position = ref item.Component1;
                ref var velocity = ref item.Component2;
                ref var health = ref item.Component3;
                position.Value += velocity.Value;
                velocity.Value += health.Value;
                health.Value++;
                matches++;
            }

            Assert.AreEqual(1, matches);
            Assert.AreEqual(25, manager.GetComponent<Position>(last).Value);
            Assert.AreEqual(11, manager.GetComponent<Velocity>(last).Value);
            Assert.AreEqual(4, manager.GetComponent<Health>(last).Value);
            Assert.AreEqual(4, manager.GetComponent<Position>(first).Value);

            manager.RemoveComponent<Velocity>(last);
            matches = 0;
            foreach (var item in manager.Query<Position, Velocity>()) matches++;
            Assert.AreEqual(0, matches);
            world.Destroy();
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void FourComponentQueryWorksWithEachTypeAsSmallestPool(int smallest)
        {
            var world = new FWorld(8);
            var manager = world.EntityManager;
            var match = manager.Create();
            manager.AddComponent(match, new Position { Value = 1 });
            manager.AddComponent(match, new Velocity { Value = 2 });
            manager.AddComponent(match, new Health { Value = 3 });
            manager.AddComponent(match, new Damage { Value = 4 });
            for (int i = 0; i < 3; i++)
            {
                var entity = manager.Create();
                if (smallest != 0) manager.AddComponent(entity, new Position());
                if (smallest != 1) manager.AddComponent(entity, new Velocity());
                if (smallest != 2) manager.AddComponent(entity, new Health());
                if (smallest != 3) manager.AddComponent(entity, new Damage());
            }

            int matches = 0;
            foreach (var item in manager.Query<Position, Velocity, Health, Damage>())
            {
                Assert.AreEqual(match, item.Entity);
                item.Component1.Value += 10;
                item.Component2.Value += 20;
                item.Component3.Value += 30;
                item.Component4.Value += 40;
                matches++;
            }

            Assert.AreEqual(1, matches);
            Assert.AreEqual(11, manager.GetComponent<Position>(match).Value);
            Assert.AreEqual(22, manager.GetComponent<Velocity>(match).Value);
            Assert.AreEqual(33, manager.GetComponent<Health>(match).Value);
            Assert.AreEqual(44, manager.GetComponent<Damage>(match).Value);
            world.Destroy();
        }

        [Test]
        public void WorldIsManuallyDrivenAndDestroysSystemsBeforeTheirData()
        {
            Calls.Clear();
            var world = new FWorld();
            _systemEntity = world.EntityManager.Create();
            world.EntityManager.AddComponent(_systemEntity, new Position { Value = 5 });
            var first = world.CreateSystem<FirstSystem>();
            Assert.AreSame(first, world.CreateSystem<FirstSystem>());
            world.CreateSystem<SecondSystem>();
            CollectionAssert.AreEqual(new[] { "first-create", "second-create" }, Calls);

            world.Update();
            CollectionAssert.AreEqual(new[] { "first-create", "second-create", "first-update", "second-update" }, Calls);
            world.Destroy();
            CollectionAssert.AreEqual(new[] { "first-create", "second-create", "first-update", "second-update", "6", "second-destroy" }, Calls);
            Assert.IsFalse(world.EntityManager.IsAlive(_systemEntity));
            world.Update();
            world.Destroy();
            Assert.IsNull(world.CreateSystem<FirstSystem>());
            Assert.AreEqual(6, Calls.Count);
        }

        [Test]
        public void WarmedEntityAndQueryOperationsDoNotAllocate()
        {
            var world = new FWorld(4);
            var manager = world.EntityManager;
            manager.ReserveComponents<Position>(4);
            manager.ReserveComponents<Velocity>(4);
            manager.ReserveComponents<Health>(4);
            manager.ReserveComponents<Damage>(4);
            var entity = manager.Create();
            manager.AddComponent(entity, new Position());
            manager.AddComponent(entity, new Velocity());
            manager.AddComponent(entity, new Health());
            manager.AddComponent(entity, new Damage());

            for (int i = 0; i < 32; i++) RunHotPath(manager);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 256; i++) RunHotPath(manager);
            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

            Assert.AreEqual(0, allocated);
            world.Destroy();
        }

        [Test]
        public void SingleComponentTraversalHandlesLargeDenseSet()
        {
            const int count = 100000;
            const int rounds = 128;
            var world = new FWorld(count);
            var manager = world.EntityManager;
            manager.ReserveComponents<Position>(count);
            for (int i = 0; i < count; i++)
            {
                var entity = manager.Create();
                manager.AddComponent(entity, new Position { Value = i });
            }

            var warmup = manager.GetComponents<Position>();
            for (int i = 0; i < warmup.Length; i++) warmup[i].Value++;
            var timer = System.Diagnostics.Stopwatch.StartNew();
            for (int round = 0; round < rounds; round++)
            {
                var positions = manager.GetComponents<Position>();
                for (int i = 0; i < positions.Length; i++) positions[i].Value++;
            }
            timer.Stop();

            var result = manager.GetComponents<Position>();
            Assert.AreEqual(count, result.Length);
            Assert.AreEqual(rounds + 1, result[0].Value);
            Assert.AreEqual(count + rounds, result[count - 1].Value);
            TestContext.WriteLine($"Single component: {count} entities x {rounds} loops, {timer.Elapsed.TotalMilliseconds:F3} ms total");
            world.Destroy();
        }

        private static void RunHotPath(FEntityManager manager)
        {
            var positions = manager.GetComponents<Position>();
            for (int i = 0; i < positions.Length; i++) positions[i].Value++;
            foreach (var item in manager.Query<Position, Velocity>()) item.Component1.Value += item.Component2.Value;
            foreach (var item in manager.Query<Position, Velocity, Health>()) item.Component1.Value += item.Component3.Value;
            foreach (var item in manager.Query<Position, Velocity, Health, Damage>()) item.Component1.Value += item.Component4.Value;
            var entity = manager.Create();
            manager.AddComponent(entity, new Position());
            manager.Destroy(entity);
        }
    }
}
