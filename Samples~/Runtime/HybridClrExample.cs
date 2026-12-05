using System.Reflection;
#if HYBRIDCLR_PRESENT
using EasyFramework.HybridCLR;
#endif

namespace EasyFramework.Samples.Modules
{
    // 先配置 HybridCLR、业务入口与程序集发布；调用程序集需引用 EasyFramework.HybridCLR，并导入同名命名空间。
    // 配置 DLC 模式并等待框架初始化；resLoaderEditorMode 开启时会跳过 DLC 初始化。
    public static class HybridClrExample
    {
#if HYBRIDCLR_PRESENT
        private static IHybridCLRManager Manager => FHybridCLR.Manager;

        public static async ETask<IHybridCLRManager.EResult> EnterAsync()
        {
            await F.InitializeAsync();
            return await Manager.EnterAsync();
        }

        public static ETask<Assembly> LoadAsync(string assemblyName)
            => Manager.LoadAssemblyAsync(assemblyName);
#endif
    }
}
