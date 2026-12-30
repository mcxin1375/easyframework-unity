/*----------------------------------------------------------------
// author:Cookie(mcx)
// date:2024/8/12
// describe:
//----------------------------------------------------------------*/

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EasyFramework
{
    public class SceneResLoader : SceneComponent, ISceneLoading
    {
        public bool IsLoading => GetIsLoading();
        public bool IsUnloading => GetIsUnloading();
        public float Progress => GetLoadProgress();

        public string TopSceneName => SceneList.Count > 0 ? SceneList[^1] : string.Empty;
        
        public readonly List<string> SceneList = new();
        public readonly List<string> ResList = new();

        void ISceneLoading.OnStartLoading()
        {
            
        }

        protected override async ETask OnExitAsync()
        {
            await UnloadAllAsync();
        }
        
        /// <summary>默认叠加加载。失败时移除本次场景登记并向调用方传播异常。</summary>
        public async ETask LoadSceneAsync(string sceneName, LoadSceneMode mode = LoadSceneMode.Additive, bool active = true)
        {
            SceneList.Remove(sceneName);
            SceneList.Add(sceneName);
            try
            {
                // Single 由 Unity 替换场景，不能先尝试卸载唯一的活动场景。
                await F.SceneLoader.LoadSceneAsync(sceneName, mode, active);
            }
            catch
            {
                SceneList.Remove(sceneName);
                throw;
            }

            if (mode == LoadSceneMode.Single)
                SceneList.RemoveAll(name => !F.SceneLoader.IsLoaded(name) && !F.SceneLoader.IsLoading(name));
        }

        public void LoadRes(params string[] resArray)
        {
            foreach (string abName in resArray)
            {
                ResList.Remove(abName);
                ResList.Add(abName);
                F.ResLoader.Load(abName);
            }
        }
        /// <summary>成功卸载后才移除登记。失败会保留场景供调用方重试。</summary>
        public async ETask UnloadSceneAsync(string sceneName)
        {
            if (!SceneList.Contains(sceneName)) return;
            await F.SceneLoader.UnloadSceneAsync(sceneName);
            SceneList.Remove(sceneName);
        }
        public async ETask UnloadAllAsync()
        {
            foreach (string abName in ResList) F.ResLoader.Unload(abName);
            ResList.Clear();
            foreach (string scene in SceneList.ToArray()) await UnloadSceneAsync(scene);
        }
        public GameObject FindSceneRootObj(string name)
        {
            for (int i = SceneList.Count - 1; i >= 0; i--)
            {
                var obj = F.SceneLoader.FindSceneRootObj(SceneList[i], name);
                if (obj != null) return obj;
            }
            return null;
        }

        public GameObject FindTopSceneRootObj(string name) => SceneList.Count > 0 ? F.SceneLoader.FindSceneRootObj(SceneList[^1], name) : null;

        private bool GetIsLoading()
        {
            foreach (string s in ResList)
            {
                if (F.ResLoader.IsLoading(s)) return true;
            }
            foreach (string s in SceneList)
            {
                if (F.SceneLoader.IsLoading(s)) return true;
            }
            return false;
        }
        
        private bool GetIsUnloading()
        {
            foreach (string s in ResList)
            {
                if (F.ResLoader.IsUnloading(s)) return true;
            }
            foreach (string s in SceneList)
            {
                if (F.SceneLoader.IsUnloading(s)) return true;
            }
            return false;
        }
        
        private float GetLoadProgress()
        {
            int len = ResList.Count + SceneList.Count;
            if (len == 0) return 1;
            
            float progress = 0;
            foreach (string s in ResList)
            {
                progress += F.ResLoader.GetLoadingProgress(s);
            }
            foreach (string s in SceneList)
            {
                progress += F.SceneLoader.GetLoadProgress(s);
            }
            return progress / len;
        }
    }
}
