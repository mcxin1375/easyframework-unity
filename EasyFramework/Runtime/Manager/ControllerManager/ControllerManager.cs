using System;
using System.Collections.Generic;

namespace EasyFramework
{
    internal class ControllerManager : Singleton<ControllerManager>, IControllerManager, IFrameworkTick
    {
        private readonly Dictionary<Type, IController> _controllers = new();
        private readonly List<IController> _enterList = new();
        private readonly List<IController> _updateList = new();
        private bool _operating;
        private bool _refresh;

        public IController TopController => _enterList.Count > 0 ? _enterList[^1] : null;
        public IReadOnlyList<IController> EnterList => _enterList;
        internal bool HasEnter(IController controller) => _enterList.Contains(controller);
        internal bool HasActive(IController controller) => controller != null && ReferenceEquals(TopController, controller);
        public bool HasEnter<T>() where T : class, IController, new() => HasEnter(GetController<T>());
        public bool HasActive<T>() where T : class, IController, new() => HasActive(GetController<T>());
        public T GetController<T>() where T : class, IController => _controllers.TryGetValue(typeof(T), out var controller) ? controller as T : null;

        protected override void OnCreate() => FBehaviour.Instance.Add(this);
        protected override void OnDestroy() => FBehaviour.Instance?.Remove(this);

        internal T GetOrCreateController<T>() where T : class, IController, new()
        {
            var type = typeof(T);
            if (_controllers.TryGetValue(type, out var existing)) return (T)existing;

            try
            {
                var controller = new T();
                _controllers.Add(type, controller);
                controller.OnCreate();
                return controller;
            }
            catch { _controllers.Remove(type); throw; }
        }

        public ETask<T> EnterAsync<T>() where T : class, IController, new() => EnterAsync(GetOrCreateController<T>());

        public ETask<T> EnterAsync<T, T1>(in T1 p1) where T : class, IController, ITParams<T1>, new() => EnterAsync<T, T1>(GetOrCreateController<T>(), in p1);

        public ETask<T> EnterAsync<T, T1, T2>(in T1 p1, in T2 p2) where T : class, IController, ITParams<T1, T2>, new()
            => EnterAsync<T, T1, T2>(GetOrCreateController<T>(), in p1, in p2);

        public ETask<T> EnterAsync<T, T1, T2, T3>(in T1 p1, in T2 p2, in T3 p3) where T : class, IController, ITParams<T1, T2, T3>, new()
            => EnterAsync<T, T1, T2, T3>(GetOrCreateController<T>(), in p1, in p2, in p3);

        internal ETask<T> EnterAsync<T>(T t) where T : class, IController
        {
            if (t == null) throw new ArgumentNullException(nameof(t));
            if (_operating) throw new InvalidOperationException("ControllerManager is already processing a lifecycle operation.");
            if (t is ITParams parameters) parameters.SetParamsDefault();
            return EnterCore(t);
        }

        internal ETask<T> EnterAsync<T, T1>(T t, in T1 p1) where T : class, IController, ITParams<T1>
        {
            if (t == null) throw new ArgumentNullException(nameof(t));
            if (_operating) throw new InvalidOperationException("ControllerManager is already processing a lifecycle operation.");
            t.SetParams(in p1);
            return EnterCore(t);
        }

        internal ETask<T> EnterAsync<T, T1, T2>(T t, in T1 p1, in T2 p2) where T : class, IController, ITParams<T1, T2>
        {
            if (t == null) throw new ArgumentNullException(nameof(t));
            if (_operating) throw new InvalidOperationException("ControllerManager is already processing a lifecycle operation.");
            t.SetParams(in p1, in p2);
            return EnterCore(t);
        }

        internal ETask<T> EnterAsync<T, T1, T2, T3>(T t, in T1 p1, in T2 p2, in T3 p3) where T : class, IController, ITParams<T1, T2, T3>
        {
            if (t == null) throw new ArgumentNullException(nameof(t));
            if (_operating) throw new InvalidOperationException("ControllerManager is already processing a lifecycle operation.");
            t.SetParams(in p1, in p2, in p3);
            return EnterCore(t);
        }

        private async ETask<T> EnterCore<T>(T controller) where T : class, IController
        {
            if (_operating) throw new InvalidOperationException("ControllerManager is already processing a lifecycle operation.");
            _operating = true;
            try
            {
                var previous = TopController;
                _enterList.Remove(controller);
                _enterList.Add(controller);
                InvalidateFrame(controller);
                RefreshActive(previous);

                await controller.OnEnterAsync();
            }
            catch (Exception ex) { FDebug.LogException(ex); }
            finally { _operating = false; }
            return controller;
        }

        public ETask ExitAsync<T>() where T : class, IController => ExitAsync(GetController<T>());

        internal async ETask ExitAsync(IController controller)
        {
            if (_operating) throw new InvalidOperationException("ControllerManager is already processing a lifecycle operation.");
            if (!_enterList.Contains(controller)) return;
            
            _operating = true;
            try
            {
                var previous = TopController;
                _enterList.Remove(controller);
                InvalidateFrame(controller);
                RefreshActive(previous);

                await controller.OnExitAsync();
            }
            catch (Exception ex) { FDebug.LogException(ex); }
            finally { _operating = false; }
        }

        public async ETask ExitAllAsync()
        {
            if (_operating) FDebug.LogWarning("ControllerManager is already processing a lifecycle operation.");
            while (_enterList.Count > 0)
            {
                try
                {
                    await ExitAsync(_enterList[^1]);
                }
                catch (Exception ex) { FDebug.LogException(ex); }
            }
        }

        internal void Destroy<T>() where T : class, IController => Destroy(GetController<T>());

        internal void Destroy(IController controller)
        {
            if (controller == null) return;
            var previous = TopController;
            if (_enterList.Remove(controller))
            {
                InvalidateFrame(controller);
                RefreshActive(previous);
            }
            controller.OnDestroy();
            var type = controller.GetType();
            if (_controllers.TryGetValue(type, out var current) && ReferenceEquals(current, controller)) _controllers.Remove(type);
        }

        private void RefreshActive(IController previous)
        {
            var next = TopController;
            if (ReferenceEquals(next, previous)) return;
            previous?.OnSetActive(false);
            next?.OnSetActive(true);
        }

        private void InvalidateFrame(IController controller)
        {
            _refresh = true;
            for (int i = 0; i < _updateList.Count; i++) if (ReferenceEquals(_updateList[i], controller)) _updateList[i] = null;
        }

        void IFrameworkTick.OnUpdate()
        {
            if (_refresh)
            {
                _refresh = false;
                _updateList.Clear();
                _updateList.AddRange(_enterList);
            }
            DispatchFrame(false);
        }

        void IFrameworkTick.OnLateUpdate() => DispatchFrame(true);
        void IFrameworkTick.OnDestroy() => OnDestroy();

        private void DispatchFrame(bool late)
        {
            for (int i = 0; i < _updateList.Count; i++)
            {
                try
                {
                    var controller = _updateList[i];
                    if (controller == null) continue;
                    if (late) controller.OnLateUpdate();
                    else controller.OnUpdate();
                }
                catch (Exception error) { FDebug.LogException(error); }
            }
        }
    }
}
