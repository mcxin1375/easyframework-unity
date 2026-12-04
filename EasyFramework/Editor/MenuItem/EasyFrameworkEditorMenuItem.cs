/*----------------------------------------------------------------
// author:Cookie(mcx)
// date:2024/5/8
// describe:
//----------------------------------------------------------------*/

using System;
using System.Collections.Generic;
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
            InstallMissingTools(source, destination);
        }

        private static void InstallMissingTools(string source, string destination)
        {
            var added = new List<string>();
            var skipped = new List<string>();
            var tools = Directory.GetDirectories(source);
            Array.Sort(tools, StringComparer.OrdinalIgnoreCase);
            foreach (var tool in tools)
            {
                var name = Path.GetFileName(tool);
                var target = Path.Combine(destination, name);
                if (Directory.Exists(target))
                {
                    skipped.Add(name);
                    continue;
                }
                Directory.CreateDirectory(target);
                FileHelper.CopyDirectory(tool, target, compareDifferent: false, deleteNotExists: false);
                added.Add(name);
            }
            Debug.Log($"EasyFramework.Tools 安装完成：{destination}\n新增：{(added.Count == 0 ? "无" : string.Join(", ", added))}\n跳过：{(skipped.Count == 0 ? "无" : string.Join(", ", skipped))}");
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
            FileHelper.ClearDirectory(Application.persistentDataPath);
        }
        
        [MenuItem("EasyFramework/Editor/PlayerPrefs-DeleteAll", false, priority = Priority + 300)]
        public static void PlayerPrefsDeleteAll()
        {
            PlayerPrefs.DeleteAll();
        }
        [MenuItem("EasyFramework/Editor/EditorPrefs-DeleteAll", false, priority = Priority + 300)]
        public static void EditorPrefsDeleteAll()
        {
            EditorPrefs.DeleteAll();
        }
        
    }
}
