using EasyFramework.Editor;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace EasyFramework.Samples.Modules.Editor
{
    // 创建配置资产才参与扩展；Order=-100 使此处理器优先于默认处理器。
    [CreateAssetMenu(menuName = "EasyFramework/Samples/Player Settings")]
    public sealed class PlayerBuilderExample : ScriptableObject, IPlayerBuilderHandler, IPlayerBuilderReport
    {
        public string[] scenes;
        public string locationPathName;
        public string androidProjectLocationPath;
        public string assetBundleManifestPath;
        public BuildTarget target;
        public BuildOptions options;
        public int subtarget;
        public string[] extraScriptingDefines;
        public int Order => -100;

        public BuildReport Build(bool exportAndroidProject = false)
        {
            var buildOptions = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = exportAndroidProject ? androidProjectLocationPath : locationPathName,
                assetBundleManifestPath = assetBundleManifestPath,
                target = target,
                options = options,
                subtarget = subtarget,
                extraScriptingDefines = extraScriptingDefines,
            };
            return BuildPipeline.BuildPlayer(buildOptions);
        }

        public void OnBuildReport(BuildReport report)
            => Debug.Log($"Player 构建结果：{report.summary.result}，大小：{report.summary.totalSize}");

        // 先配置 AppSettings、Build Target、启动场景和 DLC 复制，再执行 Player 构建。
        [MenuItem("EasyFramework/Samples/Templates/Build Player")]
        public static void Execute() => PlayerBuilder.Instance.Execute();

        [MenuItem("EasyFramework/Samples/Templates/Build Player", true)]
        private static bool CanExecute() => !EditorApplication.isPlayingOrWillChangePlaymode;
    }
}
