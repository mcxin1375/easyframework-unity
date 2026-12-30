/*----------------------------------------------------------------
// author:Cookie(mcx)
// date:2024/5/8
// describe:
//----------------------------------------------------------------*/

namespace EasyFramework
{
    /// <summary>在初始化后查询与下载当前 DLC 资源。切换热更版本应在业务加载前或释放所有 Bundle 请求后执行。</summary>
    public interface IDLCManager
    {
        /// <summary>热更模式下下载当前发布版本。Success 表示文件、清单和资源索引已全部就绪。</summary>
        ETask<EResult> UpdateAsync();
        /// <summary>按版本名更新。版本不兼容返回 InitVersionError，下载或切换失败返回 DLCUpdaterError 并保留旧版。</summary>
        ETask<EResult> UpdateAsync(string dlcVersion);

        /// <summary>按资源逻辑名查询当前清单中的物理文件名，未知时返回 null。</summary>
        string GetFileName(string resName);
        /// <summary>返回当前缓存目标路径，未知时为空字符串。路径存在与内容可用性请用 Exists 判断。</summary>
        string GetFilePath(string resName);
        /// <summary>同步检查缓存文件的长度和 MD5。会读取文件内容，避免放在每帧调用中。</summary>
        bool Exists(string resName);
        /// <summary>确保缓存文件可用，已校验的文件可直接使用。下载或校验失败返回 false。</summary>
        ETask<bool> DownloadAsync(string resName);
        /// <summary>立即给出目标路径。只有等待任务返回 true 后才可读取该路径。</summary>
        ETask<bool> DownloadAsync(string resName, out string filePath);
        
        public enum EResult
        {
            Success,
            InitVersionError,
            DLCUpdaterError,
        }
    }
}
