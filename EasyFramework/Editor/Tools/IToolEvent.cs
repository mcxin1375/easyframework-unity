/*----------------------------------------------------------------
// author:Cookie(mcx)
// date:2025/1/22
// describe:
//----------------------------------------------------------------*/

namespace EasyFramework.Editor
{
    public interface IToolEvent<T> : IToolExtension where T : ToolBase<T>, new()
    {
        void OnExecuteBefore() { }
        void OnExecute() { }
        void OnExecuteAfter() { }
    }
}