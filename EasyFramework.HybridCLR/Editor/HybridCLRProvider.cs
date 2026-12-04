using EasyFramework.Editor;
using UnityEditor;

namespace EasyFramework.HybridCLR.Editor
{
    public class HybridCLRProvider : ProjectSettingsProvider<HybridCLRSettings>
    {
        public const string SettingPath = EasyFrameworkProvider.SettingPath + "/HybridCLR";

        [SettingsProvider]
        public static SettingsProvider Create() => Singleton<HybridCLRProvider>.Instance;

        public HybridCLRProvider() : base(SettingPath) { }
    }
}
