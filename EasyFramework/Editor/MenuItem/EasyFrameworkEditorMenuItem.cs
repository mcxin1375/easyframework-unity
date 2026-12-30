/*----------------------------------------------------------------
// author:Cookie(mcx)
// date:2024/5/8
// describe:
//----------------------------------------------------------------*/

using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace EasyFramework.Editor
{
    public static class EasyFrameworkEditorMenuItem
    {
        private const int Priority = MenuItemOrder.Editor;

        [MenuItem("EasyFramework/Editor/Install Tools~", priority = Priority)]
        private static void InstallTools()
        {
            var package = PackageInfo.FindForAssembly(typeof(EasyFrameworkEditorMenuItem).Assembly);
            if (package == null)
            {
                Debug.LogError("无法找到 EasyFramework 包，不能安装工具。");
                return;
            }

            var source = Path.Combine(package.resolvedPath, "Tool~");
            if (!Directory.Exists(source))
            {
                Debug.LogError($"工具目录不存在：{source}");
                return;
            }

            var destination = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "EasyFramework.Tools");
            InstallToolDirectories(source, destination);
        }

        private static void InstallToolDirectories(string source, string destination)
        {
            var added = 0;
            var updated = 0;
            var tools = Directory.GetDirectories(source);
            Array.Sort(tools, StringComparer.OrdinalIgnoreCase);
            foreach (var tool in tools)
            {
                var result = ToolInstaller.Install(tool, Path.Combine(destination, Path.GetFileName(tool)));
                added += result.Added;
                updated += result.Updated;
            }
            Debug.Log($"EasyFramework.Tools 安装完成：{destination}\n新增文件：{added}，更新程序：{updated}；现有配置和其他文件已保留。");
        }

        [MenuItem("EasyFramework/Editor/ProjectDataPath(Show in Explorer)", priority = Priority + 100)]
        private static void OpenProjectDataPath()
        {
            System.Diagnostics.Process.Start(EasyFrameworkPreferences.ProjectDataPath);
        }
        
        [MenuItem("EasyFramework/Editor/PersistentDataPath(Show in Explorer)", priority = Priority + 200)]
        private static void PersistentDataPath()
        {
            System.Diagnostics.Process.Start(Application.persistentDataPath);
        }
        [MenuItem("EasyFramework/Editor/PersistentDataPath(Clear)", priority = Priority + 200)]
        private static void PersistentDataPathClear()
        {
            if (EditorUtility.DisplayDialog("清空本项目持久化目录", Application.persistentDataPath, "清空", "取消"))
                FileHelper.ClearDirectory(Application.persistentDataPath);
        }
        
        [MenuItem("EasyFramework/Editor/PlayerPrefs-DeleteAll", false, priority = Priority + 300)]
        public static void PlayerPrefsDeleteAll()
        {
            if (EditorUtility.DisplayDialog("清空本项目 PlayerPrefs", Application.productName, "清空", "取消"))
                PlayerPrefs.DeleteAll();
        }
        
    }
}
