using System;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using EasyFramework.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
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
            Assert.That(File.Exists(Path.Combine(source, "EasyFramework.Excel", "EasyFramework.Excel.Config.json")), Is.True);
            Assert.That(File.Exists(Path.Combine(source, "EasyFramework.Excel", "#Template.xlsx")), Is.True);
            Assert.That(Directory.Exists(Path.Combine(source, "EasyFramework.Excel", "Settings")), Is.False);
            Assert.That(File.Exists(Path.Combine(source, "EasyFramework.SSH", "EasyFramework.SSH.exe")), Is.True);
            Assert.That(File.Exists(Path.Combine(source, "EasyFramework.SSH", "EasyFramework.SSH.Config.json")), Is.True);
            Assert.That(File.Exists(Path.Combine(source, "EasyFramework.SSH", "EasyFramework.SSH.Config.example.json")), Is.True);
            try
            {
                Assert.That(EditorApplication.ExecuteMenuItem("EasyFramework/Editor/Install Tools~"), Is.True);
                foreach (var tool in Directory.GetDirectories(source))
                foreach (var file in Directory.GetFiles(tool, "*", SearchOption.AllDirectories))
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
        public void InstallMenu_InstallsMissingExecutableAndPreservesExistingConfig()
        {
            var destination = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "EasyFramework.Tools");
            Assume.That(Directory.Exists(destination), Is.False, "The project already has an installed tools directory.");

            var package = PackageInfo.FindForAssembly(typeof(EasyFrameworkMenuItem).Assembly);
            var sourceSettings = Path.Combine(package.resolvedPath, "Tool~", "EasyFramework.Excel", "EasyFramework.Excel.Config.json");
            var installedSettings = Path.Combine(destination, "EasyFramework.Excel", "EasyFramework.Excel.Config.json");
            var customFile = Path.Combine(destination, "FutureTool", "nested", "custom.txt");
            var sshConfig = Path.Combine(destination, "EasyFramework.SSH", "EasyFramework.SSH.Config.json");
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(installedSettings));
                Directory.CreateDirectory(Path.GetDirectoryName(customFile));
                Directory.CreateDirectory(Path.GetDirectoryName(sshConfig));
                File.WriteAllText(sshConfig, "existing SSH settings");
                var oldSettings = File.ReadAllBytes(sourceSettings);
                oldSettings[0] ^= 1;
                File.WriteAllBytes(installedSettings, oldSettings);
                File.SetLastWriteTimeUtc(installedSettings, File.GetLastWriteTimeUtc(sourceSettings));
                File.WriteAllText(customFile, "keep this");

                Assert.That(EditorApplication.ExecuteMenuItem("EasyFramework/Editor/Install Tools~"), Is.True);

                CollectionAssert.AreEqual(oldSettings, File.ReadAllBytes(installedSettings));
                Assert.That(File.ReadAllText(customFile), Is.EqualTo("keep this"));
                Assert.That(File.ReadAllText(sshConfig), Is.EqualTo("existing SSH settings"));
                Assert.That(File.Exists(Path.Combine(destination, "EasyFramework.SSH", "EasyFramework.SSH.Config.example.json")), Is.True);
                Assert.That(File.Exists(Path.Combine(destination, "EasyFramework.Excel", "EasyFramework.Excel.exe")), Is.True);
            }
            finally
            {
                if (Directory.Exists(destination)) Directory.Delete(destination, true);
            }
        }

        [Test]
        public void InstallTools_UpdatesChangedExecutablesAndPreservesExistingFiles()
        {
            var root = Path.Combine(Path.GetTempPath(), $"EasyFramework-ToolGroups-{Guid.NewGuid():N}");
            var source = Path.Combine(root, "source");
            var destination = Path.Combine(root, "destination");
            try
            {
                Directory.CreateDirectory(Path.Combine(source, "ExistingTool"));
                Directory.CreateDirectory(Path.Combine(source, "NewTool", "nested"));
                Directory.CreateDirectory(Path.Combine(destination, "ExistingTool"));
                Directory.CreateDirectory(Path.Combine(destination, "OtherTool"));
                File.WriteAllText(Path.Combine(source, "ExistingTool", "tool.exe"), "new version");
                File.WriteAllText(Path.Combine(source, "ExistingTool", "tool.Config.json"), "default settings");
                File.WriteAllText(Path.Combine(source, "ExistingTool", "missing.txt"), "installed");
                File.WriteAllText(Path.Combine(source, "NewTool", "nested", "tool.txt"), "installed");
                File.WriteAllText(Path.Combine(source, "root.txt"), "not a tool");
                File.WriteAllText(Path.Combine(destination, "ExistingTool", "tool.exe"), "old version");
                File.WriteAllText(Path.Combine(destination, "ExistingTool", "tool.Config.json"), "custom settings");
                File.WriteAllText(Path.Combine(destination, "OtherTool", "keep.txt"), "keep");

                var install = typeof(EasyFrameworkEditorMenuItem).GetMethod("InstallToolDirectories", BindingFlags.NonPublic | BindingFlags.Static);
                install.Invoke(null, new object[] { source, destination });
                Assert.That(File.ReadAllText(Path.Combine(destination, "ExistingTool", "tool.exe")), Is.EqualTo("new version"));
                Assert.That(File.ReadAllText(Path.Combine(destination, "ExistingTool", "tool.Config.json")), Is.EqualTo("custom settings"));
                Assert.That(File.ReadAllText(Path.Combine(destination, "ExistingTool", "missing.txt")), Is.EqualTo("installed"));
                Assert.That(File.ReadAllText(Path.Combine(destination, "NewTool", "nested", "tool.txt")), Is.EqualTo("installed"));
                Assert.That(File.ReadAllText(Path.Combine(destination, "OtherTool", "keep.txt")), Is.EqualTo("keep"));
                Assert.That(File.Exists(Path.Combine(destination, "root.txt")), Is.False);

                var executable = Path.Combine(destination, "ExistingTool", "tool.exe");
                var oldTime = DateTime.UtcNow.AddDays(-2);
                File.SetLastWriteTimeUtc(executable, oldTime);
                install.Invoke(null, new object[] { source, destination });
                Assert.That(File.GetLastWriteTimeUtc(executable), Is.EqualTo(oldTime).Within(TimeSpan.FromSeconds(1)));
            }
            finally
            {
                if (Directory.Exists(root)) Directory.Delete(root, true);
            }
        }

        [Test]
        public void InstallTools_UpdatesDifferentExecutableVersions()
        {
            Assume.That(Application.platform, Is.EqualTo(RuntimePlatform.WindowsEditor));
            var root = Path.Combine(Path.GetTempPath(), $"EasyFramework-ToolVersion-{Guid.NewGuid():N}");
            var source = Path.Combine(root, "source", "Tool");
            var destination = Path.Combine(root, "destination");
            var target = Path.Combine(destination, "Tool", "tool.exe");
            var package = PackageInfo.FindForAssembly(typeof(EasyFrameworkEditorMenuItem).Assembly);
            var packaged = Path.Combine(package.resolvedPath, "Tool~", "EasyFramework.SSH", "EasyFramework.SSH.exe");
            var systemProgram = Path.Combine(Environment.SystemDirectory, "cmd.exe");
            try
            {
                Directory.CreateDirectory(source);
                Directory.CreateDirectory(Path.GetDirectoryName(target));
                File.Copy(packaged, Path.Combine(source, "tool.exe"));
                File.Copy(systemProgram, target);
                var newVersion = System.Diagnostics.FileVersionInfo.GetVersionInfo(packaged).FileVersion;
                var oldVersion = System.Diagnostics.FileVersionInfo.GetVersionInfo(target).FileVersion;
                Assert.That(oldVersion, Is.Not.EqualTo(newVersion));

                typeof(EasyFrameworkEditorMenuItem).GetMethod("InstallToolDirectories", BindingFlags.NonPublic | BindingFlags.Static)
                    .Invoke(null, new object[] { Path.Combine(root, "source"), destination });

                Assert.That(System.Diagnostics.FileVersionInfo.GetVersionInfo(target).FileVersion, Is.EqualTo(newVersion));
                using var hash = SHA256.Create();
                using var sourceStream = File.OpenRead(packaged);
                using var installedStream = File.OpenRead(target);
                CollectionAssert.AreEqual(hash.ComputeHash(sourceStream), hash.ComputeHash(installedStream));
            }
            finally
            {
                if (Directory.Exists(root)) Directory.Delete(root, true);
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
