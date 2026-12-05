using UnityEditor;

namespace EasyFramework.HybridCLR.Editor
{
    [InitializeOnLoad]
    internal static class HybridCLREditorBootstrap
    {
        static HybridCLREditorBootstrap() => FHybridCLR.SetEditorManager(new HybridCLREditorManager());
    }
}
