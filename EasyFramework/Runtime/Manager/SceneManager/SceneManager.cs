using System;
using System.Collections.Generic;

namespace EasyFramework
{
    internal class SceneManager : Singleton<SceneManager>, ISceneManager, IFrameworkTick
    {
        private readonly Dictionary<Type, SceneState> _scenes = new();
        private readonly List<IScene> _enterList = new();
        private readonly List<IScene> _updateList = new();
        private readonly Queue<SceneState> _ready = new();
        private bool _refresh;
        private bool _pumping;
        private int _deferPump;

        public IScene ActiveScene => _enterList.Count > 0 ? _enterList[^1] : null;
        public IReadOnlyList<IScene> EnterList => _enterList;
        internal bool HasEnter(IScene scene) => _enterList.Contains(scene);
        internal bool HasActive(IScene scene) => scene != null && ReferenceEquals(ActiveScene, scene);
        public bool HasEnter<T>() where T : class, IScene, new() => HasEnter(GetScene<T>());
        public bool HasActive<T>() where T : class, IScene, new() => HasActive(GetScene<T>());
        public T GetScene<T>() where T : class, IScene => _scenes.TryGetValue(typeof(T), out var state) ? (T)state.Scene : null;

        protected override void OnCreate() => FBehaviour.Instance.Add(this);
        protected override void OnDestroy() => FBehaviour.Instance?.Remove(this);

        internal T GetOrCreateScene<T>() where T : class, IScene, new() => (T)GetOrCreateState<T>().Scene;

        private SceneState GetOrCreateState<T>() where T : class, IScene, new()
        {
            var type = typeof(T);
            if (_scenes.TryGetValue(type, out var state)) return state;
            state = new SceneState(new T());
            _scenes.Add(type, state);
            try { state.Scene.OnCreate(); }
            catch { _scenes.Remove(type); throw; }
            return state;
        }

        public ETask<T> EnterAsync<T>() where T : class, IScene, new()
        {
            var state = GetOrCreateState<T>();
            var scene = (T)state.Scene;
            var parameters = scene is ITParams target ? TParamsObject.RentDefault(target) : null;
            var request = EnterRequest<T>.Create(scene, parameters, out var token);
            var task = new ETask<T>(request, token);
            Submit(state, request);
            return task;
        }

        public ETask<T> EnterAsync<T, T1>(in T1 p1) where T : class, IScene, ITParams<T1>, new()
        {
            var state = GetOrCreateState<T>();
            var scene = (T)state.Scene;
            var parameters = TParamsObject<T1>.Rent(in p1, scene);
            var request = EnterRequest<T>.Create(scene, parameters, out var token);
            var task = new ETask<T>(request, token);
            Submit(state, request);
            return task;
        }

        public ETask<T> EnterAsync<T, T1, T2>(in T1 p1, in T2 p2) where T : class, IScene, ITParams<T1, T2>, new()
        {
            var state = GetOrCreateState<T>();
            var scene = (T)state.Scene;
            var parameters = TParamsObject<T1, T2>.Rent(in p1, in p2, scene);
            var request = EnterRequest<T>.Create(scene, parameters, out var token);
            var task = new ETask<T>(request, token);
            Submit(state, request);
            return task;
        }

        public ETask<T> EnterAsync<T, T1, T2, T3>(in T1 p1, in T2 p2, in T3 p3) where T : class, IScene, ITParams<T1, T2, T3>, new()
        {
            var state = GetOrCreateState<T>();
            var scene = (T)state.Scene;
            var parameters = TParamsObject<T1, T2, T3>.Rent(in p1, in p2, in p3, scene);
            var request = EnterRequest<T>.Create(scene, parameters, out var token);
            var task = new ETask<T>(request, token);
            Submit(state, request);
            return task;
        }

        public ETask ExitAsync<T>() where T : class, IScene =>
            _scenes.TryGetValue(typeof(T), out var state) ? Exit(state) : ETask.CompletedTask;

        private ETask Exit(SceneState state)
        {
            if (state.Current is ExitRequest exiting)
            {
                _deferPump++;
                try
                {
                    var task = exiting.AddWaiter();
                    ReplacePending(state, null, "Exit");
                    return task;
                }
                finally { _deferPump--; Drain(); }
            }
            if (state.Current == null && state.Pending == null && !HasEnter(state.Scene)) return ETask.CompletedTask;
            var request = ExitRequest.Create(out var result);
            Submit(state, request);
            return result;
        }

        public ETask ExitAllAsync()
        {
            var snapshot = new List<SceneState>(_scenes.Count);
            foreach (var scene in _enterList) snapshot.Add(_scenes[scene.GetType()]);
            foreach (var state in _scenes.Values) if (!snapshot.Contains(state)) snapshot.Add(state);
            var tasks = new ETask[snapshot.Count];
            for (int i = 0; i < snapshot.Count; i++) tasks[i] = Exit(snapshot[i]);
            return ETask.WhenAll(tasks);
        }

        private void Submit(SceneState state, IRequest request)
        {
            _deferPump++;
            try
            {
                ReplacePending(state, request, request.IsEnter ? "Enter" : "Exit");
                Schedule(state);
            }
            finally { _deferPump--; Drain(); }
        }

        private void ReplacePending(SceneState state, IRequest request, string nextName)
        {
            var previous = state.Pending;
            state.Pending = request;
            if (previous == null) return;
            FDebug.LogWarning($"Scene {state.Scene.GetType().FullName}: pending {(previous.IsEnter ? "Enter" : "Exit")} replaced by {nextName}.");
            previous.Cancel();
        }

        private void Schedule(SceneState state)
        {
            if (state.Current != null || state.Pending == null || state.Queued) return;
            state.Queued = true;
            _ready.Enqueue(state);
        }

        private void Drain()
        {
            if (_pumping || _deferPump != 0) return;
            _pumping = true;
            try
            {
                while (_ready.Count > 0)
                {
                    var state = _ready.Dequeue();
                    state.Queued = false;
                    if (state.Current != null || state.Pending == null) continue;
                    var request = state.Pending;
                    state.Pending = null;
                    state.Current = request;
                    Execute(state, request).Forget();
                }
            }
            finally { _pumping = false; }
        }

        private async EVoid Execute(SceneState state, IRequest request)
        {
            Exception parameterError = null;
            if (request.IsEnter)
            {
                try { request.SetParameters(); }
                catch (Exception error) { parameterError = error; }
            }

            if (parameterError == null)
            {
                try
                {
                    var previous = ActiveScene;
                    bool wasEntered = _enterList.Remove(state.Scene);
                    if (request.IsEnter || wasEntered)
                    {
                        if (request.IsEnter) _enterList.Add(state.Scene);
                        InvalidateFrame(state.Scene);
                        RefreshActive(previous);
                        if (request.IsEnter) await state.Scene.OnEnterAsync();
                        else await state.Scene.OnExitAsync();
                    }
                }
                catch (Exception error) { FDebug.LogException(error); }
            }

            state.Current = null;
            _deferPump++;
            try
            {
                if (parameterError == null) request.Complete();
                else request.Fail(parameterError);
                Schedule(state);
            }
            finally { _deferPump--; Drain(); }
        }

        private void RefreshActive(IScene previous)
        {
            var next = ActiveScene;
            if (ReferenceEquals(next, previous)) return;
            _deferPump++;
            try
            {
                try { previous?.OnSetActive(false); }
                catch (Exception error) { FDebug.LogException(error); }
                try { next?.OnSetActive(true); }
                catch (Exception error) { FDebug.LogException(error); }
            }
            finally { _deferPump--; Drain(); }
        }

        internal void Destroy<T>() where T : class, IScene => Destroy(GetScene<T>());

        internal void Destroy(IScene scene)
        {
            if (scene == null) return;
            var previous = ActiveScene;
            if (_enterList.Remove(scene))
            {
                InvalidateFrame(scene);
                RefreshActive(previous);
            }
            scene.OnDestroy();
            if (_scenes.TryGetValue(scene.GetType(), out var state) && ReferenceEquals(state.Scene, scene))
                _scenes.Remove(scene.GetType());
        }

        private void InvalidateFrame(IScene scene)
        {
            _refresh = true;
            for (int i = 0; i < _updateList.Count; i++) if (ReferenceEquals(_updateList[i], scene)) _updateList[i] = null;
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
                    var scene = _updateList[i];
                    if (scene == null) continue;
                    if (late) scene.OnLateUpdate();
                    else scene.OnUpdate();
                }
                catch (Exception error) { FDebug.LogException(error); }
            }
        }

        private sealed class SceneState
        {
            public readonly IScene Scene;
            public IRequest Current;
            public IRequest Pending;
            public bool Queued;
            public SceneState(IScene scene) => Scene = scene;
        }

        private interface IRequest
        {
            bool IsEnter { get; }
            void SetParameters();
            void Complete();
            void Fail(Exception error);
            void Cancel();
        }

        private sealed class EnterRequest<T> : ETask.TaskAwaiter<T>, IRequest where T : class, IScene
        {
            private T _scene;
            private ITParamsObject _parameters;
            public bool IsEnter => true;

            public static EnterRequest<T> Create(T scene, ITParamsObject parameters, out Guid token)
            {
                var request = ObjectPool<EnterRequest<T>>.Shared.Rent();
                request._scene = scene;
                request._parameters = parameters;
                request.Start(out token);
                return request;
            }

            public void SetParameters()
            {
                try { _parameters?.ApplyTo(); }
                finally { _parameters?.Return(); _parameters = null; }
            }

            public void Complete()
            {
                var scene = _scene;
                _scene = null;
                TrySetResult(scene);
            }

            public void Fail(Exception error) { _scene = null; TrySetException(error); }

            public void Cancel()
            {
                _parameters?.Return();
                _parameters = null;
                _scene = null;
                TrySetCanceled();
            }

            protected override void OnTaskResult(ETaskStatus status) => ObjectPool<EnterRequest<T>>.Shared.Return(this);
        }

        private sealed class ExitRequest : ETask.TaskAwaiter, IRequest
        {
            private ExitRequest _next;
            private ExitRequest _last;
            public bool IsEnter => false;

            public static ExitRequest Create(out ETask task)
            {
                var request = ObjectPool<ExitRequest>.Shared.Rent();
                request._last = request;
                request.Start(out var token);
                task = new ETask(request, token);
                return request;
            }

            public ETask AddWaiter()
            {
                var waiter = Create(out var task);
                _last._next = waiter;
                _last = waiter;
                return task;
            }

            public void SetParameters() { }
            public void Complete() => FinishWaiters(null, false);
            public void Fail(Exception error) => FinishWaiters(error, false);
            public void Cancel() => FinishWaiters(null, true);

            private void FinishWaiters(Exception error, bool canceled)
            {
                var waiter = this;
                while (waiter != null)
                {
                    // Completion can run continuations immediately; detach before publishing it.
                    var next = waiter._next;
                    waiter._next = null;
                    waiter._last = null;
                    if (canceled) waiter.TrySetCanceled();
                    else if (error != null) waiter.TrySetException(error);
                    else waiter.TrySetResult();
                    waiter = next;
                }
            }

            protected override void OnTaskResult(ETaskStatus status) => ObjectPool<ExitRequest>.Shared.Return(this);
        }
    }
}
