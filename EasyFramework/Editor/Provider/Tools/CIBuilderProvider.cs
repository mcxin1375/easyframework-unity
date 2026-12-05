using UnityEditor;

namespace EasyFramework.Editor
{
    public class CIBuilderProvider : ProjectSettingsProvider<CIBuilderSettings>
    {
        private const string SettingsPath = ToolsProvider.SettingPath + "/" + nameof(CIBuilder);

        [SettingsProvider]
        public static SettingsProvider Create() => Singleton<CIBuilderProvider>.Instance;

        public CIBuilderProvider() : base(SettingsPath) { }
    }
}
