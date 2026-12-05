using UnityEditor;

#if HYBRIDCLR_PRESENT
using EasyFramework.HybridCLR.Editor;
#endif

namespace EasyFramework.Samples.Modules.Editor
{
#if HYBRIDCLR_PRESENT
    public static class HybridCLRBuilderExample
    {
        // 需安装 HybridCLR、启用 HybridCLR 并选好 Build Target。
        [MenuItem("EasyFramework/Samples/Templates/Build HybridCLR")]
        public static void Execute() => HybridCLRBuilder.Instance.Execute();

        [MenuItem("EasyFramework/Samples/Templates/Build HybridCLR", true)]
        private static bool CanExecute() => !EditorApplication.isPlayingOrWillChangePlaymode;
    }
#endif
}
