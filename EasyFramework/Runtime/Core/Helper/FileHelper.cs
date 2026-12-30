/*----------------------------------------------------------------
// author:Cookie(mcx)
// date:2023/11/7
// describe:
//----------------------------------------------------------------*/

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace EasyFramework
{
    public static class FileHelper
    {
        public static string[] FilterMeta(string[] files) => Filter(files, ".meta");
        public static string[] Filter(string[] files, string filterStr)
        {
            List<string> result = new List<string>();
            foreach (string file in files)
            {
                if (file.IndexOf(filterStr, StringComparison.Ordinal) > 0) continue;
                result.Add(file);
            }
            return result.ToArray();
        }
        
        public static void DeleteDirectory(string directory)
        {
            try
            {
                if (Directory.Exists(directory)) Directory.Delete(directory, true);
            }
            catch (Exception e) { FDebug.LogException(e); }
        }
        public static void DeleteFile(string file)
        {
            try
            {
                if (File.Exists(file)) File.Delete(file);
            }
            catch (Exception e) { FDebug.LogException(e); }
        }
        public static void DeleteFiles(string[] files)
        {
            try
            {
                foreach (var file in files) if (File.Exists(file)) File.Delete(file);
            }
            catch (Exception e) { FDebug.LogException(e); }
        }
        public static void DeleteDirectoryOrFile(string path)
        {
            try
            {
                if (Directory.Exists(path)) Directory.Delete(path, true);
                if (File.Exists(path)) File.Delete(path);
            }
            catch (Exception e) { FDebug.LogException(e); }
        }
        public static long GetFileLength(string file)
        {
            return File.Exists(file) ? new FileInfo(file).Length : 0;
        }

        public static string CreateDownloadTempPath(string targetFile)
        {
            string path = Path.GetFullPath(targetFile);
            CreateDirectory(Path.GetDirectoryName(path));
            return path + "." + Guid.NewGuid().ToString("N") + ".download";
        }

        public static bool VerifyFileIntegrity(string file, long expectedLength = -1, string expectedMD5 = null)
        {
            if (!File.Exists(file)) return false;
            if (expectedLength >= 0 && new FileInfo(file).Length != expectedLength) return false;
            return string.IsNullOrEmpty(expectedMD5) || string.Equals(MD5Helper.MD5File(file), expectedMD5, StringComparison.OrdinalIgnoreCase);
        }

        public static void ReplaceFileFromTemp(string tempFile, string targetFile)
        {
            if (File.Exists(targetFile)) File.Replace(tempFile, targetFile, null);
            else File.Move(tempFile, targetFile);
        }

        public static string CreateTempPath(string targetPath)
        {
            var fullPath = Path.GetFullPath(targetPath);
            var directory = Path.GetDirectoryName(fullPath);
            if (string.IsNullOrEmpty(directory)) throw new IOException($"Cannot replace a filesystem root: {fullPath}");
            CreateDirectory(directory);
            return Path.Combine(directory, $".{Path.GetFileName(fullPath)}.{Guid.NewGuid():N}.tmp");
        }

        /// <summary>Replace one prepared group of files/directories; restore this group if a move fails.</summary>
        public static void ReplacePathsFromTemp((string tempPath, string targetPath)[] replacements, string[] obsoleteDirectories = null)
        {
            var paths = replacements.Select(item => (tempPath: Path.GetFullPath(item.tempPath), targetPath: Path.GetFullPath(item.targetPath)))
                .Concat((obsoleteDirectories ?? Array.Empty<string>()).Select(path => (tempPath: (string)null, targetPath: Path.GetFullPath(path))))
                .ToArray();
            var targets = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var path in paths)
            {
                if (!targets.Add(path.targetPath)) throw new IOException($"Duplicate replacement target: {path.targetPath}");
                if (path.tempPath == null)
                {
                    if (File.Exists(path.targetPath)) throw new IOException($"Expected an obsolete directory: {path.targetPath}");
                    continue;
                }
                bool directory = Directory.Exists(path.tempPath);
                if (!directory && !File.Exists(path.tempPath)) throw new IOException($"Temporary output is missing: {path.tempPath}");
                if (directory ? File.Exists(path.targetPath) : Directory.Exists(path.targetPath))
                    throw new IOException($"Output has an unexpected filesystem type: {path.targetPath}");
            }

            var backups = new List<(string target, string backup)>();
            var installed = new List<string>();
            try
            {
                foreach (var path in paths)
                {
                    if (Directory.Exists(path.targetPath) || File.Exists(path.targetPath))
                    {
                        var backup = CreateTempPath(path.targetPath);
                        MovePath(path.targetPath, backup);
                        backups.Add((path.targetPath, backup));
                    }
                    if (path.tempPath == null) continue;
                    MovePath(path.tempPath, path.targetPath);
                    installed.Add(path.targetPath);
                }
            }
            catch (Exception error)
            {
                var errors = new List<Exception> { error };
                for (int i = installed.Count - 1; i >= 0; i--)
                {
                    try { DeletePath(installed[i]); }
                    catch (Exception restoreError) { errors.Add(restoreError); }
                }
                for (int i = backups.Count - 1; i >= 0; i--)
                {
                    try { MovePath(backups[i].backup, backups[i].target); }
                    catch (Exception restoreError)
                    {
                        errors.Add(new IOException($"Could not restore {backups[i].target}; backup: {backups[i].backup}", restoreError));
                    }
                }
                if (errors.Count > 1) throw new AggregateException("Output replacement and restoration failed; backups have been preserved.", errors);
                throw;
            }
            foreach (var backup in backups) DeleteDirectoryOrFile(backup.backup);
        }

        private static void MovePath(string from, string to)
        {
            if (Directory.Exists(from)) Directory.Move(from, to);
            else File.Move(from, to);
        }

        private static void DeletePath(string path)
        {
            if (Directory.Exists(path)) Directory.Delete(path, true);
            else if (File.Exists(path)) File.Delete(path);
        }

        public static string ExtractMD5FromFileName(string fileName)
        {
            string md5 = Path.GetFileNameWithoutExtension(fileName);
            if (md5 == null || md5.Length != 32) return null;
            foreach (char c in md5)
                if (!Uri.IsHexDigit(c)) return null;
            return md5;
        }

        public static void CreateDirectory(string directory)
        {
            if (string.IsNullOrEmpty(directory)) return;
            if (!Directory.Exists(directory)) Directory.CreateDirectory(directory);
        }
        public static void ClearDirectory(string directory)
        {
            if (!Directory.Exists(directory)) return;

            try
            {
                string[] files = Directory.GetFiles(directory, "*", SearchOption.AllDirectories);
                foreach (string file in files) File.Delete(file);

                string[] directories = Directory.GetDirectories(directory);
                foreach (string d in directories) Directory.Delete(d, true);
            }
            catch (Exception e) { FDebug.LogException(e); }
        }

        public static bool CompareFileLengthAndLastWriteTime(string file1, string file2)
        {
            if (!File.Exists(file1) || !File.Exists(file2)) return true;
            FileInfo fileInfo = new FileInfo(file1);
            FileInfo fileInfoTo = new FileInfo(file2);
            return fileInfo.Length != fileInfoTo.Length || fileInfo.LastWriteTime != fileInfoTo.LastWriteTime;
        }

        public static void CopyDirectory(string sourceDirectory, string destinationDirectory)
        {
            CopyDirectory(sourceDirectory, destinationDirectory, true, true);
        }
        public static void CopyDirectory(string sourceDirectory, string destinationDirectory, bool compareDifferent, bool deleteNotExists, Action<string, int, int> copyAction = null)
            => CopyDirectory(sourceDirectory, destinationDirectory, compareDifferent, deleteNotExists, copyAction, false);

        internal static void CopyDirectory(string sourceDirectory, string destinationDirectory, bool compareDifferent, bool deleteNotExists,
            Action<string, int, int> copyAction, bool preserveExistingMeta)
        {
            if (!Directory.Exists(sourceDirectory)) return;

            var files = Directory.GetFiles(sourceDirectory, "*", SearchOption.AllDirectories);
            var directories = Directory.GetDirectories(sourceDirectory, "*", SearchOption.AllDirectories);

            for (int i = 0; i < directories.Length; i++)
            {
                string directory = directories[i];

                string relativePath = Path.GetRelativePath(sourceDirectory, directory);
                string destinationPath = Path.Combine(destinationDirectory, relativePath);
                CreateDirectory(destinationPath);
            }
            for (int i = 0; i < files.Length; i++)
            {
                string file = files[i];

                string relativePath = Path.GetRelativePath(sourceDirectory, file);
                string destinationFile = Path.Combine(destinationDirectory, relativePath);
                if (preserveExistingMeta && file.EndsWith(".meta", PathComparison) && File.Exists(destinationFile)) continue;
                Directory.CreateDirectory(Path.GetDirectoryName(destinationFile));
                if (compareDifferent)
                {
                    if (CompareFileLengthAndLastWriteTime(file, destinationFile))
                    {
                        File.Copy(file, destinationFile, true);
                        copyAction?.Invoke(file, i + 1, files.Length);
                    }
                    else
                    {
                        copyAction?.Invoke(string.Empty, i + 1, files.Length);
                    }
                }
                else
                {
                    File.Copy(file, destinationFile, true);
                    copyAction?.Invoke(file, i + 1, files.Length);
                }
            }
            if (deleteNotExists)
            {
                DeleteNotExists(sourceDirectory, destinationDirectory);
            }
        }

        public static void CopyDirectoryDeleteNotExists(string sourceDirectory, string destinationDirectory, bool compareDifferent = false, Action<string, float> copyAction = null, Action<string, float> deleteAction = null)
        {
            if (!Directory.Exists(sourceDirectory)) return;

            string[] files = Directory.GetFiles(sourceDirectory, "*", SearchOption.AllDirectories);
            CopyFilesKeepRelativePath(sourceDirectory, files, destinationDirectory, compareDifferent, copyAction);
            DeleteNotExists(sourceDirectory, destinationDirectory, deleteAction);
        }

        public static void CopyDirectoryDeleteNotExistsWithoutHidden(string sourceDirectory, string destinationDirectory, bool compareDifferent = false, Action<string, float> copyAction = null, Action<string, float> deleteAction = null)
        {
            if (!Directory.Exists(sourceDirectory)) return;

            string[] files = Directory.GetFiles(sourceDirectory, "*", SearchOption.AllDirectories);
            CopyFilesKeepRelativePath(sourceDirectory, files, destinationDirectory, compareDifferent, copyAction);
            DeleteNotExistsWithoutHidden(sourceDirectory, destinationDirectory, deleteAction);
        }

        public static void CopyDirectoryDeleteNotExistsMeta(string sourceDirectory, string destinationDirectory, bool compareDifferent = false, Action<string, float> copyAction = null, Action<string> deleteAction = null)
        {
            if (!Directory.Exists(sourceDirectory)) return;

            string[] files = Directory.GetFiles(sourceDirectory, "*", SearchOption.AllDirectories);
            CopyFilesKeepRelativePath(sourceDirectory, files, destinationDirectory, compareDifferent, copyAction);
            DeleteNotExistsMeta(sourceDirectory, destinationDirectory, deleteAction);
        }

        public static void CopyFilesKeepRelativePath(string sourceDirectory, string[] sourceFiles, string destinationDirectory, bool compareDifferent = false, Action<string, float> progressAction = null)
        {
            float index = 0;
            foreach (string file in sourceFiles)
            {
                string relativePath = Path.GetRelativePath(sourceDirectory, file);
                string destinationFile = Path.Combine(destinationDirectory, relativePath);
                Directory.CreateDirectory(Path.GetDirectoryName(destinationFile));
                if (compareDifferent)
                {
                    if (CompareFileLengthAndLastWriteTime(file, destinationFile)) File.Copy(file, destinationFile, true);
                }
                else
                {
                    File.Copy(file, destinationFile, true);
                }

                progressAction?.Invoke(file, index++ / sourceFiles.Length);
            }
        }
        
        public static void DeleteNotExists(string sourceDirectory, string destinationDirectory, Action<string, float> progressAction = null)
        {
            if (!Directory.Exists(sourceDirectory) || !Directory.Exists(destinationDirectory)) return;

            var localRelativeDirectories = Directory.GetDirectories(sourceDirectory, "*", SearchOption.AllDirectories)
                .Select(item => Path.GetRelativePath(sourceDirectory, item).Replace('\\', '/')).ToHashSet();
            var localRelativeFiles = Directory.GetFiles(sourceDirectory, "*", SearchOption.AllDirectories)
                .Select(item => Path.GetRelativePath(sourceDirectory, item).Replace('\\', '/')).ToHashSet();

            var desRelativeDirectories = Directory.GetDirectories(destinationDirectory, "*", SearchOption.AllDirectories)
                .ToDictionary(item => Path.GetRelativePath(destinationDirectory, item).Replace('\\', '/'), item => item);
            var desRelativeFiles = Directory.GetFiles(destinationDirectory, "*", SearchOption.AllDirectories)
                .ToDictionary(item => Path.GetRelativePath(destinationDirectory, item).Replace('\\', '/'), item => item);

            int index = 0;
            float len = desRelativeFiles.Count + desRelativeDirectories.Count;
            foreach (var dict in desRelativeFiles)
            {
                if (!localRelativeFiles.Contains(dict.Key)) DeleteDirectoryOrFile(dict.Value);
                progressAction?.Invoke(dict.Value, index++ / len);
            }

            foreach (var dict in desRelativeDirectories)
            {
                if (!localRelativeDirectories.Contains(dict.Key)) DeleteDirectoryOrFile(dict.Value);
                progressAction?.Invoke(dict.Value, index++ / len);
            }
        }

        internal static readonly StringComparison PathComparison =
#if UNITY_EDITOR_OSX || UNITY_STANDALONE_OSX
            StringComparison.OrdinalIgnoreCase;
#else
            Path.DirectorySeparatorChar == '\\' ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
#endif

        public static void DeleteNotExistsMeta(string sourceDirectory, string destinationDirectory, Action<string> progressAction = null)
            => DeleteNotExistsMeta(sourceDirectory, destinationDirectory, progressAction, null);

        internal static void DeleteNotExistsMeta(string sourceDirectory, string destinationDirectory, Action<string> progressAction,
            Action<int> beforeDelete)
        {
            if (!Directory.Exists(sourceDirectory) || !Directory.Exists(destinationDirectory)) return;

            var comparer = PathComparison == StringComparison.OrdinalIgnoreCase ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;
            var directories = Directory.EnumerateDirectories(sourceDirectory, "*", SearchOption.AllDirectories)
                .Select(path => Path.GetRelativePath(sourceDirectory, path)).ToHashSet(comparer);
            var files = Directory.EnumerateFiles(sourceDirectory, "*", SearchOption.AllDirectories)
                .Select(path => Path.GetRelativePath(sourceDirectory, path)).ToHashSet(comparer);
            var obsolete = new List<string>();
            foreach (var path in Directory.EnumerateFiles(destinationDirectory, "*", SearchOption.AllDirectories))
            {
                var relative = Path.GetRelativePath(destinationDirectory, path);
                if (relative.EndsWith(".meta", PathComparison))
                {
                    var asset = relative[..^5];
                    if (files.Contains(asset) || directories.Contains(asset)) continue;
                }
                else if (files.Contains(relative)) continue;
                obsolete.Add(path);
            }
            obsolete.AddRange(Directory.EnumerateDirectories(destinationDirectory, "*", SearchOption.AllDirectories)
                .Where(path => !directories.Contains(Path.GetRelativePath(destinationDirectory, path)))
                .OrderByDescending(path => path.Length));

            beforeDelete?.Invoke(obsolete.Count);
            foreach (var path in obsolete)
            {
                DeleteDirectoryOrFile(path);
                progressAction?.Invoke(path);
            }
        }
        
        public static void DeleteNotExistsWithoutHidden(string sourceDirectory, string destinationDirectory, Action<string, float> progressAction = null)
        {
            if (!Directory.Exists(sourceDirectory) || !Directory.Exists(destinationDirectory)) return;

            var localRelativeDirectories = GetDirectoriesWithoutHidden(sourceDirectory)
                .Select(item => Path.GetRelativePath(sourceDirectory, item).Replace('\\', '/')).ToHashSet();
            var localRelativeFiles = GetFilesWithoutHidden(sourceDirectory)
                .Select(item => Path.GetRelativePath(sourceDirectory, item).Replace('\\', '/')).ToHashSet();

            var desRelativeDirectories = GetDirectoriesWithoutHidden(destinationDirectory)
                .ToDictionary(item => Path.GetRelativePath(destinationDirectory, item).Replace('\\', '/'), item => item);
            var desRelativeFiles = GetFilesWithoutHidden(destinationDirectory)
                .ToDictionary(item => Path.GetRelativePath(destinationDirectory, item).Replace('\\', '/'), item => item);

            int index = 0;
            float len = desRelativeFiles.Count + desRelativeDirectories.Count;
            foreach (var dict in desRelativeFiles)
            {
                if (!localRelativeFiles.Contains(dict.Key)) DeleteDirectoryOrFile(dict.Value);
                progressAction?.Invoke(dict.Value, index++ / len);
            }

            foreach (var dict in desRelativeDirectories)
            {
                if (!localRelativeDirectories.Contains(dict.Key)) DeleteDirectoryOrFile(dict.Value);
                progressAction?.Invoke(dict.Value, index++ / len);
            }
        }

        public static void DeleteNotExistsRelativeFiles(string sourceDirectory, string[] relativeFiles, Action<string, float> progressAction = null)
        {
            if (!Directory.Exists(sourceDirectory)) return;

            var relativeFilesHashSet = relativeFiles.ToHashSet();
            var sourceRelativeFilesDict = GetFilesWithoutHidden(sourceDirectory)
                .ToDictionary(item => Path.GetRelativePath(sourceDirectory, item).Replace('\\', '/'), item => item);
            int index = 0;
            float len = sourceRelativeFilesDict.Count;
            foreach (var dict in sourceRelativeFilesDict)
            {
                if (!relativeFilesHashSet.Contains(dict.Key))
                {
                    DeleteDirectoryOrFile(dict.Value);
                }
                progressAction?.Invoke(dict.Value, index++ / len);
            }
        }
        
        public static string[] GetFilesWithoutHidden(string directory)
        {
            List<string> list = new List<string>();
            void GetList(string dir)
            {
                if (!Directory.Exists(dir)) return;

                string fileName = Path.GetFileName(dir);
                if (fileName.StartsWith(".")) return;

                string[] dirs = Directory.GetDirectories(dir);
                foreach (string item in dirs) GetList(item);

                string[] arr = Directory.GetFiles(dir).Where(item => !item.StartsWith(".")).ToArray();
                list.AddRange(arr);
            }
            GetList(directory);
            return list.ToArray();
        }

        public static string[] GetDirectoriesWithoutHidden(string directory)
        {
            List<string> list = new List<string>();
            void GetList(string dir)
            {
                if (!Directory.Exists(dir)) return;

                string fileName = Path.GetFileName(dir);
                if (fileName.StartsWith(".")) return;

                string[] dirs = Directory.GetDirectories(dir);
                foreach (string item in dirs)
                {
                    list.Add(item);
                    GetList(item);
                }
            }
            GetList(directory);
            return list.ToArray();
        }
        
        public static void CopyFiles(string[] files, string destinationDirectory, bool compareDifferent = false, bool deleteNotExists = false, Action<string, int, int> progressAction = null)
        {
            CreateDirectory(destinationDirectory);

            if (deleteNotExists)
            {
                var directories = Directory.GetDirectories(destinationDirectory, "*", SearchOption.AllDirectories);
                foreach (var directory in directories) DeleteDirectory(directory);
                
                var hash = files.Select(Path.GetFileName).ToHashSet();
                var targetFiles = Directory.GetFiles(destinationDirectory, "*", SearchOption.AllDirectories);
                for (int i = 0; i < targetFiles.Length; i++)
                {
                    var file = targetFiles[i];
                    if (hash.Contains(Path.GetFileName(file))) continue;
                    File.Delete(file);
                }
            }
            
            for (int i = 0; i < files.Length; i++)
            {
                string file = files[i];
                if (string.IsNullOrWhiteSpace(file)) continue;
                
                string toFile = $"{destinationDirectory}/{Path.GetFileName(file)}";
                if (compareDifferent)
                {
                    if (CompareFileLengthAndLastWriteTime(file, toFile)) File.Copy(file, toFile, true);
                }
                else
                {
                    File.Copy(file, toFile, true);
                }
                progressAction?.Invoke(file, i + 1, files.Length);
            }
        }
        public static void CopyFilesCompareFileLengthAndLastWriteTime(string[] files, string destinationDirectory, Action<string, float> progressAction = null)
        {
            CreateDirectory(destinationDirectory);
            float index = 0;
            foreach (string file in files)
            {
                string toFile = $"{destinationDirectory}/{Path.GetFileName(file)}";
                if (CompareFileLengthAndLastWriteTime(file, toFile)) File.Copy(file, toFile, true);
                progressAction?.Invoke(file, index++ / files.Length);
            }
        }
        public static void CopyFilesMD5(string[] files, string destinationDirectory, Action<string, float> progressAction = null)
        {
            CreateDirectory(destinationDirectory);
            float index = 0;
            foreach (string file in files)
            {
                string toFile = $"{destinationDirectory}/{Path.GetFileName(file)}";
                if (!MD5Helper.MD5FileEqual(file, toFile)) File.Copy(file, toFile, true);
                progressAction?.Invoke(file, index++ / files.Length);
            }
        }

    }
}
