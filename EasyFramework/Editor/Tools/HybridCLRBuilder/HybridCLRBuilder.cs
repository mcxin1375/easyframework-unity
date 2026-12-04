/*----------------------------------------------------------------
// author:Cookie(mcx)
// date:2024/5/8
// describe:
//----------------------------------------------------------------*/

#if EF_HYBRIDCLR

using UnityEditor;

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
            global::HybridCLR.Commands.CompileDllCommand.CompileDllActiveBuildTarget();
            Instance.Execute();
        }
        [MenuItem("EasyFramework/Tools/HybridCLRBuilder - Execute (HybridCLR-GenerateAll)", priority = ToolOrder.HybridCLRBuilder)]
        public static void MenuItem3()
        {
            global::HybridCLR.Commands.PrebuildCommand.GenerateAll();
            Instance.Execute();
        }
    }
}

#endif
