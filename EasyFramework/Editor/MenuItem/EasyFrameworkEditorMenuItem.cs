/*----------------------------------------------------------------
// author:Cookie(mcx)
// date:2024/5/8
// describe:
//----------------------------------------------------------------*/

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
            if (Directory.Exists(destination) && !EditorUtility.DisplayDialog(
                    "安装 EasyFramework.Tools",
                    $"目录已存在：{destination}\n安装会覆盖同名文件，并删除工具包中不存在的文件和目录，是否继续？",
                    "继续安装", "取消"))
                return;

            FileHelper.CopyDirectory(source, destination, compareDifferent: false, deleteNotExists: true);
            Debug.Log($"EasyFramework.Tools 已安装到：{destination}");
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