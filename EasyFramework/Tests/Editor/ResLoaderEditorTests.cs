using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using EasyFramework.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace EasyFramework.Tests
{
    public class ResLoaderEditorTests
    {
        [UnityTest]
        public IEnumerator SlowDownload_DoesNotRentEarly_AndResidentBundleLoadsAllWithoutRedownload()
        {
            const string name = "review-batch.ab";
            var id = Guid.NewGuid().ToString("N");
            var root = $"Assets/__EasyFrameworkBatch_{id}";
            var output = $"Library/BatchTest_{id}";
            var dlc = new DelayedDownload();
            var loader = new AssetBundleLoader(dlc);
            var mode = F.Settings.resLoaderMode;
            var lifetime = F.Settings.resRequestAliveTime;
            try
            {
                var paths = new[] { root + "/A.txt", root + "/B.txt", root + "/Batch.shader" };
                Directory.CreateDirectory(root);
                Directory.CreateDirectory(output);
                File.WriteAllText(paths[0], "A");
                File.WriteAllText(paths[1], "B");
                File.WriteAllText(paths[2], "Shader \"Hidden/EF/Batch\" { SubShader { Pass { } } }");
                AssetDatabase.Refresh();
                var manifest = BuildPipeline.BuildAssetBundles(output,
                    new[] { new AssetBundleBuild { assetBundleName = name, assetNames = paths } },
                    BuildAssetBundleOptions.UncompressedAssetBundle, EditorUserBuildSettings.activeBuildTarget);
                Assert.That(manifest, Is.Not.Null);
                F.Settings.resLoaderMode = EResLoaderMode.HotUpdate;
                F.Settings.resRequestAliveTime = 0;
                ((IDictionary<string, AssetBundleInfo>)loader.AbDict).Add(name,
                    new AssetBundleInfo(name, null, Path.Combine(output, name)));

                var batch = loader.LoadAllAssetsAsync<TextAsset>(name, dlc).GetAwaiter();
                Assert.That(batch.IsCompleted, Is.False);
                Assert.That(loader.RequestDict, Is.Empty);
                Assert.That(loader.CanChangeVersion, Is.False);
                ((ITickerNode)loader).OnTick();
                dlc.Gate.SetResult(true);

                var tick = (Action)typeof(ETask).GetMethod("Tick", BindingFlags.NonPublic | BindingFlags.Static)
                    .CreateDelegate(typeof(Action));
                var deadline = EditorApplication.timeSinceStartup + 10;
                while (!batch.IsCompleted && EditorApplication.timeSinceStartup < deadline)
                {
                    tick();
                    yield return null;
                }
                Assert.That(batch.IsCompleted, Is.True);
                Assert.That(batch.GetResult().Select(value => value.text), Is.EquivalentTo(new[] { "A", "B" }));
                Assert.That(loader.LoadAllAssets<TextAsset>(name, dlc).Length, Is.EqualTo(2));

                var shaders = loader.LoadAllAssetsAsync<Shader>(name, dlc).GetAwaiter();
                deadline = EditorApplication.timeSinceStartup + 10;
                while (!shaders.IsCompleted && EditorApplication.timeSinceStartup < deadline)
                {
                    tick();
                    yield return null;
                }
                Assert.That(shaders.IsCompleted, Is.True);
                Assert.That(shaders.GetResult().Single().name, Is.EqualTo("Hidden/EF/Batch"));

                var resident = loader.LoadAsync(name, dlc).GetAwaiter();
                tick();
                Assert.That(resident.GetResult(), Is.Not.Null);
                Assert.That(dlc.Downloads, Is.EqualTo(1));
                loader.Unload(name, dlc);
                Assert.That(loader.CanChangeVersion, Is.True);
            }
            finally
            {
                loader.UnloadAllForce(true);
                ETask.RemoveTick(loader);
                F.Settings.resLoaderMode = mode;
                F.Settings.resRequestAliveTime = lifetime;
                AssetDatabase.DeleteAsset(root);
                if (Directory.Exists(output)) Directory.Delete(output, true);
            }
        }

        private sealed class DelayedDownload : IDLCManager, IResRequest
        {
            public readonly ETaskCompletionSource<bool> Gate = new();
            public int Downloads;
            public bool Alive => true;
            public ETask<bool> DownloadAsync(string resName)
            {
                Downloads++;
                return Gate.Task;
            }

            public ETask<IDLCManager.EResult> UpdateAsync() => throw new NotSupportedException();
            public ETask<IDLCManager.EResult> UpdateAsync(string version) => throw new NotSupportedException();
            public string GetFileName(string name) => throw new NotSupportedException();
            public string GetFilePath(string name) => throw new NotSupportedException();
            public bool Exists(string name) => throw new NotSupportedException();
            public ETask<bool> DownloadAsync(string name, out string filePath) => throw new NotSupportedException();
        }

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
