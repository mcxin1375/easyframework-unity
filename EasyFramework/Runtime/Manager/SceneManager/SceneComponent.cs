/*----------------------------------------------------------------
// author:Cookie(mcx)
// date:2023/12/5
// describe:
//----------------------------------------------------------------*/

namespace EasyFramework
{
    public abstract class SceneComponent : ISceneComponent
    {
        public IScene Scene { get; private set; }

        void ISceneComponent.Register(IScene scene) => Scene = scene;
        void ISceneComponent.OnCreate() => OnCreate();
        ETask ISceneComponent.OnEnterAsync() => OnEnterAsync();
        ETask ISceneComponent.OnAfterEnterAsync() => OnAfterEnterAsync();
        ETask ISceneComponent.OnExitAsync() => OnExitAsync();
        void ISceneComponent.OnAddListeners() => OnAddListeners();
        void ISceneComponent.OnRemoveListeners() => OnRemoveListeners();
        void ISceneComponent.OnUpdate() => OnUpdate();
        void ISceneComponent.OnLateUpdate() => OnLateUpdate();
        void ISceneComponent.OnDestroy() => OnDestroy();
        void ISceneComponent.OnSetActive(bool isActive) => OnSetActive(isActive);
        protected virtual void OnCreate() { }
        protected virtual ETask OnEnterAsync() => ETask.CompletedTask;
        protected virtual ETask OnAfterEnterAsync() => ETask.CompletedTask;
        protected virtual ETask OnExitAsync() => ETask.CompletedTask;
        protected virtual void OnSetActive(bool isActive) { }
        protected virtual void OnAddListeners() { }
        protected virtual void OnRemoveListeners() { }
        protected virtual void OnUpdate() { }
        protected virtual void OnLateUpdate() { }
        protected virtual void OnDestroy() { }
    }
}
