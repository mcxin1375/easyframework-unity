/*----------------------------------------------------------------
// author:Cookie(mcx)
// date:2023/6/23
// describe:
//----------------------------------------------------------------*/

using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace EasyFramework.Editor
{
    public class PlayerBuilderOptions : ScriptableObject, IPlayerBuilderOptions
    {
        public int Order => order;
        public int order;

        public BuildPlayerOptions GetOptions(bool exportAndroidProject)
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
