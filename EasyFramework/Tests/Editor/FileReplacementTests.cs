using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using NUnit.Framework;
using EasyFramework.Editor;

namespace EasyFramework.Tests
{
    public class FileReplacementTests
    {
        private string _root;
        private readonly List<string> _temporaryPaths = new();

        [SetUp]
        public void SetUp()
        {
            _root = Path.Combine(Path.GetTempPath(), "EasyFrameworkFileReplacement-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_root);
            _temporaryPaths.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_root)) Directory.Delete(_root, true);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Import_PreservesPairedMetaAndHonorsDeleteDiff(bool deleteDiff)
        {
            var from = Directory.CreateDirectory(Path.Combine(_root, "in")).FullName;
            var to = Directory.CreateDirectory(Path.Combine(_root, "out")).FullName;
            Directory.CreateDirectory(Path.Combine(from, "sprites"));
            File.WriteAllText(Path.Combine(from, "sprites/icon.png"), "new");
            File.WriteAllText(Path.Combine(from, "sprites/icon.png.meta"), "guid: different-source-icon");
            File.WriteAllText(Path.Combine(from, "sprites.meta"), "guid: different-source-folder");
            File.WriteAllText(Path.Combine(from, "sprites/new.png"), "new");
            File.WriteAllText(Path.Combine(from, "sprites/new.png.meta"), "guid: added");
            File.WriteAllText(Path.Combine(from, "paint.metal.png"), "paint");
            Directory.CreateDirectory(Path.Combine(to, "sprites"));
            File.WriteAllText(Path.Combine(to, "sprites/icon.png.meta"), "guid: icon");
            File.WriteAllText(Path.Combine(to, "sprites.meta"), "guid: folder");
            File.WriteAllText(Path.Combine(to, "paint.metal.png.meta"), "guid: paint");
            File.WriteAllText(Path.Combine(to, "unused.asset"), "extra");
            File.WriteAllText(Path.Combine(to, "unused.asset.meta"), "guid: unused");
            var sawPreview = false;
            void OnLog(string message, string stack, UnityEngine.LogType type)
            {
                if (message == $"ImportRes 即将清理 {to} 下的 2 项文件和目录。")
                    sawPreview = File.Exists(Path.Combine(to, "unused.asset"));
            }

            UnityEngine.Application.logMessageReceived += OnLog;
            try
            {
                Import(new ResImporterSettings.ResImporterConfig { from = from, to = to, deleteDiff = deleteDiff });
                Assert.That(sawPreview, Is.EqualTo(deleteDiff));
                Assert.That(File.ReadAllText(Path.Combine(to, "sprites/icon.png")), Is.EqualTo("new"));
                Assert.That(File.ReadAllText(Path.Combine(to, "sprites/icon.png.meta")), Is.EqualTo("guid: icon"));
                Assert.That(File.ReadAllText(Path.Combine(to, "sprites.meta")), Is.EqualTo("guid: folder"));
                Assert.That(File.ReadAllText(Path.Combine(to, "sprites/new.png.meta")), Is.EqualTo("guid: added"));
                Assert.That(File.ReadAllText(Path.Combine(to, "paint.metal.png.meta")), Is.EqualTo("guid: paint"));
                Assert.That(File.Exists(Path.Combine(to, "unused.asset")), Is.EqualTo(!deleteDiff));
                Assert.That(File.Exists(Path.Combine(to, "unused.asset.meta")), Is.EqualTo(!deleteDiff));
            }
            finally { UnityEngine.Application.logMessageReceived -= OnLog; }
        }

        [TestCase("input", "input/./")]
        [TestCase("input", "input/export")]
        [TestCase("input/raw", "input")]
        [TestCase("input", "first/../first/output")]
        [TestCase("first/output", "input")]
        [TestCase("input", "first/source/nested")]
        public void Import_RejectsOverlappingDirectoriesBeforeAnyCopy(string from, string to)
        {
            var first = new ResImporterSettings.ResImporterConfig
            {
                from = Path.Combine(_root, "first/source"),
                to = Path.Combine(_root, "first/output")
            };
            var second = new ResImporterSettings.ResImporterConfig
            {
                from = Path.Combine(_root, from),
                to = Path.Combine(_root, to)
            };
            Directory.CreateDirectory(first.from);
            Directory.CreateDirectory(second.from);
            File.WriteAllText(Path.Combine(first.from, "sentinel.txt"), "new");
            var source = Path.Combine(second.from, "keep.txt");
            File.WriteAllText(source, "keep");

            Assert.Throws<ArgumentException>(() => Import(first, second));
            Assert.That(File.Exists(Path.Combine(first.to, "sentinel.txt")), Is.False);
            Assert.That(File.ReadAllText(source), Is.EqualTo("keep"));
        }

        [Test]
        public void Import_CaseOnlyChange_PreservesAssetAndMetaOnCaseInsensitiveVolumes()
        {
            var from = Directory.CreateDirectory(Path.Combine(_root, "Art")).FullName;
            var to = Directory.CreateDirectory(Path.Combine(_root, "ArtBackup")).FullName;
            File.WriteAllText(Path.Combine(from, "icon.png"), "new");
            File.WriteAllText(Path.Combine(to, "Icon.png"), "old data");
            File.WriteAllText(Path.Combine(to, "Icon.png.meta"), "guid: existing");
            var ignoreCase = File.Exists(Path.Combine(to, "icon.png"));
            Import(new ResImporterSettings.ResImporterConfig { from = from, to = to });
            Assert.That(File.ReadAllText(Path.Combine(to, "icon.png")), Is.EqualTo("new"));
            if (ignoreCase) Assert.That(File.ReadAllText(Path.Combine(to, "Icon.png.meta")), Is.EqualTo("guid: existing"));
            else Assert.That(File.Exists(Path.Combine(to, "Icon.png.meta")), Is.False);
        }

        [Test]
        public void CopyDirectory_StillCopiesMetaLikeAnyOtherFile()
        {
            var from = CreateDirectory("in", "asset.meta", "guid: new");
            var to = CreateDirectory("out", "asset.meta", "guid: old");
            FileHelper.CopyDirectory(from, to, false, false);
            Assert.That(File.ReadAllText(Path.Combine(to, "asset.meta")), Is.EqualTo("guid: new"));
        }

        private static void Import(params ResImporterSettings.ResImporterConfig[] mappings)
        {
            var settings = UnityEngine.ScriptableObject.CreateInstance<ResImporterSettings>();
            try
            {
                settings.resImporterConfigs = mappings;
                ((IToolEvent<AssetImporter>)settings).OnExecute();
            }
            finally { UnityEngine.Object.DestroyImmediate(settings); }
        }

        [Test]
        public void CopyFilesMD5_CopiesMissingAndChangedFilesAndPreservesUnchangedOnes()
        {
            var file = CreateFile("sample.txt", "first");
            var directory = Path.Combine(_root, "output");
            var copy = Path.Combine(directory, "sample.txt");
            FileHelper.CopyFilesMD5(new[] { file }, directory);
            Assert.That(File.ReadAllText(copy), Is.EqualTo("first"));

            File.SetLastWriteTimeUtc(copy, new System.DateTime(2020, 1, 1, 0, 0, 0, System.DateTimeKind.Utc));
            var stamp = File.GetLastWriteTimeUtc(copy);
            FileHelper.CopyFilesMD5(new[] { file }, directory);
            Assert.That(File.GetLastWriteTimeUtc(copy), Is.EqualTo(stamp));

            File.WriteAllText(file, "other");
            FileHelper.CopyFilesMD5(new[] { file }, directory);
            Assert.That(File.ReadAllText(copy), Is.EqualTo("other"));
        }

        [Test]
        public void TemporaryPath_IsUniqueAndBesideItsDestination()
        {
            var target = Path.Combine(_root, "new-parent", "LatestVersion.json");
            var first = FileHelper.CreateTempPath(target);
            var second = FileHelper.CreateTempPath(target);

            Assert.That(Path.GetDirectoryName(first), Is.EqualTo(Path.GetDirectoryName(target)));
            Assert.That(Path.GetDirectoryName(second), Is.EqualTo(Path.GetDirectoryName(target)));
            Assert.That(first, Is.Not.EqualTo(second));
            Assert.That(File.Exists(first), Is.False);
            Assert.That(Directory.Exists(first), Is.False);
            Assert.That(File.Exists(target), Is.False);
        }

        [Test]
        public void PreparedDirectoryAndFile_ArePublishedTogetherWithoutKeepingBackups()
        {
            var directory = CreateDirectory("bundles", "old.ab", "old bundle");
            var file = CreateFile("LatestVersion.json", "old version");
            var newDirectory = PrepareDirectory(directory, "new.ab", "new bundle");
            var newFile = PrepareFile(file, "new version");

            Assert.That(File.ReadAllText(Path.Combine(directory, "old.ab")), Is.EqualTo("old bundle"));
            Assert.That(File.ReadAllText(file), Is.EqualTo("old version"));
            FileHelper.ReplacePathsFromTemp(new[] { (newDirectory, directory), (newFile, file) });

            Assert.That(File.ReadAllText(Path.Combine(directory, "new.ab")), Is.EqualTo("new bundle"));
            Assert.That(File.Exists(Path.Combine(directory, "old.ab")), Is.False);
            Assert.That(File.ReadAllText(file), Is.EqualTo("new version"));
            AssertOnlyTargetsAndOwnedTemporaryPaths(directory, file);
        }

        [Test]
        public void NewDirectoryAndFile_CanBePublishedWithoutPreviousOutputs()
        {
            var directory = Path.Combine(_root, "bundles");
            var file = Path.Combine(_root, "LatestVersion.json");
            var newDirectory = PrepareDirectory(directory, "new.ab", "new bundle");
            var newFile = PrepareFile(file, "new version");

            FileHelper.ReplacePathsFromTemp(new[] { (newDirectory, directory), (newFile, file) });

            Assert.That(File.ReadAllText(Path.Combine(directory, "new.ab")), Is.EqualTo("new bundle"));
            Assert.That(File.ReadAllText(file), Is.EqualTo("new version"));
            AssertOnlyTargetsAndOwnedTemporaryPaths(directory, file);
        }

        [Test]
        [Platform("Win")]
        public void LockedLaterFile_RestoresPreviouslyReplacedDirectoryAndMetadata()
        {
            var directory = CreateDirectory("bundles", "old.ab", "old bundle");
            var history = CreateFile("DLCBuilderVersionList.json", "old history");
            var latest = CreateFile("LatestVersion.json", "old version");
            var newDirectory = PrepareDirectory(directory, "new.ab", "new bundle");
            var newHistory = PrepareFile(history, "new history");
            var newLatest = PrepareFile(latest, "new version");

            using (new FileStream(latest, FileMode.Open, FileAccess.Read, FileShare.Read))
                Assert.Throws<IOException>(() => FileHelper.ReplacePathsFromTemp(new[]
                {
                    (newDirectory, directory), (newHistory, history), (newLatest, latest)
                }));

            Assert.That(File.ReadAllText(Path.Combine(directory, "old.ab")), Is.EqualTo("old bundle"));
            Assert.That(File.Exists(Path.Combine(directory, "new.ab")), Is.False);
            Assert.That(File.ReadAllText(history), Is.EqualTo("old history"));
            Assert.That(File.ReadAllText(latest), Is.EqualTo("old version"));
            Assert.That(File.Exists(newLatest), Is.True, "The caller still owns a temporary file that was never installed.");
            AssertOnlyTargetsAndOwnedTemporaryPaths(directory, history, latest);
        }

        [Test]
        [Platform("Win")]
        public void FailedGroup_RemovesNewOutputThatHadNoPreviousVersion()
        {
            var directory = Path.Combine(_root, "new-version");
            var latest = CreateFile("LatestVersion.json", "old version");
            var newDirectory = PrepareDirectory(directory, "new.ab", "new bundle");
            var newLatest = PrepareFile(latest, "new version");

            using (new FileStream(latest, FileMode.Open, FileAccess.Read, FileShare.Read))
                Assert.Throws<IOException>(() => FileHelper.ReplacePathsFromTemp(new[] { (newDirectory, directory), (newLatest, latest) }));

            Assert.That(Directory.Exists(directory), Is.False);
            Assert.That(File.ReadAllText(latest), Is.EqualTo("old version"));
            AssertOnlyTargetsAndOwnedTemporaryPaths(latest);
        }

        [Test]
        public void MissingTemporaryOutput_IsRejectedBeforeReplacingOtherOutputs()
        {
            var first = CreateFile("first.json", "old first");
            var second = CreateFile("second.json", "old second");
            var newFirst = PrepareFile(first, "new first");
            var missing = FileHelper.CreateTempPath(second);

            Assert.Throws<IOException>(() => FileHelper.ReplacePathsFromTemp(new[] { (newFirst, first), (missing, second) }));

            Assert.That(File.ReadAllText(first), Is.EqualTo("old first"));
            Assert.That(File.ReadAllText(second), Is.EqualTo("old second"));
            Assert.That(File.ReadAllText(newFirst), Is.EqualTo("new first"));
            AssertOnlyTargetsAndOwnedTemporaryPaths(first, second);
        }

        [Test]
        public void FileCannotReplaceDirectory_AndItsExistingContentsSurvive()
        {
            var directory = CreateDirectory("LatestVersion.json", "business.txt", "preserve");
            var temporary = PrepareFile(directory, "new version");

            Assert.Throws<IOException>(() => FileHelper.ReplacePathsFromTemp(new[] { (temporary, directory) }));

            Assert.That(File.ReadAllText(Path.Combine(directory, "business.txt")), Is.EqualTo("preserve"));
            Assert.That(File.ReadAllText(temporary), Is.EqualTo("new version"));
            AssertOnlyTargetsAndOwnedTemporaryPaths(directory);
        }

        [Test]
        public void DirectoryCannotReplaceFile_AndItsExistingContentsSurvive()
        {
            var file = CreateFile("bundles", "preserve");
            var temporary = PrepareDirectory(file, "new.ab", "new bundle");

            Assert.Throws<IOException>(() => FileHelper.ReplacePathsFromTemp(new[] { (temporary, file) }));

            Assert.That(File.ReadAllText(file), Is.EqualTo("preserve"));
            Assert.That(File.ReadAllText(Path.Combine(temporary, "new.ab")), Is.EqualTo("new bundle"));
            AssertOnlyTargetsAndOwnedTemporaryPaths(file);
        }

        [Test]
        public void DuplicateTargets_AreRejectedBeforeAnyReplacement()
        {
            var file = CreateFile("LatestVersion.json", "old version");
            var first = PrepareFile(file, "first version");
            var second = PrepareFile(file, "second version");

            Assert.Throws<IOException>(() => FileHelper.ReplacePathsFromTemp(new[] { (first, file), (second, file) }));

            Assert.That(File.ReadAllText(file), Is.EqualTo("old version"));
            Assert.That(File.ReadAllText(first), Is.EqualTo("first version"));
            Assert.That(File.ReadAllText(second), Is.EqualTo("second version"));
            AssertOnlyTargetsAndOwnedTemporaryPaths(file);
        }

        [Test]
        [Platform("Win")]
        public void SeparateSuccessfulCalls_AreUnaffectedByALaterFailedCall()
        {
            var bundle = CreateFile("bundle.ab", "old bundle");
            FileHelper.ReplacePathsFromTemp(new[] { (PrepareFile(bundle, "first bundle"), bundle) });
            FileHelper.ReplacePathsFromTemp(new[] { (PrepareFile(bundle, "second bundle"), bundle) });
            var latest = CreateFile("LatestVersion.json", "old version");
            var newLatest = PrepareFile(latest, "new version");

            using (new FileStream(latest, FileMode.Open, FileAccess.Read, FileShare.Read))
                Assert.Throws<IOException>(() => FileHelper.ReplacePathsFromTemp(new[] { (newLatest, latest) }));

            Assert.That(File.ReadAllText(bundle), Is.EqualTo("second bundle"));
            Assert.That(File.ReadAllText(latest), Is.EqualTo("old version"));
            AssertOnlyTargetsAndOwnedTemporaryPaths(bundle, latest);
        }

        [Test]
        public void SuccessfulPublication_RemovesExplicitlySelectedHistoricalDirectories()
        {
            var latest = CreateFile("LatestVersion.json", "old version");
            var historical = CreateDirectory("old-version", "bundle.ab", "old bundle");
            var newLatest = PrepareFile(latest, "new version");

            FileHelper.ReplacePathsFromTemp(new[] { (newLatest, latest) }, new[] { historical });

            Assert.That(File.ReadAllText(latest), Is.EqualTo("new version"));
            Assert.That(Directory.Exists(historical), Is.False);
            AssertOnlyTargetsAndOwnedTemporaryPaths(latest);
        }

        [Test]
        [Platform("Win")]
        public void LockedHistoricalDirectory_RestoresEarlierRemovalAndPublication()
        {
            var latest = CreateFile("LatestVersion.json", "old version");
            var historical = CreateDirectory("old-version", "bundle.ab", "old bundle");
            var locked = CreateDirectory("locked-version", "bundle.ab", "locked bundle");
            var newLatest = PrepareFile(latest, "new version");

            // A directory handle without FILE_SHARE_DELETE makes its rename fail after the preceding removals.
            using (var directoryHandle = CreateFileW(locked, 0x80000000, 3, IntPtr.Zero, 3, 0x02000000, IntPtr.Zero))
            {
                Assert.That(directoryHandle.IsInvalid, Is.False, "Could not lock historical directory: " + Marshal.GetLastWin32Error());
                Assert.Throws<IOException>(() => FileHelper.ReplacePathsFromTemp(new[] { (newLatest, latest) }, new[] { historical, locked }));
            }

            Assert.That(File.ReadAllText(latest), Is.EqualTo("old version"));
            Assert.That(File.ReadAllText(Path.Combine(historical, "bundle.ab")), Is.EqualTo("old bundle"));
            Assert.That(File.ReadAllText(Path.Combine(locked, "bundle.ab")), Is.EqualTo("locked bundle"));
            AssertOnlyTargetsAndOwnedTemporaryPaths(latest, historical, locked);
        }

        private string CreateDirectory(string name, string file, string content)
        {
            var directory = Path.Combine(_root, name);
            Directory.CreateDirectory(directory);
            File.WriteAllText(Path.Combine(directory, file), content);
            return directory;
        }

        private string CreateFile(string name, string content)
        {
            var file = Path.Combine(_root, name);
            File.WriteAllText(file, content);
            return file;
        }

        private string PrepareFile(string target, string content)
        {
            var temporary = FileHelper.CreateTempPath(target);
            _temporaryPaths.Add(temporary);
            File.WriteAllText(temporary, content);
            return temporary;
        }

        private string PrepareDirectory(string target, string file, string content)
        {
            var temporary = FileHelper.CreateTempPath(target);
            _temporaryPaths.Add(temporary);
            Directory.CreateDirectory(temporary);
            File.WriteAllText(Path.Combine(temporary, file), content);
            return temporary;
        }

        private void AssertOnlyTargetsAndOwnedTemporaryPaths(params string[] targets)
        {
            var expected = targets.Concat(_temporaryPaths).Where(path => File.Exists(path) || Directory.Exists(path)).ToArray();
            CollectionAssert.AreEquivalent(expected, Directory.GetFileSystemEntries(_root), "Restored or successful replacement must not retain backup paths.");
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern SafeFileHandle CreateFileW(string fileName, uint desiredAccess, uint shareMode,
            IntPtr securityAttributes, uint creationDisposition, uint flagsAndAttributes, IntPtr templateFile);
    }
}
