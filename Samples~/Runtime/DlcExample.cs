using System;
using EasyFramework;

namespace EasyFramework.Samples.Modules
{
    // 配置 AppSettings 的版本服务、DLC URL、匹配平台清单与专用缓存目录后显式调用。
    // Update 会更新版本和资源；Editor 资源模式成功不代表发布配置已验证。
    public static class DlcExample
    {
        public static async ETask<IDLCManager.EResult> UpdateAsync()
        {
            await F.InitializeAsync();
            var result = await F.DLCManager.UpdateAsync();
            FDebug.Log($"DLC 更新结果：{result}");
            return result;
        }

        public static async ETask<IDLCManager.EResult> UpdateVersionAsync(string version)
        {
            await F.InitializeAsync();
            return await F.DLCManager.UpdateAsync(version);
        }

        // 在业务首次加载资源前调用。进度是文件准备比例，版本启用仍以返回结果为准。
        public static async ETask<IDLCManager.EResult> UpdateWithProgressAsync(Action<DLCUpdateProgress> onProgress)
        {
            if (onProgress == null) throw new ArgumentNullException(nameof(onProgress));
            await F.InitializeAsync();
            var manager = F.DLCManager;
            if (manager is not IDLCProgressSource source) return await manager.UpdateAsync();
            source.ProgressChanged += onProgress;
            try { return await manager.UpdateAsync(); }
            finally { source.ProgressChanged -= onProgress; }
        }

        // 以下查询和直接下载入口在初始化后调用；Exists 同时校验清单长度与 MD5。
        public static bool Exists(string resourceName) => F.DLCManager.Exists(resourceName);
        public static string GetFileName(string resourceName) => F.DLCManager.GetFileName(resourceName);
        public static string GetFilePath(string resourceName) => F.DLCManager.GetFilePath(resourceName);
        public static ETask<bool> DownloadAsync(string resourceName) => F.DLCManager.DownloadAsync(resourceName);

        // out 路径不是完成通知，必须 await 返回任务并检查 bool 后才读文件。
        public static ETask<bool> DownloadAsync(string resourceName, out string filePath)
            => F.DLCManager.DownloadAsync(resourceName, out filePath);

        public static async ETask<string> DownloadAndGetPathAsync(string resourceName)
        {
            bool downloaded = await F.DLCManager.DownloadAsync(resourceName, out var filePath);
            return downloaded ? filePath : string.Empty;
        }

        public static async ETask<string> EnsureFileAsync(string resourceName)
        {
            if (string.IsNullOrEmpty(resourceName))
                throw new ArgumentException("请传入 DLC 清单中的资源名。", nameof(resourceName));

            await F.InitializeAsync();
            if (!F.DLCManager.Exists(resourceName))
            {
                bool downloaded = await F.DLCManager.DownloadAsync(resourceName);
                if (!downloaded) return null;
            }

            // 查询路径本身不保证文件存在；先完成校验或下载。
            return F.DLCManager.Exists(resourceName)
                ? F.DLCManager.GetFilePath(resourceName)
                : null;
        }
    }
}
