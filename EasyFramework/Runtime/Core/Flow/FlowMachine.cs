using System;
using System.Collections.Generic;
using System.Threading;

namespace EasyFramework
{
    public class FlowMachine
    {
        public IFlowState CurrentState { get; private set; }
        public FlowStatus Status { get; private set; }

        private readonly Dictionary<Type, IFlowState> _states = new();
        private CancellationTokenSource _cancellation = new();

        public async ETask EnterAsync<T>() where T : class, IFlowState, new()
        {
            try
            {
                var state = GetOrCreateState<T>();
                if (state == null) return;
                if (state is ITParams parameters) parameters.SetParamsDefault();
                await EnterCoreAsync(state);
            }
            catch (Exception exception) { FDebug.LogException(exception); }
        }

        public async ETask EnterAsync<T, T1>(T1 t1) where T : class, IFlowState, ITParams<T1>, new()
        {
            try
            {
                var state = GetOrCreateState<T>();
                if (state == null) return;
                state.SetParams(t1);
                await EnterCoreAsync(state);
            }
            catch (Exception exception) { FDebug.LogException(exception); }
        }

        public async ETask EnterAsync<T, T1, T2>(T1 t1, T2 t2) where T : class, IFlowState, ITParams<T1, T2>, new()
        {
            try
            {
                var state = GetOrCreateState<T>();
                if (state == null) return;
                state.SetParams(t1, t2);
                await EnterCoreAsync(state);
            }
            catch (Exception exception) { FDebug.LogException(exception); }
        }

        public async ETask EnterAsync<T, T1, T2, T3>(T1 t1, T2 t2, T3 t3) where T : class, IFlowState, ITParams<T1, T2, T3>, new()
        {
            try
            {
                var state = GetOrCreateState<T>();
                if (state == null) return;
                state.SetParams(t1, t2, t3);
                await EnterCoreAsync(state);
            }
            catch (Exception exception) { FDebug.LogException(exception); }
        }

        public T GetState<T>() where T : class, IFlowState
            => _states.TryGetValue(typeof(T), out var state) ? (T)state : null;

        public bool IsEnter<T>() where T : class, IFlowState
            => CurrentState != null && CurrentState.GetType() == typeof(T);

        public void Destroy()
        {
            if (Status == FlowStatus.Destroyed) return;
            Status = FlowStatus.Destroyed;
            _cancellation.Cancel();
            _cancellation.Dispose();
            CurrentState = null;
            foreach (var state in _states.Values)
            {
                try { state.Destroy(); }
                catch (Exception exception) { FDebug.LogException(exception); }
            }
            _states.Clear();
        }

        private T GetOrCreateState<T>() where T : class, IFlowState, new()
        {
            if (Status == FlowStatus.Destroyed) return null;
            var state = GetState<T>();
            if (state != null) return state;
            state = new T();
            state.Create();
            _states.Add(typeof(T), state);
            return state;
        }

        private async ETask EnterCoreAsync(IFlowState state)
        {
            if (Status == FlowStatus.Entering)
            {
                var previous = _cancellation;
                _cancellation = new CancellationTokenSource();
                try { previous.Cancel(); }
                finally { previous.Dispose(); }
            }
            if (Status == FlowStatus.Destroyed) return;
            var source = _cancellation;
            var token = source.Token;
            Status = FlowStatus.Entering;
            try
            {
                await state.PreEnterAsync(token);
                if (token.IsCancellationRequested) return;
                var previous = CurrentState;
                CurrentState = null;
                if (previous != null) await previous.ExitAsync(token);
                if (token.IsCancellationRequested) return;
                await state.EnterAsync(token);
                if (!token.IsCancellationRequested) CurrentState = state;
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested) { }
            finally
            {
                if (Status == FlowStatus.Entering && ReferenceEquals(_cancellation, source))
                    Status = FlowStatus.Idle;
            }
        }
    }
}
