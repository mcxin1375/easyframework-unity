#if HYBRIDCLR_PRESENT
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using EasyFramework.HybridCLR;
using NUnit.Framework;

namespace EasyFramework.Tests
{
    public class HybridCLRPreDownloadTests
    {
        private const string EntryCountKey = "EasyFramework.Tests.HybridCLRPreDownloadEntryCount";
        private static readonly string AssemblyName = typeof(HybridCLRPreDownloadTests).Assembly.GetName().Name;
        private static readonly FieldInfo UpdaterInstance = typeof(Singleton<DLCUpdater>)
            .GetField("_instance", BindingFlags.Static | BindingFlags.NonPublic);

        private string _root;
        private DLCUpdater _previousUpdater;
        private EResLoaderMode _previousMode;
        private object _previousEntryCount;
        private TestUpdater _updater;
        private HybridCLRLoadConfig _config;

        [SetUp]
        public void SetUp()
        {
            _root = Path.Combine(Path.GetTempPath(), "EasyFramework-HybridCLR-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_root);
            _previousUpdater = (DLCUpdater)UpdaterInstance.GetValue(null);
            _previousMode = EasyFrameworkSettings.Instance.resLoaderMode;
            EasyFrameworkSettings.Instance.resLoaderMode = EResLoaderMode.HotUpdate;
            _previousEntryCount = AppDomain.CurrentDomain.GetData(EntryCountKey);
            AppDomain.CurrentDomain.SetData(EntryCountKey, 0);

            _config = new HybridCLRLoadConfig
            {
                allDlls = new[] { AssemblyName },
                loadDlls = new[] { AssemblyName },
                stripDlls = new[] { "FakeAOT" },
                enterType = typeof(HybridCLRPreDownloadEntry).FullName,
                enterMethod = nameof(HybridCLRPreDownloadEntry.Enter)
            };
            _updater = new TestUpdater(_root);
            _updater.Add(HybridCLRLoadConfig.FileName, Encoding.UTF8.GetBytes(ConfigHelper.ToJson(_config)));
            _updater.Add("FakeAOT.bytes", Encoding.UTF8.GetBytes("fake AOT metadata"));
            _updater.Add(AssemblyName + ".bytes", File.ReadAllBytes(typeof(HybridCLRPreDownloadTests).Assembly.Location));
            UpdaterInstance.SetValue(null, _updater);
            Assert.That(_updater.InitializeAsync().GetAwaiter().GetResult(), Is.True);
        }

        [TearDown]
        public void TearDown()
        {
            UpdaterInstance.SetValue(null, _previousUpdater);
            EasyFrameworkSettings.Instance.resLoaderMode = _previousMode;
            AppDomain.CurrentDomain.SetData(EntryCountKey, _previousEntryCount);
            if (Directory.Exists(_root)) Directory.Delete(_root, true);
        }

        [Test]
        public void Player_DefaultPreDownload_LoadsWithoutEntering_AndEnterReusesLoadedContent()
        {
            var manager = CreatePlayerManager();

            Assert.That(manager.PreDownloadAsync().GetAwaiter().GetResult(), Is.True);
            Assert.That(manager.HasLoadedAssembly(AssemblyName), Is.True);
            Assert.That(manager.LoadAssemblies.Count, Is.EqualTo(1));
            Assert.That(EntryCount, Is.Zero);
            AssertDownloadedFiles();

            foreach (var path in Directory.GetFiles(_root)) File.Delete(path);
            _updater.FailDownloads = true;
            Assert.That(manager.EnterAsync().GetAwaiter().GetResult(), Is.EqualTo(IHybridCLRManager.EResult.Success));
            Assert.That(manager.EnterAsync().GetAwaiter().GetResult(), Is.EqualTo(IHybridCLRManager.EResult.Success));
            Assert.That(manager.LoadAssemblies.Count, Is.EqualTo(1));
            Assert.That(EntryCount, Is.EqualTo(1));
        }

        [Test]
        public void Player_DownloadOnly_DoesNotLoadOrEnter_ButCanEnterLater()
        {
            var manager = CreatePlayerManager();

            Assert.That(manager.PreDownloadAsync(false).GetAwaiter().GetResult(), Is.True);
            Assert.That(manager.LoadAssemblies, Is.Empty);
            Assert.That(EntryCount, Is.Zero);
            AssertDownloadedFiles();

            File.Delete(_updater.GetFilePath("FakeAOT.bytes"));
            _updater.FailedResource = "FakeAOT.bytes";
            Assert.That(manager.EnterAsync().GetAwaiter().GetResult(), Is.EqualTo(IHybridCLRManager.EResult.DownloadError));
            Assert.That(EntryCount, Is.Zero);

            _updater.FailedResource = null;
            Assert.That(manager.EnterAsync().GetAwaiter().GetResult(), Is.EqualTo(IHybridCLRManager.EResult.Success));
            Assert.That(manager.HasLoadedAssembly(AssemblyName), Is.True);
            Assert.That(EntryCount, Is.EqualTo(1));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Player_FailedDownload_CanRetryWithoutEntering(bool preLoadAssemblies)
        {
            var manager = CreatePlayerManager();
            _updater.FailedResource = AssemblyName + ".bytes";

            Assert.That(manager.PreDownloadAsync(preLoadAssemblies).GetAwaiter().GetResult(), Is.False);
            Assert.That(manager.LoadAssemblies, Is.Empty);
            Assert.That(EntryCount, Is.Zero);

            _updater.FailedResource = null;
            Assert.That(manager.PreDownloadAsync(preLoadAssemblies).GetAwaiter().GetResult(), Is.True);
            Assert.That(manager.HasLoadedAssembly(AssemblyName), Is.EqualTo(preLoadAssemblies));
            Assert.That(EntryCount, Is.Zero);
            Assert.That(manager.EnterAsync().GetAwaiter().GetResult(), Is.EqualTo(IHybridCLRManager.EResult.Success));
            Assert.That(EntryCount, Is.EqualTo(1));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Editor_PreDownload_ChecksAssembliesWithoutEntering(bool preLoadAssemblies)
        {
            var manager = CreateEditorManager();

            Assert.That(manager.PreDownloadAsync(preLoadAssemblies).GetAwaiter().GetResult(), Is.True);
            Assert.That(manager.HasLoadedAssembly(AssemblyName), Is.EqualTo(preLoadAssemblies));
            Assert.That(EntryCount, Is.Zero);

            Assert.That(manager.EnterAsync().GetAwaiter().GetResult(), Is.EqualTo(IHybridCLRManager.EResult.Success));
            Assert.That(manager.HasLoadedAssembly(AssemblyName), Is.True);
            Assert.That(EntryCount, Is.EqualTo(1));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Editor_PreDownload_ReturnsFalseWhenAssemblyIsMissing(bool preLoadAssemblies)
        {
            _config.allDlls = _config.loadDlls = new[] { "MissingHybridCLRTestAssembly" };
            var manager = CreateEditorManager();

            Assert.That(manager.PreDownloadAsync(preLoadAssemblies).GetAwaiter().GetResult(), Is.False);
            Assert.That(manager.LoadAssemblies, Is.Empty);
            Assert.That(EntryCount, Is.Zero);
        }

        private static int EntryCount => (int)AppDomain.CurrentDomain.GetData(EntryCountKey);

        private static IHybridCLRManager CreatePlayerManager()
        {
            var type = typeof(IHybridCLRManager).Assembly.GetType("EasyFramework.HybridCLR.HybridCLRManager");
            return (IHybridCLRManager)Activator.CreateInstance(type, true);
        }

        private HybridCLREditorManager CreateEditorManager()
        {
            var manager = new HybridCLREditorManager();
            typeof(HybridCLREditorManager).GetField("<Config>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(manager, _config);
            return manager;
        }

        private void AssertDownloadedFiles()
        {
            Assert.That(File.Exists(_updater.GetFilePath(HybridCLRLoadConfig.FileName)), Is.True);
            Assert.That(File.Exists(_updater.GetFilePath("FakeAOT.bytes")), Is.True);
            Assert.That(File.Exists(_updater.GetFilePath(AssemblyName + ".bytes")), Is.True);
        }

        private sealed class TestUpdater : DLCUpdater
        {
            private readonly List<HashFileInfo> _files = new();
            private readonly Dictionary<string, byte[]> _contents = new();
            private readonly Dictionary<string, string> _resources = new();

            public bool FailDownloads;
            public string FailedResource;

            public TestUpdater(string root) : base(root) { }
            protected override string VersionUid => "hybridclr-test";
            protected override string ServerUrl => "https://example.invalid/dlc";

            public void Add(string resource, byte[] content)
            {
                using var md5 = MD5.Create();
                var hash = BitConverter.ToString(md5.ComputeHash(content)).Replace("-", "").ToLowerInvariant();
                var fileName = hash + Path.GetExtension(resource);
                _files.Add(new HashFileInfo { resName = resource, fileName = fileName, length = content.Length });
                _contents[fileName] = content;
                _resources[fileName] = resource;
            }

            protected override ETask<string> LoadTextAsync(string url) => ETask.FromResult(
                ConfigHelper.ToJson(new DLCVersionInfo { uid = VersionUid, hashFiles = _files.ToArray() }));

            protected override ETask<bool> DownloadFileAsync(string url, string file, IHttpReceiver receiver)
            {
                var name = Path.GetFileName(new Uri(url).AbsolutePath);
                if (FailDownloads || _resources[name] == FailedResource) return ETask.FromResult(false);
                File.WriteAllBytes(file, _contents[name]);
                return ETask.FromResult(true);
            }
        }
    }

    public static class HybridCLRPreDownloadEntry
    {
        public static void Enter()
        {
            const string key = "EasyFramework.Tests.HybridCLRPreDownloadEntryCount";
            AppDomain.CurrentDomain.SetData(key, (int)AppDomain.CurrentDomain.GetData(key) + 1);
        }
    }
}
#endif
