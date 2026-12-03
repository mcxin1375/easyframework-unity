/*----------------------------------------------------------------
// author:Cookie(mcx)
// date:2024/5/8
// describe:
//----------------------------------------------------------------*/

#if EF_HYBRIDCLR

using UnityEditor;

#if EF_HYBRIDCLR_9_OR_NEWER
using HybridCLREditor = HybridCLR;
#else
using HybridCLREditor = HybridCLR.Editor;
#endif

namespace EasyFramework.Editor
{
    public class HybridCLRBuilder : ToolBase<HybridCLRBuilder>, IToolEvent<AssetBuilder>
    {
        public override int Order => ToolOrder.HybridCLRBuilder;
        
        protected override void OnSelfExecute() => HybridCLRBuilderUtility.BuildBySettings(ProjectPlatformPath);

        
        [MenuItem("EasyFramework/Tools/HybridCLRBuilder - Execute", priority = ToolOrder.HybridCLRBuilder)]
        public static void MenuItem1() => Instance.Execute();
        [MenuItem("EasyFramework/Tools/HybridCLRBuilder - Execute (HybridCLR-CompileDllActiveBuildTarget)", priority = ToolOrder.HybridCLRBuilder)]
        public static void MenuItem2()
        {
            HybridCLREditor.Commands.CompileDllCommand.CompileDllActiveBuildTarget();
            Instance.Execute();
        }
        [MenuItem("EasyFramework/Tools/HybridCLRBuilder - Execute (HybridCLR-GenerateAll)", priority = ToolOrder.HybridCLRBuilder)]
        public static void MenuItem3()
        {
            HybridCLREditor.Commands.PrebuildCommand.GenerateAll();
            Instance.Execute();
        }
    }
}

#endif
