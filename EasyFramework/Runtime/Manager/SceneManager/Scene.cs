using System;

namespace EasyFramework
{
    public abstract partial class Scene<T> : IScene, ITimerObject
    {
        public event Action OnEnterEvent;
        public event Action OnExitEvent;

        private ISceneComponent[] _components = Array.Empty<ISceneComponent>();
        private bool _listenersStarted;

        public bool IsEnter => SceneManager.Instance.HasEnter(this);
        public bool IsActive => SceneManager.Instance.HasActive(this);
        /// <summary>供业务查询的活动状态。场景退出不会自动移除计时器，请在退出时主动调用 ETask.RemoveTimer。</summary>
        public virtual bool IsTimerAlive => IsEnter && IsActive;
        protected virtual bool UpdateEnabled => IsEnter && IsActive;

        void IScene.OnCreate()
        {
            _components = ReflectionUtility.FindFieldsAndProperties<ISceneComponent>(this);
            foreach (var component in _components) component.Register(this);
            OnCreate();
            foreach (var component in _components) component.OnCreate();
        }
        async ETask IScene.OnEnterAsync()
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
        async ETask IScene.OnExitAsync()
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
        void IScene.OnSetActive(bool active)
        {
            OnSetActive(active);
            foreach (var component in _components) component.OnSetActive(active);
        }
        void IScene.OnUpdate()
        {
            if (!UpdateEnabled) return;
            OnUpdate();
            foreach (var component in _components) { if (!UpdateEnabled) break; component.OnUpdate(); }
        }
        void IScene.OnLateUpdate()
        {
            if (!UpdateEnabled) return;
            OnLateUpdate();
            foreach (var component in _components) { if (!UpdateEnabled) break; component.OnLateUpdate(); }
        }
        void IScene.OnDestroy()
        {
            OnDestroy();
            foreach (var component in _components) component.OnDestroy();
            _components = Array.Empty<ISceneComponent>();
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
