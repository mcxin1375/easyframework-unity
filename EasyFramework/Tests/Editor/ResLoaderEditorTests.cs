using System;
using System.IO;
using EasyFramework.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace EasyFramework.Tests
{
    public class ResLoaderEditorTests
    {
        [Test]
        public void ResLoader_CreatesEditorLoaderAndRespectsMode()
        {
            var settings = F.Settings;
            var previousMode = settings.resLoaderEditorMode;
            var hadRuntimeLoader = AssetBundleLoader.HasInstance();
            try
            {
                settings.resLoaderEditorMode = true;
                var editorLoader = F.ResLoader;
                Assert.That(editorLoader, Is.Not.Null);
                Assert.That(editorLoader.GetType().FullName, Is.EqualTo("EasyFramework.Editor.AssetBundleLoaderEditor"));
                Assert.That(F.ResLoader, Is.SameAs(editorLoader));

                settings.resLoaderEditorMode = false;
                Assert.That(F.ResLoader.GetType().FullName, Is.EqualTo("EasyFramework.AssetBundleLoader"));
                settings.resLoaderEditorMode = true;
                Assert.That(F.ResLoader, Is.SameAs(editorLoader));
            }
            finally
            {
                settings.resLoaderEditorMode = previousMode;
                if (!hadRuntimeLoader && AssetBundleLoader.HasInstance())
                {
                    ETask.RemoveTick(AssetBundleLoader.Instance);
                    AssetBundleLoader.DestroyInstance();
                }
            }
        }

        [Test]
        public void EditorLoader_IndexesCurrentSettingsOnFirstResourceQuery()
        {
            var builderSettings = AssetBundleBuilderSettings.Instance;
            var previousDirectories = builderSettings.buildDirectories;
            var root = $"Assets/__EasyFrameworkResLoader_{Guid.NewGuid():N}";
            var loaderType = typeof(AssetBundleBuilderUtility).Assembly.GetType(
                "EasyFramework.Editor.AssetBundleLoaderEditor", true);
            var loader = (IResLoader)Activator.CreateInstance(loaderType);
            try
            {
                Directory.CreateDirectory(root);
                File.WriteAllText($"{root}/Fixture.txt", "fixture data");
                AssetDatabase.Refresh();
                builderSettings.buildDirectories = new[] { root };

                var asset = loader.LoadAsset<TextAsset>("Fixture");
                Assert.That(asset?.text, Is.EqualTo("fixture data"));
                Assert.That(AssetDatabase.GetAssetPath(asset), Is.EqualTo($"{root}/Fixture.txt"));
            }
            finally
            {
                builderSettings.buildDirectories = previousDirectories;
                AssetDatabase.DeleteAsset(root);
                ToolExtension<IAssetBundleBuilderSettings>.Refresh();
            }
        }
    }
}
