using System;
using System.IO;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using EasyFramework.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace EasyFramework.Tests
{
    public class ToolsInstallerTests
    {
        [Test]
        public void InstallMenu_CopiesPackagedToolsBesideAssets()
        {
            var destination = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "EasyFramework.Tools");
            Assume.That(Directory.Exists(destination), Is.False, "The project already has an installed tools directory.");

            var package = PackageInfo.FindForAssembly(typeof(EasyFrameworkMenuItem).Assembly);
            var source = Path.Combine(package.resolvedPath, "Tool~");
            Assert.That(File.Exists(Path.Combine(source, "EasyFramework.Excel", "EasyFramework.Excel.exe")), Is.True);
            Assert.That(File.Exists(Path.Combine(source, "EasyFramework.Excel", "Settings", "#_Settings.xlsx")), Is.True);
            try
            {
                Assert.That(EditorApplication.ExecuteMenuItem("EasyFramework/Editor/Install Tools"), Is.True);
                foreach (var file in Directory.GetFiles(source, "*", SearchOption.AllDirectories))
                {
                    var installedFile = Path.Combine(destination, file.Substring(source.Length + 1));
                    Assert.That(File.Exists(installedFile), Is.True, installedFile);
                    using var hash = SHA256.Create();
                    using var sourceStream = File.OpenRead(file);
                    using var installedStream = File.OpenRead(installedFile);
                    CollectionAssert.AreEqual(hash.ComputeHash(sourceStream), hash.ComputeHash(installedStream), installedFile);
                }
            }
            finally
            {
                if (Directory.Exists(destination)) Directory.Delete(destination, true);
            }
        }

        [Test]
        public void InstallMenu_CancelledOverwritePreservesExistingFiles()
        {
            Assume.That(Application.isBatchMode, Is.True, "The overwrite confirmation requires batch mode.");
            var destination = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "EasyFramework.Tools");
            Assume.That(Directory.Exists(destination), Is.False, "The project already has an installed tools directory.");

            var package = PackageInfo.FindForAssembly(typeof(EasyFrameworkMenuItem).Assembly);
            var sourceSettings = Path.Combine(package.resolvedPath, "Tool~", "EasyFramework.Excel", "Settings", "#_Settings.xlsx");
            var installedSettings = Path.Combine(destination, "EasyFramework.Excel", "Settings", "#_Settings.xlsx");
            var customFile = Path.Combine(destination, "FutureTool", "nested", "custom.txt");
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(installedSettings));
                Directory.CreateDirectory(Path.GetDirectoryName(customFile));
                var oldSettings = File.ReadAllBytes(sourceSettings);
                oldSettings[0] ^= 1;
                File.WriteAllBytes(installedSettings, oldSettings);
                File.SetLastWriteTimeUtc(installedSettings, File.GetLastWriteTimeUtc(sourceSettings));
                File.WriteAllText(customFile, "keep this");

                LogAssert.Expect(LogType.Assert, new Regex("Cancelling DisplayDialog:"));
                Assert.That(EditorApplication.ExecuteMenuItem("EasyFramework/Editor/Install Tools"), Is.True);

                CollectionAssert.AreEqual(oldSettings, File.ReadAllBytes(installedSettings));
                Assert.That(File.ReadAllText(customFile), Is.EqualTo("keep this"));
                Assert.That(File.Exists(Path.Combine(destination, "EasyFramework.Excel", "EasyFramework.Excel.exe")), Is.False);
            }
            finally
            {
                if (Directory.Exists(destination)) Directory.Delete(destination, true);
            }
        }

        [Test]
        public void FileHelper_OverwritesMatchingFilesAndDeletesOtherFiles()
        {
            var root = Path.Combine(Path.GetTempPath(), $"EasyFramework-ToolsInstaller-{Guid.NewGuid():N}");
            var source = Path.Combine(root, "source");
            var destination = Path.Combine(root, "destination");
            var sourceFile = Path.Combine(source, "FutureTool", "nested", "tool.txt");
            var destinationFile = Path.Combine(destination, "FutureTool", "nested", "tool.txt");
            var customFile = Path.Combine(destination, "FutureTool", "nested", "custom.txt");
            var oldToolFile = Path.Combine(destination, "OldTool", "nested", "old.txt");
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(sourceFile));
                Directory.CreateDirectory(Path.GetDirectoryName(destinationFile));
                Directory.CreateDirectory(Path.GetDirectoryName(oldToolFile));
                File.WriteAllText(sourceFile, "new tool");
                File.WriteAllText(destinationFile, "old tool");
                File.SetLastWriteTimeUtc(destinationFile, File.GetLastWriteTimeUtc(sourceFile));
                File.WriteAllText(customFile, "keep this");
                File.WriteAllText(oldToolFile, "old tool");

                FileHelper.CopyDirectory(source, destination, compareDifferent: false, deleteNotExists: true);

                Assert.That(File.ReadAllText(destinationFile), Is.EqualTo("new tool"));
                Assert.That(File.Exists(customFile), Is.False);
                Assert.That(Directory.Exists(Path.Combine(destination, "OldTool")), Is.False);
            }
            finally
            {
                if (Directory.Exists(root)) Directory.Delete(root, true);
            }
        }
    }
}
