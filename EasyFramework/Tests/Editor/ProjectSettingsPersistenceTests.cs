using System;
using System.IO;
using EasyFramework.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace EasyFramework.Tests
{
    public class ProjectSettingsPersistenceTests
    {
        [Test]
        public void ReloadEditorOnly_EditorSettings_CreatesAndReloadsSavedValues()
        {
            string path = UnityEditorHelper.GetProjectSettingsFilePath(typeof(ProjectSettingsEditorFixture));
            Assert.That(File.Exists(path), Is.False, $"Test settings already exist: {path}");
            ProjectSettingsEditorFixture created = null;
            ProjectSettingsEditorFixture loaded = null;
            try
            {
                created = ProjectSettingsEditorFixture.ReloadEditorOnly();
                Assert.That(created.value, Is.EqualTo(7));
                Assert.That(created.onCreateCount, Is.EqualTo(1));
                Assert.That(ProjectSettingsEditorFixture.Instance, Is.SameAs(created));

                created.value = 37;
                created.SaveEx();
                loaded = ProjectSettingsEditorFixture.ReloadEditorOnly();

                Assert.That(loaded.value, Is.EqualTo(37));
                Assert.That(loaded.onCreateCount, Is.EqualTo(1));
                Assert.That(ProjectSettingsEditorFixture.Instance, Is.SameAs(loaded));
            }
            finally
            {
                if (created != null) UnityEngine.Object.DestroyImmediate(created);
                if (loaded != null && !ReferenceEquals(loaded, created)) UnityEngine.Object.DestroyImmediate(loaded);
                if (File.Exists(path)) File.Delete(path);
            }
        }

        [Test]
        public void ReloadEditorOnly_ResourcesSettings_LoadsAndSavesAsset()
        {
            string folderName = $"__EasyFrameworkSettingsTest_{Guid.NewGuid():N}";
            string root = $"Assets/{folderName}";
            AssetDatabase.CreateFolder("Assets", folderName);
            AssetDatabase.CreateFolder(root, "Resources");
            string path = $"{root}/Resources/{nameof(ProjectSettingsResourcesFixture)}.asset";
            try
            {
                var asset = ScriptableObject.CreateInstance<ProjectSettingsResourcesFixture>();
                asset.value = 42;
                AssetDatabase.CreateAsset(asset, path);

                var loaded = ProjectSettingsResourcesFixture.ReloadEditorOnly();
                Assert.That(loaded, Is.SameAs(asset));
                Assert.That(loaded.value, Is.EqualTo(42));
                Assert.That(loaded.onCreateCount, Is.EqualTo(1));

                loaded.value = 73;
                loaded.SaveEx();
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                Assert.That(ProjectSettingsResourcesFixture.ReloadEditorOnly().value, Is.EqualTo(73));
            }
            finally
            {
                AssetDatabase.DeleteAsset(root);
            }
        }

        [Test]
        public void EasyFrameworkSettings_DlcDownloadLog_DefaultsOnAndPersists()
        {
            string path = $"Assets/__EasyFrameworkDlcLogSettings-{Guid.NewGuid():N}.asset";
            var settings = ScriptableObject.CreateInstance<EasyFrameworkSettings>();
            EasyFrameworkSettings saved = null;
            try
            {
                Assert.That(settings.dlcDownloadLog, Is.True);
                AssetDatabase.CreateAsset(settings, path);
                settings.dlcDownloadLog = false;
                settings.SaveEx();
                saved = UnityEditorHelper.LoadScriptableObject<EasyFrameworkSettings>(path);
                Assert.That(saved.dlcDownloadLog, Is.False);
            }
            finally
            {
                if (saved != null) UnityEngine.Object.DestroyImmediate(saved);
                AssetDatabase.DeleteAsset(path);
            }
        }

        [Test]
        public void SaveScriptableObject_EditorSettings_WritesAndReloadsAtProvidedPath()
        {
            string dir = Path.Combine("Library", $"EasyFrameworkSettingsTest-{Guid.NewGuid():N}");
            string path = Path.Combine(dir, "DLCBuilderSettings.asset");
            var settings = ScriptableObject.CreateInstance<DLCBuilderSettings>();
            DLCBuilderSettings saved = null;
            try
            {
                settings.maxCacheNum = 37;
                UnityEditorHelper.SaveScriptableObject(path, settings);
                saved = UnityEditorHelper.LoadScriptableObject<DLCBuilderSettings>(path);

                Assert.That(saved, Is.Not.Null);
                Assert.That(saved.maxCacheNum, Is.EqualTo(37));
                Assert.That(UnityEditorHelper.GetProjectSettingsFilePath(typeof(DLCBuilderSettings)),
                    Is.EqualTo("ProjectSettings/EasyFramework/DLCBuilderSettings.asset"));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(settings);
                if (saved != null) UnityEngine.Object.DestroyImmediate(saved);
                if (File.Exists(path)) File.Delete(path);
                if (Directory.Exists(dir)) Directory.Delete(dir);
            }
        }
    }
}
