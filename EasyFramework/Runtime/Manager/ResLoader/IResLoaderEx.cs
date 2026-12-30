using UnityEngine;

namespace EasyFramework
{
    /// <summary>实例化失败返回 null。由业务销毁实例，再通过原资源名和持有者释放 Bundle。</summary>
    public static class IResLoaderEx
    {
        /// <summary>按 Unity Resources 相对路径创建，适用于不依赖 Bundle 的启动界面。</summary>
        public static GameObject CreateObjResources(this IResLoader resLoader, string resourcePath, Transform parent = null)
        {
            var go = Resources.Load<GameObject>(resourcePath);
            if (go == null)
            {
                FDebug.LogError($"CreateObjResources failed: {resourcePath}");
                return null;
            }
            return Object.Instantiate(go, parent);
        }
        
        /// <summary>同步创建同名预制体实例。热更资源需先下载。</summary>
        public static GameObject CreateObj(this IResLoader resLoader, string resName, Transform parent = null, IResRequest request = null)
        {
            return CreateObj(resLoader, resName, resName, parent, request);
        }

        /// <summary>按 Bundle 和地址同步创建实例，释放资源时传入原 abName。</summary>
        public static GameObject CreateObj(this IResLoader resLoader, string abName, string assetName, Transform parent = null, IResRequest request = null)
        {
            var go = abName == assetName
                ? resLoader.LoadAsset<GameObject>(abName, request)
                : resLoader.LoadAsset<GameObject>(abName, assetName, request);
            if (go == null)
            {
                FDebug.LogError($"CreateObj failed: {GetAssetKey(abName, assetName)}");
                return null;
            }
            
#if UNITY_EDITOR
            if (resLoader is AssetBundleLoader)
            {
                var obj = Object.Instantiate(go, parent);
                AssetBundleLoaderHelper.ResetShaderEditorOnly(obj);
                return obj;
            }
#endif
            
            return Object.Instantiate(go, parent);
        }
        
        /// <summary>异步加载同名预制体，实例化完成后返回。缺失时返回 null。</summary>
        public static ETask<GameObject> CreateObjAsync(this IResLoader resLoader, string resName, Transform parent = null, IResRequest request = null)
            => CreateObjAsync(resLoader, resName, resName, parent, request);

        /// <summary>异步加载指定包内的预制体并创建实例。未找到时返回 null。</summary>
        public static async ETask<GameObject> CreateObjAsync(this IResLoader resLoader, string abName, string assetName, Transform parent = null, IResRequest request = null)
        {
            var go = abName == assetName
                ? await resLoader.LoadAssetAsync<GameObject>(abName, request)
                : await resLoader.LoadAssetAsync<GameObject>(abName, assetName, request);
            if (go == null)
            {
                FDebug.LogError($"CreateObjAsync failed: {GetAssetKey(abName, assetName)}");
                return null;
            }
            
#if UNITY_EDITOR
            if (resLoader is AssetBundleLoader)
            {
                var obj = Object.Instantiate(go, parent);
                AssetBundleLoaderHelper.ResetShaderEditorOnly(obj);
                return obj;
            }
#endif
            
            return Object.Instantiate(go, parent);
        }
        
        /// <summary>批量创建同名预制体。数量为零直接返回空数组，负数抛出 ArgumentOutOfRangeException。</summary>
        public static ETask<GameObject[]> CreateObjAsync(this IResLoader resLoader, string resName, int count, Transform parent = null, IResRequest request = null)
            => CreateObjAsync(resLoader, resName, resName, count, parent, request);

        /// <summary>等待指定包内全部实例创建完成。数量为零返回空数组，缺失资源返回 null。</summary>
        public static async ETask<GameObject[]> CreateObjAsync(this IResLoader resLoader, string abName, string assetName, int count, Transform parent = null, IResRequest request = null)
        {
            if (count < 0) throw new System.ArgumentOutOfRangeException(nameof(count));
            if (count == 0) return System.Array.Empty<GameObject>();
            var go = abName == assetName
                ? await resLoader.LoadAssetAsync<GameObject>(abName, request)
                : await resLoader.LoadAssetAsync<GameObject>(abName, assetName, request);
            if (go == null)
            {
                FDebug.LogError($"CreateObjAsync failed: {GetAssetKey(abName, assetName)}");
                return null;
            }
            
#if UNITY_2022_3_OR_NEWER

            var asyncInstantiateOperation = Object.InstantiateAsync(go, count, parent);
            if (asyncInstantiateOperation == null) return null;
            await asyncInstantiateOperation;
            
#if UNITY_EDITOR
            if (resLoader is AssetBundleLoader)
            {
                foreach (var obj in asyncInstantiateOperation.Result) AssetBundleLoaderHelper.ResetShaderEditorOnly(obj);
            }
#endif
            return asyncInstantiateOperation.Result;
            
#else
            
            var arr = new GameObject[count];
            for (int i = 0; i < arr.Length; i++)
            {
                arr[i] = Object.Instantiate(go, parent);
                
#if UNITY_EDITOR
                if (resLoader is AssetBundleLoader)
                {
                    AssetBundleHelper.ResetShaderEditorOnly(arr[i]);
                }
#endif
                
            }
            return arr;
#endif
            
        }

        private static string GetAssetKey(string abName, string assetName) => abName == assetName ? abName : $"{abName}/{assetName}";
    }
}
