using System;
using System.IO;
using EasyFramework.Editor;
using EasyFramework.Profiler;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace EasyFramework.Tests
{
    public class ProjectSettingsPersistenceTests
    {
        [Test]
        public void SaveEx_PersistentResourcesSettings_WritesChangesWithoutOtherAssetSaves()
        {
            string path = $"Assets/__EasyFrameworkSettings-{Guid.NewGuid():N}.asset";
            var settings = ScriptableObject.CreateInstance<ProfilerSettings>();
            ProfilerSettings saved = null;
            try
            {
                AssetDatabase.CreateAsset(settings, path);
                string guid = AssetDatabase.AssetPathToGUID(path);
                settings.autoInitialize = true;

                settings.SaveEx();
                saved = UnityEditorHelper.LoadScriptableObject<ProfilerSettings>(path);

                Assert.That(saved, Is.Not.Null);
                Assert.That(saved.autoInitialize, Is.True);
                Assert.That(AssetDatabase.AssetPathToGUID(path), Is.EqualTo(guid));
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
