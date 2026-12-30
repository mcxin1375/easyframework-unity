using UnityEngine;
using UnityEngine.SceneManagement;
using UnityScene = UnityEngine.SceneManagement.Scene;

namespace EasyFramework
{
    /// <summary>在 Unity 主线程加载和卸载 Unity 场景。业务场景实例由 F.SceneManager 管理。</summary>
    public interface ISceneLoader
    {
        /// <summary>最近由此加载器追踪的活动场景名。</summary>
        string CurrentActiveScene { get; }

        /// <summary>请求同步加载，默认替换当前场景。activateOnLoad 指切换活动场景。</summary>
        void LoadScene(string sceneName, LoadSceneMode mode = LoadSceneMode.Single, bool activateOnLoad = true);
        /// <summary>从资源准备开始等待场景就绪。同名并行加载共享结果。加载失败抛出异常，状态恢复为未加载。</summary>
        ETask LoadSceneAsync(string sceneName, LoadSceneMode mode = LoadSceneMode.Single, bool activateOnLoad = true);
        /// <summary>等待进行中的同名加载，再卸载已加载的场景。未加载时直接完成。</summary>
        ETask UnloadSceneAsync(string sceneName);
        /// <summary>依次卸载调用时已登记的场景。</summary>
        ETask UnloadAllSceneAsync();
        /// <summary>查询加载进度，正在准备资源或未登记时为 0，加载完成为 1。</summary>
        float GetLoadProgress(string sceneName);
        /// <summary>查询卸载进度，未登记时为 0，卸载完成为 1。</summary>
        float GetUnloadProgress(string sceneName);
        /// <summary>仅在场景已加载时返回 true。</summary>
        bool IsLoaded(string sceneName);
        /// <summary>资源下载或 Unity 场景加载期间返回 true。</summary>
        bool IsLoading(string sceneName);
        /// <summary>Unity 正在卸载场景时返回 true。</summary>
        bool IsUnloading(string sceneName);
        /// <summary>取得跟踪的原生场景。使用前检查 IsLoaded，未登记时返回默认值。</summary>
        UnityScene GetScene(string sceneName);
        /// <summary>将已加载的指定场景设为活动场景。未登记时无操作。</summary>
        void SetActive(string sceneName);
        /// <summary>按名称查找当前活动场景的根对象，未找到返回 null。</summary>
        GameObject FindActiveSceneRootObj(string name);
        /// <summary>在指定场景的根对象中查找，未找到返回 null。</summary>
        GameObject FindSceneRootObj(string sceneName, string name);
    }
}
