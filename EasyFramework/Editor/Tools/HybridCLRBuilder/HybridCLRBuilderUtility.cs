/*----------------------------------------------------------------
// author:Cookie(mcx)
// date:2024/5/8
// describe:
//----------------------------------------------------------------*/

#if EF_HYBRIDCLR

using System.Collections.Generic;
using System.IO;
using UnityEditor;

#if EF_HYBRIDCLR_9_OR_NEWER
using HybridCLREditor = HybridCLR;
#else
using HybridCLREditor = HybridCLR.Editor;
#endif

namespace EasyFramework.Editor
{
    public static class HybridCLRBuilderUtility
    {
        public static void BuildBySettings(string outputPath)
        {
            if (!HybridCLREditor.SettingsUtil.Enable) return;
            HybridCLREditor.Commands.PrebuildCommand.GenerateAll();

            var stage = FileHelper.CreateTempPath(outputPath);
            try
            {
                FileHelper.CreateDirectory(stage);
                var dllDir = HybridCLREditor.SettingsUtil.GetHotUpdateDllsOutputDirByTarget(EditorUserBuildSettings.activeBuildTarget);
                var dllStripDir = HybridCLREditor.SettingsUtil.GetAssembliesPostIl2CppStripDir(EditorUserBuildSettings.activeBuildTarget);

                var info = CreateHybridCLRVersionInfo();
                if (info.allDlls?.Length > 0)
                {
                    foreach (string dll in info.allDlls)
                    {
                        string fromFile = $"{dllDir}/{dll}.dll";
                        string toFile = $"{stage}/{dll}{HybridCLRManager.FileExtension}";
                        File.Copy(fromFile, toFile, true);

                        string fromPdbFile = $"{dllDir}/{dll}.pdb";
                        string toPdbFile = $"{stage}/{dll}.pdb{HybridCLRManager.FileExtension}";
                        File.Copy(fromPdbFile, toPdbFile, true);
                    }
                }

                if (info.stripDlls?.Length > 0)
                {
                    foreach (var stripDll in info.stripDlls)
                    {
                        string fromFile = $"{dllStripDir}/{stripDll}.dll";
                        string toFile = $"{stage}/{stripDll}{HybridCLRManager.FileExtension}";
                        File.Copy(fromFile, toFile, true);
                    }
                }

                info.SetToolVersion(HybridCLRBuilder.Instance.Version);
                ConfigHelper.Save(info, $"{stage}/{HybridCLRBuilderVersion.FileName}", true);
                FileHelper.ReplacePathsFromTemp(new[] { (stage, outputPath) });
            }
            finally { FileHelper.DeleteDirectoryOrFile(stage); }
        }

        public static HybridCLRBuilderVersion CreateHybridCLRVersionInfo()
        {
            var info = new HybridCLRBuilderVersion();
            info.stripDlls = HybridCLRBuilderSettings.Instance.stripDlls;
            info.allDlls = GetHotUpdateDlls();
            info.loadDlls = HybridCLRBuilderSettings.Instance.loadAll
                ? info.allDlls
                : HybridCLRBuilderSettings.Instance.customLoadDlls;
            return info;
        }

        private static string[] GetHotUpdateDlls()
        {
            List<string> dllList = new List<string>();
            
            var hybridSettings = HybridCLREditor.SettingsUtil.HybridCLRSettings;
            if (hybridSettings.hotUpdateAssemblies?.Length > 0)
            {
                foreach (var definition in hybridSettings.hotUpdateAssemblies) dllList.Add(definition);
            }
            if (hybridSettings.hotUpdateAssemblyDefinitions?.Length > 0)
            {
                foreach (var definition in hybridSettings.hotUpdateAssemblyDefinitions) dllList.Add(definition.name);
            }

            return dllList.ToArray();
        }
        
    }
}

#endif
