namespace EasyFramework
{
    public abstract class FSystem
    {
        protected FWorld World { get; private set; }

        internal void Create(FWorld world)
        {
            World = world;
            OnCreate();
        }

        internal void Update() => OnUpdate();
        internal void Destroy() => OnDestroy();

        protected virtual void OnCreate() { }
        protected virtual void OnUpdate() { }
        protected virtual void OnDestroy() { }
    }
}
