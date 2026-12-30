/*----------------------------------------------------------------
// author:Cookie(mcx)
// date:2023/6/23
// describe:
//----------------------------------------------------------------*/

using System;
using System.IO;
using UnityEngine;

namespace EasyFramework.Editor
{

    [CreateAssetMenu(menuName = "EasyFramework/AssetImporter/ResImporterSettings", fileName = "ResImporterSettings.asset")]
    public class ResImporterSettings : ToolScriptableObject<AssetImporter>
    {
        [Header("Settings")]
        public ResImporterConfig[] resImporterConfigs;
        
        [Serializable]
        public class ResImporterConfig
        {
            public string from;
            public string to;
            public bool deleteDiff = true;
        }
        
        protected override void OnExecute()
        {
            var mappings = new (string from, string to, bool deleteDiff)[resImporterConfigs.Length];
            for (int i = 0; i < mappings.Length; i++)
            {
                var config = resImporterConfigs[i];
                if (string.IsNullOrWhiteSpace(config?.from) || string.IsNullOrWhiteSpace(config.to))
                    throw new ArgumentException($"ImportRes 第 {i + 1} 项需要源目录和目标目录。");
                var from = Path.GetFullPath(config.from);
                var to = Path.GetFullPath(config.to);
                if (!Directory.Exists(from)) throw new DirectoryNotFoundException(from);
                RequireSeparate(to, from);
                for (int j = 0; j < i; j++)
                {
                    RequireSeparate(to, mappings[j].from);
                    RequireSeparate(to, mappings[j].to);
                    RequireSeparate(from, mappings[j].to);
                }
                mappings[i] = (from, to, config.deleteDiff);
            }

            foreach (var (from, to, deleteDiff) in mappings)
            {
                Debug.Log($"ImportRes: {from} >> {to}");
                FileHelper.CopyDirectory(from, to, true, false, (s, p, len) => {
                    if (!string.IsNullOrEmpty(s))
                        Debug.Log($"({p}/{len}) {s}");
                }, preserveExistingMeta: true);

                if (!deleteDiff) continue;
                FileHelper.DeleteNotExistsMeta(from, to, s => Debug.Log($"Del: {s}"),
                    count => Debug.Log($"ImportRes 即将清理 {to} 下的 {count} 项文件和目录。"));
            }
        }

        private static void RequireSeparate(string first, string second)
        {
            // 按目录边界比较，允许 Art 和 ArtBackup 这样的同级目录。
            var a = first.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
            var b = second.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
            if (a.StartsWith(b, FileHelper.PathComparison) || b.StartsWith(a, FileHelper.PathComparison))
                throw new ArgumentException($"ImportRes 目录重叠。{first} 与 {second}");
        }
    }
}
