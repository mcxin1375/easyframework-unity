/*----------------------------------------------------------------
// author:Cookie(mcx)
// date:2023/6/23
// describe:
//----------------------------------------------------------------*/

using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace EasyFramework.Editor
{
    public class PlayerBuilder : ToolBase<PlayerBuilder>
    {
        public override int Order => ToolOrder.PlayerBuilder;

        public IPlayerBuilderReport[] ReportExtensions => ToolExtension<IPlayerBuilderReport>.Instances;
        public IPlayerBuilderHandler BuildHandler => ToolExtension<IPlayerBuilderHandler>.Instances?.FirstOrDefault();

        protected override void OnSelfExecuteBefore()
        {
            ToolExtension<IPlayerBuilderHandler>.Refresh();
            ToolExtension<IPlayerBuilderReport>.Refresh();
        }

        protected override void OnSelfExecute() => Build();

        private void Build(bool exportAndroidProject = false)
        {
            var handler = BuildHandler;
            if (handler == null)
                throw new BuildFailedException("PlayerBuilder has no IPlayerBuilderHandler configuration.");

            BuildReport report = handler.Build(exportAndroidProject);
            if (report == null) throw new BuildFailedException("PlayerBuilder handler did not return a build report.");
            foreach (var extension in ReportExtensions)
                extension.OnBuildReport(report);
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException($"Player build did not succeed: {report.summary.result}");
        }

        /// <summary>以 Gradle 工程形式导出 Android Player。</summary>
        public void ExportAndroidProject()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                throw new BuildFailedException("Switch the active Build Target to Android before exporting the Android project.");

            OnSelfExecuteBefore();
            Build(true);
        }

        [MenuItem("EasyFramework/Tools/PlayerBuilder - Execute", priority = ToolOrder.PlayerBuilder)]
        private static void MenuItem1() => Instance.Execute();

        [MenuItem("EasyFramework/Tools/PlayerBuilder - Export Android Project", priority = ToolOrder.PlayerBuilder + 1)]
        private static void MenuItem2() => Instance.ExportAndroidProject();

        [MenuItem("EasyFramework/Tools/PlayerBuilder - Export Android Project", true)]
        private static bool CanExportAndroidProject() => EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android;
    }
}
