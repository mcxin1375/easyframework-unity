using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using EasyFramework.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace EasyFramework.Tests
{
    public class BuildLifecycleTests
    {
        private string _assetPath;
        private ToolVersion _assetVersion;
        private string _assetVersionFile;
        private byte[] _assetVersionBytes;
        private bool _applyAppSettings;

        [SetUp]
        public void SetUp()
        {
            BuildLifecycleTestExtension.Calls.Clear();
            BuildLifecycleTestExtension.FailurePhase = null;
            _applyAppSettings = PlayerBuilderSettings.Instance.applyAppSettings;
            PlayerBuilderSettings.Instance.applyAppSettings = false;
            ToolExtension<IPlayerBuilderHandler>.Refresh();
            _assetVersion = new ToolVersion();
            _assetVersion.SetToolVersion(AssetBuilder.Instance.Version);
            _assetVersionFile = Path.Combine(AssetBuilder.Instance.ToolsPlatformPath, ToolVersion.FileName);
            _assetVersionBytes = File.Exists(_assetVersionFile) ? File.ReadAllBytes(_assetVersionFile) : null;
            _assetPath = "Assets/__EasyFrameworkBuildLifecycle_" + Guid.NewGuid().ToString("N") + ".asset";
            var extension = ScriptableObject.CreateInstance<BuildLifecycleTestExtension>();
            AssetDatabase.CreateAsset(extension, _assetPath);
        }

        [TearDown]
        public void TearDown()
        {
            BuildLifecycleTestExtension.FailurePhase = null;
            BuildLifecycleTestExtension.Calls.Clear();
            AssetDatabase.DeleteAsset(_assetPath);
            PlayerBuilderSettings.Instance.applyAppSettings = _applyAppSettings;
            ToolExtension<IPlayerBuilderHandler>.Refresh();
            AssetBuilder.Instance.Version.SetToolVersion(_assetVersion);
            if (_assetVersionBytes == null)
            {
                if (File.Exists(_assetVersionFile)) File.Delete(_assetVersionFile);
            }
            else
            {
                File.WriteAllBytes(_assetVersionFile, _assetVersionBytes);
            }
            ToolExtension<IToolEvent<AssetBuilder>>.Refresh();
            ToolExtension<IToolEvent<PlayerBuilder>>.Refresh();
        }

        [TestCase("Asset.Before", new[] { "Asset.Before" })]
        [TestCase("Asset.Execute", new[] { "Asset.Before", "Asset.Execute" })]
        public void AssetStageFailure_PropagatesAndSkipsSubsequentStages(string failurePhase, string[] expectedCalls)
        {
            var bundleVersion = AssetBundleBuilder.Instance.Version.buildIndex;
            var dlcVersion = DLCBuilder.Instance.Version.buildIndex;
            BuildLifecycleTestExtension.FailurePhase = failurePhase;

            var exception = Assert.Throws<InvalidOperationException>(() => AssetBuilder.Instance.Execute());

            Assert.That(exception.Message, Is.EqualTo("Injected build failure: " + failurePhase));
            Assert.That(BuildLifecycleTestExtension.Calls, Is.EqualTo(expectedCalls));
            Assert.That(AssetBundleBuilder.Instance.Version.buildIndex, Is.EqualTo(bundleVersion));
            Assert.That(DLCBuilder.Instance.Version.buildIndex, Is.EqualTo(dlcVersion));
        }

        [TestCase("Asset.Before")]
        [TestCase("Asset.Execute")]
        public void AssetStageFailure_InCI_PreventsPlayerBuild(string failurePhase)
        {
            BuildLifecycleTestExtension.FailurePhase = failurePhase;
            var playerVersion = PlayerBuilder.Instance.Version.buildIndex;
            var dlcVersion = DLCBuilder.Instance.Version.buildIndex;
            var settings = CIBuilderSettings.Instance;
            var backup = JsonUtility.ToJson(settings);
            try
            {
                settings.assetImporter = settings.excelImporter = settings.assetCreator = false;
                settings.assetBuilder = settings.playerBuilder = true;
                settings.assetBundleBuilder = settings.dlcBuilder = settings.sshUploaderSync = settings.sshUploaderWindow = false;
                var error = Assert.Throws<InvalidOperationException>(() => CIBuilder.Instance.Execute());
                Assert.That(error.Message, Does.Contain(failurePhase));
            }
            finally { JsonUtility.FromJsonOverwrite(backup, settings); }
            Assert.That(BuildLifecycleTestExtension.Calls, Does.Not.Contain("Player.Before"));
            Assert.That(BuildLifecycleTestExtension.Calls, Does.Not.Contain("Asset.After"));
            Assert.That(PlayerBuilder.Instance.Version.buildIndex, Is.EqualTo(playerVersion));
            Assert.That(DLCBuilder.Instance.Version.buildIndex, Is.EqualTo(dlcVersion));
        }

        [Test]
        public void CIPlan_DeduplicatesAggregateButKeepsStandaloneSteps()
        {
            var settings = ScriptableObject.CreateInstance<CIBuilderSettings>();
            try
            {
                settings.assetBundleBuilder = settings.dlcBuilder = settings.playerBuilder = true;
                var method = typeof(CIBuilder).GetMethod("GetSteps", BindingFlags.Static | BindingFlags.NonPublic);
                string[] Names() => ((IEnumerable<(string Name, Action Run)>)method.Invoke(null, new object[] { settings }))
                    .Select(step => step.Name).ToArray();
                CollectionAssert.AreEqual(new[] { "AssetBundleBuilder", "DLCBuilder", "PlayerBuilder" }, Names());
                settings.assetBuilder = true;
                var steps = Names();
                Assert.That(steps.Length, Is.EqualTo(2));
                Assert.That(steps[0], Does.StartWith("AssetBuilder"));
                Assert.That(steps[1], Is.EqualTo("PlayerBuilder"));
            }
            finally { UnityEngine.Object.DestroyImmediate(settings); }
        }

        [Test]
        public void PlayerBuilder_RefreshesHandlerAndSkipsAssetBuild()
        {
            BuildLifecycleTestExtension.FailurePhase = "Player.Build";
            var previousIndex = PlayerBuilder.Instance.Version.buildIndex;
            var error = Assert.Throws<InvalidOperationException>(() => PlayerBuilder.Instance.Execute());
            Assert.That(error.Message, Does.Contain("Player.Build"));
            CollectionAssert.AreEqual(new[] { "Player.Before", "Player.Execute", "Player.Build" }, BuildLifecycleTestExtension.Calls);
            Assert.That(PlayerBuilder.Instance.Version.buildIndex, Is.EqualTo(previousIndex));
        }
    }
}
