/*----------------------------------------------------------------
// author:Cookie(mcx)
// date:2023/6/23
// describe:
//----------------------------------------------------------------*/

using System.Linq;
using UnityEditor;
using UnityEditor.Build;

namespace EasyFramework.Editor
{
    public class PlayerBuilder : ToolBase<PlayerBuilder>
    {
        public override int Order => ToolOrder.PlayerBuilder;

        public IPlayerBuilderReport[] ReportExtensions => ToolExtension<IPlayerBuilderReport>.Instances;
        public IPlayerBuilderOptions BuildPlayerOptions => ToolExtension<IPlayerBuilderOptions>.Instances?.FirstOrDefault();

        protected override void OnSelfExecute() => PlayerBuilderUtility.BuildBySettings();

        /// <summary>以 Gradle 工程形式导出 Android Player。</summary>
        public void ExportAndroidProject()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                throw new BuildFailedException("Switch the active Build Target to Android before exporting the Android project.");

            PlayerBuilderUtility.BuildBySettings(true);
        }

        [MenuItem("EasyFramework/Tools/PlayerBuilder - Execute", priority = ToolOrder.PlayerBuilder)]
        private static void MenuItem1() => Instance.Execute();

        [MenuItem("EasyFramework/Tools/PlayerBuilder - Export Android Project", priority = ToolOrder.PlayerBuilder + 1)]
        private static void MenuItem2() => Instance.ExportAndroidProject();

        [MenuItem("EasyFramework/Tools/PlayerBuilder - Export Android Project", true)]
        private static bool CanExportAndroidProject() => EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android;
    }
}
