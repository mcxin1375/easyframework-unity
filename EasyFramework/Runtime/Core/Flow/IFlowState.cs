using System.Threading;

namespace EasyFramework
{
    public interface IFlowState
    {
        void Create();
        void Destroy();
        ETask PreEnterAsync(CancellationToken token);
        ETask EnterAsync(CancellationToken token);
        ETask ExitAsync(CancellationToken token);
    }
}
