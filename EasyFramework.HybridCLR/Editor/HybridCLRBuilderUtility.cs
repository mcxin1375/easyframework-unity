using System;
using System.IO;
using System.Linq;
using UnityEditor;

namespace EasyFramework.HybridCLR.Editor
{
    internal static class HybridCLRBuilderUtility
    {
        public static void BuildBySettings(string outputPath)
        {
            var target = EditorUserBuildSettings.activeBuildTarget;
            var dllDirectory = global::HybridCLR.SettingsUtil.GetHotUpdateDllsOutputDirByTarget(target);
            var strippedDirectory = global::HybridCLR.SettingsUtil.GetAssembliesPostIl2CppStripDir(target);
            var config = CreateLoadConfig();
            var stage = FileHelper.CreateTempPath(outputPath);
            try
            {
                Directory.CreateDirectory(stage);
                foreach (var assemblyName in config.allDlls)
                {
                    var sourceDll = Path.Combine(dllDirectory, $"{assemblyName}.dll");
                    File.Copy(sourceDll, Path.Combine(stage, $"{assemblyName}.bytes"), true);

                    var sourcePdb = Path.Combine(dllDirectory, $"{assemblyName}.pdb");
                    if (File.Exists(sourcePdb))
                        File.Copy(sourcePdb, Path.Combine(stage, $"{assemblyName}.pdb.bytes"), true);
                }

                foreach (var assemblyName in config.stripDlls)
                {
                    var sourceDll = Path.Combine(strippedDirectory, $"{assemblyName}.dll");
                    File.Copy(sourceDll, Path.Combine(stage, $"{assemblyName}.bytes"), true);
                }

                ConfigHelper.Save(config, Path.Combine(stage, HybridCLRLoadConfig.FileName), true);
                FileHelper.ReplacePathsFromTemp(new[] { (stage, outputPath) });
            }
            finally
            {
                FileHelper.DeleteDirectoryOrFile(stage);
            }
        }

        public static HybridCLRLoadConfig CreateLoadConfig()
        {
            var settings = HybridCLRBuilderSettings.Instance;
            var allDlls = global::HybridCLR.SettingsUtil.HotUpdateAssemblyNamesExcludePreserved.ToArray();
            var config = new HybridCLRLoadConfig
            {
                allDlls = allDlls,
                loadDlls = settings.customLoadDlls?.Length > 0 ? settings.customLoadDlls : allDlls,
                stripDlls = settings.stripDlls ?? Array.Empty<string>(),
                enterType = settings.enterType,
                enterMethod = settings.enterMethod,
            };
            foreach (var assembly in config.loadDlls)
            {
                if (!allDlls.Contains(assembly))
                    throw new InvalidDataException($"HybridCLR startup assembly '{assembly}' is missing from the hot update assemblies.");
            }
            return config;
        }
    }
}
