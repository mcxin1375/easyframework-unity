using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;

namespace EasyFramework.Editor
{
    internal static class ToolInstaller
    {
        internal static (int Added, int Updated) Install(string source, string destination)
        {
            var added = 0;
            var updated = 0;
            foreach (var file in Directory.GetFiles(source, "*", SearchOption.AllDirectories))
            {
                var target = Path.Combine(destination, Path.GetRelativePath(source, file));
                Directory.CreateDirectory(Path.GetDirectoryName(target));
                if (!File.Exists(target))
                {
                    File.Copy(file, target);
                    added++;
                }
                else if (Path.GetExtension(file).Equals(".exe", StringComparison.OrdinalIgnoreCase) && IsDifferent(file, target))
                {
                    File.Copy(file, target, true);
                    updated++;
                }
            }
            return (added, updated);
        }

        private static bool IsDifferent(string source, string target)
        {
            var sourceVersion = FileVersionInfo.GetVersionInfo(source).FileVersion;
            var targetVersion = FileVersionInfo.GetVersionInfo(target).FileVersion;
            if (!string.Equals(sourceVersion, targetVersion, StringComparison.Ordinal)) return true;
            using var hash = SHA256.Create();
            using var sourceStream = File.OpenRead(source);
            using var targetStream = File.OpenRead(target);
            return !hash.ComputeHash(sourceStream).SequenceEqual(hash.ComputeHash(targetStream));
        }
    }
}
