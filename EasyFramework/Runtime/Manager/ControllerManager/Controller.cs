using System;

namespace EasyFramework
{
    public abstract partial class Controller<T> : IController, ITimerObject
    {
        public event Action OnEnterEvent;
        public event Action OnExitEvent;

        private IControllerComponent[] _components = Array.Empty<IControllerComponent>();
        private bool _listenersStarted;

        public bool IsEnter => ControllerManager.Instance.HasEnter(this);
        public bool IsActive => ControllerManager.Instance.HasActive(this);
        public virtual bool IsTimerAlive => IsEnter && IsActive;
        protected virtual bool UpdateEnabled => IsEnter && IsActive;

        void IController.OnCreate()
        {
            _components = ReflectionUtility.FindFieldsAndProperties<IControllerComponent>(this);
            foreach (var component in _components) component.Register(this);
            OnCreate();
            foreach (var component in _components) component.OnCreate();
        }
        async ETask IController.OnEnterAsync()
        {
            if (!_listenersStarted)
            {
                _listenersStarted = true;
                OnAddListeners();
                foreach (var component in _components) component.OnAddListeners();
            }
            await OnEnterAsync();
            foreach (var component in _components) await component.OnEnterAsync();

            await OnAfterEnterAsync();
            foreach (var component in _components) await component.OnAfterEnterAsync();
            OnEnterEvent?.Invoke();
        }
        async ETask IController.OnExitAsync()
        {
            if (_listenersStarted)
            {
                _listenersStarted = false;
                OnRemoveListeners();
                foreach (var component in _components) component.OnRemoveListeners();
            }
            await OnExitAsync();
            foreach (var component in _components) await component.OnExitAsync();
            OnExitEvent?.Invoke();
        }
        void IController.OnSetActive(bool active)
        {
            OnSetActive(active);
            foreach (var component in _components) component.OnSetActive(active);
        }
        void IController.OnUpdate()
        {
            if (!UpdateEnabled) return;
            OnUpdate();
            foreach (var component in _components) { if (!UpdateEnabled) break; component.OnUpdate(); }
        }
        void IController.OnLateUpdate()
        {
            if (!UpdateEnabled) return;
            OnLateUpdate();
            foreach (var component in _components) { if (!UpdateEnabled) break; component.OnLateUpdate(); }
        }
        void IController.OnDestroy()
        {
            OnDestroy();
            foreach (var component in _components) component.OnDestroy();
            _components = Array.Empty<IControllerComponent>();
        }

        protected virtual void OnCreate() { }
        protected virtual void OnAddListeners() { }
        protected virtual ETask OnEnterAsync() => ETask.CompletedTask;
        protected virtual ETask OnAfterEnterAsync() => ETask.CompletedTask;
        protected virtual void OnRemoveListeners() { }
        protected virtual ETask OnExitAsync() => ETask.CompletedTask;
        protected virtual void OnSetActive(bool active) { }
        protected virtual void OnUpdate() { }
        protected virtual void OnLateUpdate() { }
        protected virtual void OnDestroy() { }
    }
}
