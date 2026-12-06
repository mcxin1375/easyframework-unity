/*----------------------------------------------------------------
// author:Cookie(mcx)
// date:2024/5/8
// describe:
//----------------------------------------------------------------*/

using System.Collections.Generic;
using System.Reflection;

namespace EasyFramework.HybridCLR
{
    public interface IHybridCLRManager
    {
        public enum EResult
        {
            Success,
            UpdateVersionError,
            DownloadError,
            LoadError,
        }

        HybridCLRLoadConfig Config { get; }
        IReadOnlyList<Assembly> LoadAssemblies { get; }

        ETask<bool> PreDownloadAsync(bool preLoadAssemblies = true);
        ETask<EResult> EnterAsync();
        ETask<Assembly> LoadAssemblyAsync(string assemblyName);
        bool HasLoadedAssembly(string assemblyName);
    }
}
