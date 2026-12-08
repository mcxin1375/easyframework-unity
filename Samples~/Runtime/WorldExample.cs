using UnityEngine;

namespace EasyFramework.Samples.Modules
{
    public struct PositionComponent
    {
        public float X;
    }

    public struct VelocityComponent
    {
        public float X;
    }

    public sealed class MovementSystem : FSystem
    {
        protected override void OnUpdate()
        {
            float deltaTime = Time.deltaTime;
            foreach (var item in World.EntityManager.Query<PositionComponent, VelocityComponent>())
            {
                ref var position = ref item.Component1;
                ref var velocity = ref item.Component2;
                position.X += velocity.X * deltaTime;
            }
        }
    }

    public static class WorldExample
    {
        // 项目按需创建并持有 World；框架不会自动创建或更新它。
        public static FWorld Create()
        {
            var world = new FWorld(entityCapacity: 128);
            var entities = world.EntityManager;
            entities.ReserveComponents<PositionComponent>(128);
            entities.ReserveComponents<VelocityComponent>(128);
            world.CreateSystem<MovementSystem>();

            var entity = entities.Create();
            entities.AddComponent(entity, new PositionComponent { X = 0 });
            entities.AddComponent(entity, new VelocityComponent { X = 5 });
            return world;
        }

        public static void Update(FWorld world) => world.Update();
        public static void Destroy(FWorld world) => world.Destroy();
    }
}
