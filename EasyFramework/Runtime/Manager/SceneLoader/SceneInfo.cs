/*----------------------------------------------------------------
// author:Cookie(mcx)
// date:2024/8/7
// describe:
//----------------------------------------------------------------*/

using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityScene = UnityEngine.SceneManagement.Scene;
using UnitySceneManager = UnityEngine.SceneManagement.SceneManager;

namespace EasyFramework
{
    public class SceneInfo : IResRequest
    {
        public readonly string SceneName;
        
        public bool Alive { get; private set; }
        public bool IsActive { get; private set; }
        
        public EResState State  { get; private set; } = EResState.Unloaded;
        public UnityScene Scene;
        public LoadSceneMode Mode;

        public float LoadingProgress
        {
            get
            {
                switch (State)
                {
                    case EResState.Loaded: return 1;
                    case EResState.Loading: return _loadAsyncOperation?.progress ?? 0;
                    default: return 0;
                }
            }
        }
        public float UnloadingProgress
        {
            get
            {
                switch (State)
                {
                    case EResState.Unloaded: return 1;
                    case EResState.Unloading: return _unloadAsyncOperation?.progress ?? 0;
                    default: return 0;
                }
            }
        }

        private AsyncOperation _loadAsyncOperation;
        private AsyncOperation _unloadAsyncOperation;
        private SharedETask _load;

        internal SceneInfo(string sceneName)
        {
            SceneName = sceneName;
        }

        internal void Load(LoadSceneMode mode)
        {
            switch (State)
            {
                case EResState.Loaded: break;
                case EResState.Unloaded:
                    F.ResLoader.LoadScene(SceneName, mode, this);
                    break;
                case EResState.Loading:
                    FDebug.LogWarning($"Request Load({SceneName}), But state is [Loading] now");
                    break;
                case EResState.Unloading:
                    FDebug.LogWarning($"Request Load({SceneName}), But state is [Unloading] now");
                    break;
            }
        }

        internal async ETask LoadAsync(LoadSceneMode mode)
        {
            if (State == EResState.Unloading) await ETask.WaitWhile(this, info => info.State == EResState.Unloading);
            if (State == EResState.Loaded) return;
            if (State == EResState.Loading)
            {
                await _load;
                return;
            }

            _load = LoadCoreAsync(mode).Preserve();
            try { await _load; }
            finally { _load = default; }
        }

        private async ETask LoadCoreAsync(LoadSceneMode mode)
        {
            State = EResState.Loading;
            Alive = true;
            try
            {
                _loadAsyncOperation = await F.ResLoader.LoadSceneAsync(SceneName, mode, this);
                if (_loadAsyncOperation == null)
                    throw new InvalidOperationException($"Scene load failed: {SceneName}");

                await ETask.WaitWhile(this, info => info.State == EResState.Loading && !info._loadAsyncOperation.isDone);
                if (State == EResState.Loading)
                    throw new InvalidOperationException($"Scene load completed without the expected scene: {SceneName}");
            }
            catch
            {
                State = EResState.Unloaded;
                Alive = false;
                F.ResLoader.Unload(SceneName, this);
                throw;
            }
            finally { _loadAsyncOperation = null; }
        }

        internal async ETask UnloadAsync()
        {
            if (State == EResState.Loading)
            {
                try { await _load; }
                catch when (State == EResState.Unloaded) { return; }
            }
            if (State == EResState.Unloaded) return;
            if (State == EResState.Unloading)
            {
                await ETask.WaitWhile(this, info => info.State == EResState.Unloading);
                return;
            }

            State = EResState.Unloading;
            try
            {
                _unloadAsyncOperation = await F.ResLoader.UnloadSceneAsync(SceneName, this);
                if (_unloadAsyncOperation == null)
                    throw new InvalidOperationException($"Scene unload failed: {SceneName}");

                await ETask.WaitWhile(this, info => info.State == EResState.Unloading && !info._unloadAsyncOperation.isDone);
                if (State == EResState.Unloading)
                    throw new InvalidOperationException($"Scene unload completed without unloading: {SceneName}");
            }
            catch
            {
                State = EResState.Loaded;
                throw;
            }
            finally { _unloadAsyncOperation = null; }
        }

        public void TrySetActive()
        {
            if (!Scene.IsValid()) return;
            UnitySceneManager.SetActiveScene(Scene);
        }

        public GameObject FindSceneRootObj(string objName)
        {
            if (!Scene.IsValid()) return null;
            var arr = Scene.GetRootGameObjects();
            if (arr?.Length > 0) foreach (var o in arr) if (o.name == objName) return o;
            return null;
        }

        internal void OnLoaded(UnityScene scene, LoadSceneMode mode)
        {
            Scene = scene;
            Mode = mode;
            State = EResState.Loaded;
            Alive = true;
            _loadAsyncOperation = null;
        }
        internal void OnUnloaded(UnityScene scene)
        {
            // Single 替换不经过显式 UnloadSceneAsync，需要在 Unity 的卸载通知中释放持有。
            bool replaced = State == EResState.Loaded;
            Scene = scene;
            State = EResState.Unloaded;
            IsActive = false;
            Alive = false;
            _unloadAsyncOperation = null;
            if (replaced) F.ResLoader.Unload(SceneName, this);
        }
        internal void OnActiveChanged(bool value)
        {
            IsActive = value;
        }
        
    }
}
