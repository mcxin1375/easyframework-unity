/*----------------------------------------------------------------
// author:Cookie(mcx)
// date:2023/6/23
// describe:
//----------------------------------------------------------------*/

using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace EasyFramework.Editor
{
    public static class PlayerBuilderUtility
    {
        public static void BuildBySettings(bool exportAndroidProject = false)
        {
            var buildSettings = PlayerBuilder.Instance.BuildPlayerOptions;
            if (buildSettings == null)
                throw new BuildFailedException("PlayerBuilder has no IPlayerBuilderOptions configuration.");

            var options = buildSettings.GetOptions(exportAndroidProject);
            var locationDirectory = Path.GetDirectoryName(options.locationPathName);
            FileHelper.CreateDirectory(locationDirectory);

            FDebug.Log($"BuildPlayer Start: {options.locationPathName}");
            BuildReport result;
            var previousExportSetting = EditorUserBuildSettings.exportAsGoogleAndroidProject;
            try
            {
                EditorUserBuildSettings.exportAsGoogleAndroidProject = exportAndroidProject;
                result = BuildPipeline.BuildPlayer(options);
            }
            finally
            {
                EditorUserBuildSettings.exportAsGoogleAndroidProject = previousExportSetting;
            }

            if (result == null) throw new BuildFailedException("BuildPlayer did not return a build report.");
            FDebug.Log($"BuildPlayer End: {result.summary.result}");

            foreach (var ex in PlayerBuilder.Instance.ReportExtensions) ex.OnBuildReport(result);
            if (result.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException($"Player build did not succeed: {result.summary.result}");

            if (Application.isEditor && !Application.isBatchMode && Directory.Exists(locationDirectory))
                System.Diagnostics.Process.Start(locationDirectory);
        }
    }
}
