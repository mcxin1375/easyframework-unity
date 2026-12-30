using UnityEngine;
using UnityEngine.SceneManagement;

namespace EasyFramework
{
    /// <summary>在 Unity 主线程按资源名加载。长期持有时传入同一 IResRequest，使用结束后以相同名称和持有者释放。</summary>
    public interface IResLoader
    {
        /// <summary>同步加载本地 Bundle，热更时需先下载。Editor 直读模式返回 null。</summary>
        AssetBundle Load(string abName, IResRequest request = null);
        /// <summary>等待下载及 Bundle 和依赖加载完成。缺包、下载失败或 Editor 直读模式返回 null。</summary>
        ETask<AssetBundle> LoadAsync(string abName, IResRequest request = null);
        /// <summary>移除本次持有关系。其他活跃持有者可阻止卸载。实例化出的对象由业务自行销毁。</summary>
        void Unload(string abName, IResRequest request = null);
        /// <summary>忽略持有者释放指定请求。传 true 还会卸载已加载的对象，使用前应结束相关加载和访问。</summary>
        void UnloadForce(string abName, bool unloadAllLoadedObjects = false);
        /// <summary>忽略持有者释放所有请求。仅在所有资源使用者已退出后调用。</summary>
        void UnloadAllForce(bool unloadAllLoadedObjects = false);
        /// <summary>检查 Bundle 或其依赖的原生加载状态，不包括下载阶段。</summary>
        bool IsLoading(string abName);
        /// <summary>检查 Bundle 或其依赖是否正在卸载。</summary>
        bool IsUnloading(string abName);
        /// <summary>返回 Bundle 与依赖的平均加载进度，范围 0 到 1。未知资源返回 0。</summary>
        float GetLoadingProgress(string abName);
        /// <summary>返回共享的依赖名数组，请勿修改。未知资源或无依赖可返回 null。</summary>
        string[] GetAllDependencies(string abName);

        /// <summary>用原始大小写的资源名同步加载同名资源，未找到返回 null。</summary>
        T LoadAsset<T>(string abName, IResRequest request = null) where T : UnityEngine.Object;
        /// <summary>从指定 Bundle 按地址加载，未找到或类型不匹配返回 null。</summary>
        T LoadAsset<T>(string abName, string assetName, IResRequest request = null) where T : UnityEngine.Object;
        /// <summary>同步加载包内所有匹配类型的资源。未找到时返回空数组。</summary>
        T[] LoadAllAssets<T>(string abName, IResRequest request = null) where T : UnityEngine.Object;
        /// <summary>按原始大小写的资源名异步加载，未找到返回 null。</summary>
        ETask<T> LoadAssetAsync<T>(string abName, IResRequest request = null) where T : UnityEngine.Object;
        /// <summary>从指定 Bundle 按地址异步加载，未找到或类型不匹配返回 null。</summary>
        ETask<T> LoadAssetAsync<T>(string abName, string assetName, IResRequest request = null) where T : UnityEngine.Object;
        /// <summary>等待包内所有匹配类型的资源加载完成。未找到时返回空数组。</summary>
        ETask<T[]> LoadAllAssetsAsync<T>(string abName, IResRequest request = null) where T : UnityEngine.Object;
        
        /// <summary>直接请求加载 Unity 场景。需要管理场景状态时使用 F.SceneLoader。</summary>
        void LoadScene(string sceneNam, LoadSceneMode mode = LoadSceneMode.Single, IResRequest request = null);
        /// <summary>获取原生加载操作，缺包时可返回 null。需要等待场景就绪时使用 F.SceneLoader。</summary>
        ETask<AsyncOperation> LoadSceneAsync(string sceneName, LoadSceneMode mode = LoadSceneMode.Single, IResRequest request = null);
        /// <summary>获取原生卸载操作。需要等待场景卸载完成时使用 F.SceneLoader。</summary>
        ETask<AsyncOperation> UnloadSceneAsync(string sceneName, IResRequest handler = null);
    }
}
