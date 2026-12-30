/*----------------------------------------------------------------
// author:Cookie(mcx)
// date:2023/11/7
// describe:
//----------------------------------------------------------------*/

using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnitySceneManager = UnityEngine.SceneManagement.SceneManager;
using Object = UnityEngine.Object;

namespace EasyFramework
{
    internal class AssetBundleLoader : Singleton<AssetBundleLoader>, ITickerNode, IResLoader
    {
        public AssetBundleManifest Manifest { get; private set; }

        internal IReadOnlyDictionary<string, AssetBundleInfo> AbDict => _abDict;
        internal IReadOnlyDictionary<string, AssetBundleRequest> RequestDict => _requestDict;
        
        private readonly Dictionary<string, AssetBundleInfo> _keyDict = new(StringComparer.Ordinal);
        private Dictionary<string, AssetBundleInfo> _abDict = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, AssetBundleRequest> _requestDict = new();
        private readonly Queue<AssetBundleRequest> _unloadQueue = new();
        private readonly List<AssetBundleInfo> _tmpList = new();

        private readonly IDLCManager _dlc;
        private int _downloading;

        internal bool CanChangeVersion => _requestDict.Count == 0 && _downloading == 0;

        public AssetBundleLoader() : this(F.DLCManager) { }

        internal AssetBundleLoader(IDLCManager dlc)
        {
            _dlc = dlc;
            ETask.AddTick(this);
        }

        public async ETask InitializeAsync()
        {
#if UNITY_EDITOR
            if (EasyFrameworkSettings.Instance.resLoaderEditorMode)
            {
                return;
            }
#endif
            if (Manifest != null) return;
            
            var content = await LoadTextAsync(AssetBundleManifest.FileName);
            var path = EasyFrameworkSettings.Instance.resLoaderMode == EResLoaderMode.HotUpdate
                ? EasyFrameworkSettings.Instance.DLCPath
                : EasyFrameworkSettings.Instance.StreamingAssetsDLCPath;
            var index = PrepareIndex(content, path, _dlc.GetFileName);
            ApplyIndex(index);
        }

        // 先构建完整索引，解析或查找失败时保留正在使用的版本。
        internal static (AssetBundleManifest manifest, Dictionary<string, AssetBundleInfo> bundles)
            PrepareIndex(string content, string directory, Func<string, string> getFileName)
        {
            var manifest = ConfigHelper.LoadFromText<AssetBundleManifest>(content);
            if (manifest?.abNames == null || manifest.depDict == null)
                throw new InvalidDataException($"Invalid resource manifest: {AssetBundleManifest.FileName}");

            var bundles = new Dictionary<string, AssetBundleInfo>(manifest.abNames.Length, StringComparer.OrdinalIgnoreCase);
            foreach (var name in manifest.abNames)
            {
                var file = getFileName(name);
                if (string.IsNullOrEmpty(file)) throw new InvalidDataException($"Missing DLC entry: {name}");
                bundles.Add(name, new AssetBundleInfo(name, manifest.GetAllDependencies(name), $"{directory}/{file}"));
            }
            foreach (var bundle in bundles.Values)
            {
                if (bundle.DepNames == null) continue;
                foreach (var dependency in bundle.DepNames)
                    if (!bundles.ContainsKey(dependency))
                        throw new InvalidDataException($"Missing dependency: {bundle.FileName} -> {dependency}");
            }
            return (manifest, bundles);
        }

        internal void ApplyIndex((AssetBundleManifest manifest, Dictionary<string, AssetBundleInfo> bundles) index)
        {
            _keyDict.Clear();
            _abDict = index.bundles;
            Manifest = index.manifest;
        }

        public async ETask<string> LoadTextAsync(string resName)
        {
            var fileName = _dlc.GetFileName(resName);
            if (fileName.IsNullOrWhiteSpace())
            {
                FDebug.LogError($"LoadTextAsync: {resName} failed, fileName is null or empty!");
                return string.Empty;
            }

            switch (EasyFrameworkSettings.Instance.resLoaderMode)
            {
                case EResLoaderMode.StreamingAssets:
                    var file = $"{EasyFrameworkSettings.Instance.StreamingAssetsDLCPath}/{fileName}";
                    FDebug.Log(file);
                    var uwr = await ETask.UnityWebRequest(file);
                    return uwr.downloadHandler.text;
                case EResLoaderMode.HotUpdate:
                    if (!await _dlc.DownloadAsync(resName, out var dlcFile)) return string.Empty;
                    FDebug.Log(dlcFile);
                    return File.ReadAllText(dlcFile);
            }

            return string.Empty;
        }

        bool ITickerNode.OnTick()
        {
            foreach (var request in _requestDict.Values)
            {
                if (!request.Alive) _unloadQueue.Enqueue(request);
            }

            if (_unloadQueue.Count > 0)
            {
                while (_unloadQueue.Count > 0)
                {
                    var request = _unloadQueue.Dequeue();
                    _requestDict.Remove(request.AbName);
                    
                    request.UnloadForce(false);
                    ObjectPool<AssetBundleRequest>.Shared.Return(request);
                }
            }

            return true;
        }

        private AssetBundleRequest GetRequest(string abName, AssetBundleInfo info)
        {
            if (_requestDict.TryGetValue(abName, out var request)) return request;
            request = ObjectPool<AssetBundleRequest>.Shared.Rent();
            request.InitInfo(abName, info);
            _requestDict.Add(abName, request);
            return request;
        }

        public AssetBundle Load(string abName, IResRequest handler = null)
        {
            return TryGetOrCreate(abName, out var info) ? GetRequest(abName, info).Load(handler) : null;
        }

        public async ETask<AssetBundle> LoadAsync(string abName, IResRequest handler = null)
        {
            if (!TryGetOrCreate(abName, out var info)) return null;
            // 下载期间仅引用索引中的资源信息。此时不租用有缓存期限的请求。
            if (EasyFrameworkSettings.Instance.resLoaderMode == EResLoaderMode.HotUpdate && info.Bundle == null)
            {
                _downloading++;
                try
                {
                    foreach (var dep in info.Dependencies)
                        if (dep.Bundle == null && !await _dlc.DownloadAsync(dep.FileName)) return null;
                    if (!await _dlc.DownloadAsync(info.FileName)) return null;
                }
                finally { _downloading--; }
            }
            return await GetRequest(abName, info).LoadAsync(handler);
        }

        public void Unload(string abName, IResRequest handler = null)
        {
            if (!_requestDict.TryGetValue(abName, out var request)) return;
            if (request.Unload(handler, false))
            {
                _requestDict.Remove(abName);
                ObjectPool<AssetBundleRequest>.Shared.Return(request);
            }
        }
        
        public void UnloadForce(string abName, bool unloadAllLoadedObjects = false)
        {
            if (!_requestDict.TryGetValue(abName, out var request)) return;
            request.UnloadForce(unloadAllLoadedObjects);
            _requestDict.Remove(abName);
            ObjectPool<AssetBundleRequest>.Shared.Return(request);
        }

        public void UnloadAllForce(bool unloadAllLoadedObjects = false)
        {
            foreach (var request in _requestDict.Values)
            {
                request.UnloadForce(unloadAllLoadedObjects);
                ObjectPool<AssetBundleRequest>.Shared.Return(request);
            }
            _requestDict.Clear();
        }

        public bool IsLoading(string abName)
        {
            if (!TryGetOrCreate(abName, out var mainInfo)) return false;
            if (mainInfo.IsLoading) return true;
            if (mainInfo.Dependencies?.Length > 0)
            {
                foreach (var depInfo in mainInfo.Dependencies)
                {
                    if (depInfo.IsLoading) return true;
                }
            }

            return false;
        }

        public bool IsUnloading(string abName)
        {
            if (!TryGetOrCreate(abName, out var mainInfo)) return false;
            if (mainInfo.IsUnloading) return true;
            if (mainInfo.Dependencies?.Length > 0)
            {
                foreach (var depInfo in mainInfo.Dependencies)
                {
                    if (depInfo.IsUnloading) return true;
                }
            }

            return false;
        }
        public float GetLoadingProgress(string abName)
        {
            if (!TryGetOrCreate(abName, out var mainInfo)) return 0;

            float p = mainInfo.LoadingProgress;
            float len = 1;
            if (mainInfo.Dependencies?.Length > 0)
            {
                len += mainInfo.Dependencies.Length;
                foreach (var depInfo in mainInfo.Dependencies)
                {
                    p += depInfo.LoadingProgress;
                }
            }
            return p / len;
        }

        public string[] GetAllDependencies(string abName) => TryGetOrCreate(abName, out var info) ? info.DepNames : null;

        public T LoadAsset<T>(string abName, IResRequest request = null) where T : Object => LoadAsset<T>(abName, abName, request);
        public T LoadAsset<T>(string abName, string assetName, IResRequest request = null) where T : Object => Load(abName, request)?.LoadAsset<T>(assetName);
        public T[] LoadAllAssets<T>(string abName, IResRequest request = null) where T : Object =>
            Load(abName, request)?.LoadAllAssets<T>() ?? Array.Empty<T>();
        public ETask<T> LoadAssetAsync<T>(string abName, IResRequest request = null) where T : Object => LoadAssetAsync<T>(abName, abName, request);
        public async ETask<T> LoadAssetAsync<T>(string abName, string assetName, IResRequest request = null) where T : Object
        {
            var ab = await LoadAsync(abName, request);
            if (ab == null) return null;
            return await ab.LoadAssetAsyncEx<T>(assetName)!;
        }
        public async ETask<T[]> LoadAllAssetsAsync<T>(string abName, IResRequest request = null) where T : Object
        {
            var ab = await LoadAsync(abName, request);
            if (ab == null) return Array.Empty<T>();
            return await ab.LoadAllAssetsAsyncEx<T>();
        }
        
        public void LoadScene(string sceneName, LoadSceneMode mode = LoadSceneMode.Single, IResRequest handler = null)
        {
            var ab = Load(sceneName, handler);
            if (ab == null)
            {
                FDebug.LogError($"Load scene[{sceneName}] error! because assetBundle is empty!");
                return;
            }

            UnitySceneManager.LoadScene(sceneName, mode);
        }
        public async ETask<AsyncOperation> LoadSceneAsync(string sceneName, LoadSceneMode mode = LoadSceneMode.Single, IResRequest handler = null)
        {
            var ab = await LoadAsync(sceneName, handler);
            if (ab == null)
            {
                FDebug.LogError($"Load scene[{sceneName}] error! because assetBundle is empty!");
                return null;
            }

            return UnitySceneManager.LoadSceneAsync(sceneName, mode);
        }
        public ETask<AsyncOperation> UnloadSceneAsync(string sceneName, IResRequest handler = null)
        {
            var operation = UnitySceneManager.UnloadSceneAsync(sceneName);
            if (operation != null)
                operation.completed += _ => Unload(sceneName, handler);
            return ETask.FromResult(operation);
        }
        
        private bool TryGetOrCreate(string abName, out AssetBundleInfo mainInfo)
        {
            if (_keyDict.TryGetValue(abName, out mainInfo)) return true;

            var nameKey = AssetBundleLoaderHelper.NameToKey(abName);
            if (!_abDict.TryGetValue(nameKey, out mainInfo)) return false;

            if (mainInfo.Dependencies == null)
            {
                _tmpList.Clear();
                if (mainInfo.DepNames?.Length > 0)
                {
                    foreach (string depName in mainInfo.DepNames)
                    {
                        if (!_abDict.TryGetValue(depName, out var depInfo)) continue;
                        if (mainInfo == depInfo) continue;
                        _tmpList.Add(depInfo);
                    }
                }
                mainInfo.Dependencies = _tmpList.ToArray();
            }

            _keyDict.Add(abName, mainInfo);
            return true;
        }
    }
}
