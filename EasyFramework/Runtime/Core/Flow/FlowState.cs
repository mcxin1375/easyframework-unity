using System.Threading;

namespace EasyFramework
{
    public abstract class FlowState : IFlowState
    {
        void IFlowState.Create() => OnCreate();
        ETask IFlowState.PreEnterAsync(CancellationToken token) => OnPreEnterAsync(token);
        ETask IFlowState.EnterAsync(CancellationToken token) => OnEnterAsync(token);
        ETask IFlowState.ExitAsync(CancellationToken token) => OnExitAsync(token);
        void IFlowState.Destroy() => OnDestroy();

        protected virtual void OnCreate() { }
        protected virtual ETask OnPreEnterAsync(CancellationToken token) => ETask.CompletedTask;
        protected virtual ETask OnEnterAsync(CancellationToken token) => ETask.CompletedTask;
        protected virtual ETask OnExitAsync(CancellationToken token) => ETask.CompletedTask;
        protected virtual void OnDestroy() { }
    }
}
