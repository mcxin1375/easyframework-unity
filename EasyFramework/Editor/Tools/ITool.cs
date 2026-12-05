/*----------------------------------------------------------------
// author:Cookie(mcx)
// date:2025/1/22
// describe:
//----------------------------------------------------------------*/

namespace EasyFramework.Editor
{
    public interface ITool
    {
        int Order => 0;
        ToolVersion Version { get; }
        IToolExtension[] Extension { get; }

        void Refresh();
        void Execute();
    }
}