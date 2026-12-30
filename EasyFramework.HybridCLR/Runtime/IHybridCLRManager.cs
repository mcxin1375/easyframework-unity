/*----------------------------------------------------------------
// author:Cookie(mcx)
// date:2024/5/8
// describe:
//----------------------------------------------------------------*/

using System.Collections.Generic;
using System.Reflection;

namespace EasyFramework.HybridCLR
{
    /// <summary>在框架初始化后准备并进入 HybridCLR 业务程序集。</summary>
    public interface IHybridCLRManager
    {
        public enum EResult
        {
            Success,
            UpdateVersionError,
            DownloadError,
            LoadError,
        }

        /// <summary>当前加载配置。尚未读取或读取失败时可为空。</summary>
        HybridCLRLoadConfig Config { get; }
        /// <summary>已加载的业务程序集列表，不包含仅下载的程序集。</summary>
        IReadOnlyList<Assembly> LoadAssemblies { get; }

        /// <summary>预下载配置、AOT 元数据和启动程序集。默认同时加载但不调用入口，任一步骤失败返回 false。</summary>
        ETask<bool> PreDownloadAsync(bool preLoadAssemblies = true);
        /// <summary>加载并执行入口，成功后重复调用直接返回 Success。元数据加载失败返回 LoadError 并停止后续步骤。</summary>
        ETask<EResult> EnterAsync();
        /// <summary>按配置中的程序集名加载，成功后复用。未配置或下载失败返回 null。</summary>
        ETask<Assembly> LoadAssemblyAsync(string assemblyName);
        /// <summary>仅当该程序集已成功加载到当前管理器时返回 true。</summary>
        bool HasLoadedAssembly(string assemblyName);
    }
}
