/*----------------------------------------------------------------
// author:Cookie(mcx)
// date:2023/12/5
// describe:
//----------------------------------------------------------------*/

namespace EasyFramework
{
    public abstract class ControllerComponent : IControllerComponent
    {
        public IController Controller { get; private set; }
        
        void IControllerComponent.Register(IController controller) => Controller = controller;
        void IControllerComponent.OnCreate() => OnCreate();
        ETask IControllerComponent.OnEnterAsync() => OnEnterAsync();
        ETask IControllerComponent.OnAfterEnterAsync() => OnAfterEnterAsync();
        ETask IControllerComponent.OnExitAsync() => OnExitAsync();
        void IControllerComponent.OnAddListeners() => OnAddListeners();
        void IControllerComponent.OnRemoveListeners() => OnRemoveListeners();
        void IControllerComponent.OnUpdate() => OnUpdate();
        void IControllerComponent.OnLateUpdate() => OnLateUpdate();
        void IControllerComponent.OnDestroy() => OnDestroy();
        void IControllerComponent.OnSetActive(bool isActive) => OnSetActive(isActive);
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
