using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace EasyFramework.Tests
{
    public class ResourceLifecycleTests
    {
        private readonly FieldInfo _editorLoader = typeof(F).GetField("_editorResLoader", BindingFlags.NonPublic | BindingFlags.Static);
        private object _previousLoader;
        private bool _previousMode;
        private MissingResources _resources;

        [SetUp]
        public void SetUp()
        {
            _previousLoader = _editorLoader.GetValue(null);
            _previousMode = F.Settings.resLoaderEditorMode;
            F.Settings.resLoaderEditorMode = true;
            _resources = new MissingResources();
            _editorLoader.SetValue(null, _resources);
        }

        [TearDown]
        public void TearDown()
        {
            _editorLoader.SetValue(null, _previousLoader);
            F.Settings.resLoaderEditorMode = _previousMode;
        }

        [Test]
        public void MissingScene_FailsBothLoaders_EndsProgressAndCompletesPendingUnload()
        {
            const string name = "EFMissingScene";
            var owner = new SceneResLoader();
            var progress = new SceneLoading();
            progress.Add(owner);

            var first = owner.LoadSceneAsync(name);
            var second = F.SceneLoader.LoadSceneAsync(name);
            Assert.That(F.SceneLoader.IsLoading(name), Is.True);
            Assert.That(progress.IsCompleted, Is.False);
            var unload = F.SceneLoader.UnloadSceneAsync(name);
            Assert.That(unload.GetAwaiter().IsCompleted, Is.False);
            _resources.SceneGate.SetResult(null);

            var failure = Assert.Throws<InvalidOperationException>(() => first.GetAwaiter().GetResult());
            Assert.That(failure.Message, Does.Contain(name));
            Assert.That(Assert.Throws<InvalidOperationException>(() => second.GetAwaiter().GetResult()), Is.SameAs(failure));
            Assert.DoesNotThrow(() => unload.GetAwaiter().GetResult());
            Assert.That(_resources.SceneRequests, Is.EqualTo(1));
            Assert.That(_resources.ReleasedScene, Is.EqualTo(name));
            Assert.That(F.SceneLoader.IsLoaded(name), Is.False);
            Assert.That(F.SceneLoader.IsLoading(name), Is.False);
            Assert.That(owner.SceneList, Is.Empty);
            Assert.That(progress.IsCompleted, Is.True);
        }

        [Test]
        public void SingleReplacementAndFailedUnload_KeepTheOldSceneUntilUnityUnloadsIt()
        {
            const string oldName = "EFCurrentSingle";
            var owner = new SceneResLoader();
            F.SceneLoader.LoadScene(oldName, LoadSceneMode.Single, false);
            var old = ((SceneLoader)F.SceneLoader).SceneDict[oldName];
            owner.SceneList.Add(oldName);
            try
            {
                var replace = owner.LoadSceneAsync("EFMissingReplacement", LoadSceneMode.Single);
                Assert.That(_resources.SceneRequests, Is.EqualTo(1));
                Assert.That(_resources.UnloadRequests, Is.Zero);
                _resources.SceneGate.SetResult(null);
                Assert.Throws<InvalidOperationException>(() => replace.GetAwaiter().GetResult());
                Assert.That(owner.TopSceneName, Is.EqualTo(oldName));

                Assert.Throws<InvalidOperationException>(() => owner.UnloadSceneAsync(oldName).GetAwaiter().GetResult());
                Assert.That(owner.TopSceneName, Is.EqualTo(oldName));
                Assert.That(old.Alive && F.SceneLoader.IsLoaded(oldName), Is.True);
                Assert.Throws<InvalidOperationException>(() => owner.UnloadAllAsync().GetAwaiter().GetResult());
                Assert.That(_resources.UnloadRequests, Is.EqualTo(2));
            }
            finally { old.OnUnloaded(default); }
            Assert.That(_resources.ReleasedScene, Is.EqualTo(oldName));
        }

        [Test]
        public void Prewarm_MissingPrefab_StopsAfterFirstFailure()
        {
            const string name = "EFMissingPrefab";
            try
            {
                LogAssert.Expect(LogType.Error, "CreateObj failed: " + name);
                Assert.DoesNotThrow(() => F.PoolManager.CreatePool(name, 3));
                Assert.That(_resources.PrefabRequests, Is.EqualTo(1));
            }
            finally { F.PoolManager.DestroyPool(name); }
        }

        private sealed class MissingResources : IResLoader
        {
            public readonly ETaskCompletionSource<AsyncOperation> SceneGate = new();
            public int SceneRequests, PrefabRequests, UnloadRequests;
            public string ReleasedScene;

            public ETask<AsyncOperation> LoadSceneAsync(string name, LoadSceneMode mode, IResRequest request)
            {
                SceneRequests++;
                return SceneGate.Task;
            }
            public void Unload(string name, IResRequest request) => ReleasedScene = name;
            public AssetBundle Load(string name, IResRequest request) => null;
            public T LoadAsset<T>(string name, IResRequest request) where T : Object
            {
                PrefabRequests++;
                return null;
            }
            public ETask<AssetBundle> LoadAsync(string name, IResRequest request) => throw new NotSupportedException();
            public void UnloadForce(string name, bool all) => throw new NotSupportedException();
            public void UnloadAllForce(bool all) => throw new NotSupportedException();
            public bool IsLoading(string name) => throw new NotSupportedException();
            public bool IsUnloading(string name) => throw new NotSupportedException();
            public float GetLoadingProgress(string name) => throw new NotSupportedException();
            public string[] GetAllDependencies(string name) => throw new NotSupportedException();
            public T LoadAsset<T>(string name, string asset, IResRequest request) where T : Object => throw new NotSupportedException();
            public T[] LoadAllAssets<T>(string name, IResRequest request) where T : Object => throw new NotSupportedException();
            public ETask<T> LoadAssetAsync<T>(string name, IResRequest request) where T : Object => throw new NotSupportedException();
            public ETask<T> LoadAssetAsync<T>(string name, string asset, IResRequest request) where T : Object => throw new NotSupportedException();
            public ETask<T[]> LoadAllAssetsAsync<T>(string name, IResRequest request) where T : Object => throw new NotSupportedException();
            public void LoadScene(string name, LoadSceneMode mode, IResRequest request) => ((SceneInfo)request).OnLoaded(default, mode);
            public ETask<AsyncOperation> UnloadSceneAsync(string name, IResRequest request)
            {
                UnloadRequests++;
                return ETask.FromResult<AsyncOperation>(null);
            }
        }
    }
}
