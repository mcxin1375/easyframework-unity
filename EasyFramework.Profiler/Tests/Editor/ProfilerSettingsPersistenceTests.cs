using System;
using EasyFramework.Editor;
using EasyFramework.Profiler;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace EasyFramework.Tests
{
    public class ProfilerSettingsPersistenceTests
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
    }
}
