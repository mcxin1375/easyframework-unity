/*----------------------------------------------------------------
// author:Cookie(mcx)
// date:2023/6/23
// describe:
//----------------------------------------------------------------*/

using System.Linq;
using UnityEditor;

namespace EasyFramework.Editor
{
    public class PlayerBuilderProvider : ProjectSettingsProvider<PlayerBuilderSettings>
    {
        private const string SettingsPath = ToolsProvider.SettingPath + "/" + nameof(PlayerBuilder);
        
        [SettingsProvider]
        public static SettingsProvider Create() => Singleton<PlayerBuilderProvider>.Instance;
        
        public PlayerBuilderProvider() : base(SettingsPath) { }

        protected override void OnRefresh()
        {
            base.OnRefresh();
            PlayerBuilder.Instance.Refresh();
        }

        protected override void OnDrawSettingsAfter(string searchContext)
        {
            EditorGUILayout.HelpBox("用于 Player 构建的配置，按 Order 升序选择第一个 IPlayerBuilderOptions。显示 None 表示未找到配置。", MessageType.Info);
            ToolDrawHelper.DrawExtension("BuildPlayerOptions", PlayerBuilder.Instance.BuildPlayerOptions);
            ToolDrawHelper.DrawExtensions(PlayerBuilder.Instance.ReportExtensions);
        }
    }
}
