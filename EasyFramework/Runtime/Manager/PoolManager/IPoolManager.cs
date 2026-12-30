using UnityEngine;

namespace EasyFramework
{
    /// <summary>按资源名管理 GameObject 池。仅归还由本模块租出的实例。</summary>
    public interface IPoolManager
    {
        /// <summary>租出并激活实例。需要创建时同步读取资源，资源缺失则返回 null。</summary>
        GameObject Rent(string resName, Transform parent = null);
        /// <summary>停用并回收实例。若池已销毁则销毁实例，归还后请停止访问。</summary>
        void Return(GameObject gameObject);
        /// <summary>创建或补充空闲实例至指定数量。资源缺失时记录资源名并停止预热。</summary>
        void CreatePool(string resName, int preLoadCount = 0);
        /// <summary>销毁指定池的空闲实例，已租出的实例在归还时销毁。</summary>
        void DestroyPool(string resName);
        /// <summary>销毁全部池的空闲实例。仍在使用的实例请在使用结束后归还。</summary>
        void DestroyAllPool();
    }
}
