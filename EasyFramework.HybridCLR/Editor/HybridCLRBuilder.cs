using EasyFramework.Editor;
using UnityEditor;

namespace EasyFramework.HybridCLR.Editor
{
    public class HybridCLRBuilder : ToolBase<HybridCLRBuilder>, IToolEvent<AssetBuilder>, IDLCBuilderExtension
    {
        public override int Order => ToolOrder.HybridCLRBuilder;
        public string DataPath => global::HybridCLR.SettingsUtil.Enable ? ProjectPlatformPath : null;

        public HybridCLRLoadConfig GetLoadConfig() => HybridCLRBuilderUtility.CreateLoadConfig();

        void IToolEvent<AssetBuilder>.OnExecuteBefore()
        {
            if (!global::HybridCLR.SettingsUtil.Enable) return;
            global::HybridCLR.Commands.PrebuildCommand.GenerateAll();
        }

        protected override void OnSelfExecute()
        {
            if (!global::HybridCLR.SettingsUtil.Enable) return;
            HybridCLRBuilderUtility.BuildBySettings(ProjectPlatformPath);
        }

        [MenuItem("EasyFramework/Tools/HybridCLRBuilder - Execute", priority = ToolOrder.HybridCLRBuilder)]
        public static void MenuItem1() => Instance.Execute();
    }
}
