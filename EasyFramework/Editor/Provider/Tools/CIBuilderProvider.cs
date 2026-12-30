using System.Linq;
using UnityEditor;

namespace EasyFramework.Editor
{
    public class CIBuilderProvider : ProjectSettingsProvider<CIBuilderSettings>
    {
        private const string SettingsPath = ToolsProvider.SettingPath + "/" + nameof(CIBuilder);

        [SettingsProvider]
        public static SettingsProvider Create() => Singleton<CIBuilderProvider>.Instance;

        public CIBuilderProvider() : base(SettingsPath) { }

        protected override void OnDrawSettings(string searchContext)
        {
            base.OnDrawSettings(searchContext);
            if (Settings == null) return;
            var plan = string.Join(" → ", CIBuilder.GetSteps(Settings).Select(step => step.Name));
            EditorGUILayout.HelpBox(plan.Length > 0 ? plan : "未选择执行步骤", MessageType.Info);
            foreach (var warning in CIBuilder.GetWarnings(Settings))
                EditorGUILayout.HelpBox(warning, MessageType.Warning);
        }
    }
}
