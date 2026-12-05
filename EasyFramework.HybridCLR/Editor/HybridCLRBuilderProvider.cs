using EasyFramework.Editor;
using UnityEditor;

namespace EasyFramework.HybridCLR.Editor
{
    public class HybridCLRBuilderProvider : ProjectSettingsProvider<HybridCLRBuilderSettings>
    {
        private const string SettingsPath = ToolsProvider.SettingPath + "/" + nameof(HybridCLRBuilder);

        [SettingsProvider]
        public static SettingsProvider Create() => Singleton<HybridCLRBuilderProvider>.Instance;

        public HybridCLRBuilderProvider() : base(SettingsPath) { }
    }
}
