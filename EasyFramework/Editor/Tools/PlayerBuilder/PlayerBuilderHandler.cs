/*----------------------------------------------------------------
// author:Cookie(mcx)
// date:2023/6/23
// describe:
//----------------------------------------------------------------*/

using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace EasyFramework.Editor
{
    public class PlayerBuilderHandler : ScriptableObject, IPlayerBuilderHandler
    {
        public int Order => order;
        public int order;

        public BuildReport Build(bool exportAndroidProject = false)
        {
            var options = GetOptions(exportAndroidProject);
            var locationDirectory = Path.GetDirectoryName(options.locationPathName);
            FileHelper.CreateDirectory(locationDirectory);

            FDebug.Log($"BuildPlayer Start: {options.locationPathName}");
            var report = BuildPlatform(options, exportAndroidProject);

            if (report == null) throw new BuildFailedException("BuildPlayer did not return a build report.");
            FDebug.Log($"BuildPlayer End: {report.summary.result}");
            if (report.summary.result == BuildResult.Succeeded && Application.isEditor && !Application.isBatchMode && Directory.Exists(locationDirectory))
                System.Diagnostics.Process.Start(locationDirectory);
            return report;
        }

        private BuildReport BuildPlatform(BuildPlayerOptions options, bool exportAndroidProject)
        {
            switch (options.target)
            {
                case BuildTarget.Android: return BuildAndroid(options, exportAndroidProject);
                case BuildTarget.iOS: return BuildIOS(options);
                case BuildTarget.StandaloneOSX: return BuildMacOS(options);
                case BuildTarget.StandaloneWindows: return BuildWindows(options);
                case BuildTarget.StandaloneWindows64: return BuildWindows64(options);
                case BuildTarget.WebGL: return BuildWebGL(options);
                case BuildTarget.WSAPlayer: return BuildWSA(options);
                case BuildTarget.tvOS: return BuildTVOS(options);
                case BuildTarget.StandaloneLinux64: return BuildLinux64(options);
                case BuildTarget.StandaloneLinuxUniversal: return BuildLinuxUniversal(options);
                default: return BuildOtherPlatform(options);
            }
        }

        protected virtual BuildReport BuildAndroid(BuildPlayerOptions options, bool exportAndroidProject)
        {
            var previousExportSetting = EditorUserBuildSettings.exportAsGoogleAndroidProject;
            try
            {
                EditorUserBuildSettings.exportAsGoogleAndroidProject = exportAndroidProject;
                return BuildPipeline.BuildPlayer(options);
            }
            finally
            {
                EditorUserBuildSettings.exportAsGoogleAndroidProject = previousExportSetting;
            }
        }
        protected virtual BuildReport BuildIOS(BuildPlayerOptions options) => BuildPipeline.BuildPlayer(options);
        protected virtual BuildReport BuildMacOS(BuildPlayerOptions options) => BuildPipeline.BuildPlayer(options);
        protected virtual BuildReport BuildWindows(BuildPlayerOptions options) => BuildPipeline.BuildPlayer(options);
        protected virtual BuildReport BuildWindows64(BuildPlayerOptions options) => BuildPipeline.BuildPlayer(options);
        protected virtual BuildReport BuildWebGL(BuildPlayerOptions options) => BuildPipeline.BuildPlayer(options);
        protected virtual BuildReport BuildWSA(BuildPlayerOptions options) => BuildPipeline.BuildPlayer(options);
        protected virtual BuildReport BuildTVOS(BuildPlayerOptions options) => BuildPipeline.BuildPlayer(options);
        protected virtual BuildReport BuildLinux64(BuildPlayerOptions options) => BuildPipeline.BuildPlayer(options);
        protected virtual BuildReport BuildLinuxUniversal(BuildPlayerOptions options) => BuildPipeline.BuildPlayer(options);
        protected virtual BuildReport BuildOtherPlatform(BuildPlayerOptions options) => BuildPipeline.BuildPlayer(options);

        protected virtual BuildPlayerOptions GetOptions(bool exportAndroidProject)
        {
            var settings = PlayerBuilderSettings.Instance;

            List<string> editorScenes = new List<string>();
            foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
                if (scene.enabled) editorScenes.Add(scene.path);

            BuildPlayerOptions options = new BuildPlayerOptions();
            options.scenes = editorScenes.ToArray();
            options.target = EditorUserBuildSettings.activeBuildTarget;
            options.options = BuildOptions.None;

            if (settings.developmentBuild)
            {
                options.options |= BuildOptions.Development;
            }

            var basePath = PlayerBuilder.Instance.ProjectPlatformPath;

            var namedTarget = NamedBuildTarget.FromBuildTargetGroup(BuildPipeline.GetBuildTargetGroup(EditorUserBuildSettings.activeBuildTarget));
            var bundleIdentifier = PlayerSettings.GetApplicationIdentifier(namedTarget);
            var buildPlayerName = $"{bundleIdentifier}_{PlayerSettings.bundleVersion}";
            switch (EditorUserBuildSettings.activeBuildTarget)
            {
                case BuildTarget.Android:
                    if (exportAndroidProject)
                    {
                        options.locationPathName = $"{PlayerBuilder.Instance.ProjectPlatformPath}/{buildPlayerName}";
                    }
                    else
                    {
                        options.locationPathName = $"{basePath}/{buildPlayerName}({PlayerSettings.Android.bundleVersionCode}).apk";
                    }
                    break;
                case BuildTarget.StandaloneWindows:
                    options.locationPathName = $"{basePath}/{buildPlayerName}/{buildPlayerName}.exe";
                    break;
                case BuildTarget.StandaloneWindows64:
                    options.locationPathName = $"{basePath}/{buildPlayerName}/{buildPlayerName}64.exe";
                    break;
                default:
                    options.locationPathName = $"{basePath}/{buildPlayerName}";
                    break;
            }

            return options;
        }
    }
}
