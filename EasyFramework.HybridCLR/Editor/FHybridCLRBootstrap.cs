using UnityEditor;

namespace EasyFramework.HybridCLR.Editor
{
    [InitializeOnLoad]
    internal static class FHybridCLRBootstrap
    {
        static FHybridCLRBootstrap() => FHybridCLR.SetEditorManager(new HybridCLREditorManager());
    }
}
