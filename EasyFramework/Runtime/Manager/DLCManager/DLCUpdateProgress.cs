using System;

namespace EasyFramework
{
    /// <summary>可选的 DLC 初始化与更新进度。通过 F.DLCManager 获取，调用方在退出时移除订阅。</summary>
    public interface IDLCProgressSource
    {
        DLCUpdateProgress CurrentProgress { get; }
        event Action<DLCUpdateProgress> ProgressChanged;
    }

    public enum DLCUpdateStage
    {
        Idle, CheckingVersion, ReadingManifest, Downloading, Verifying, Switching, Succeeded, Failed
    }

    public enum DLCUpdateError
    {
        None, UnsupportedMode, Version, Manifest, InUse, Download, Verification, Index, Publication
    }

    /// <summary>一次初始化或显式更新的快照。文件按物理文件名去重，不含版本查询与清单文本的流量。</summary>
    public readonly struct DLCUpdateProgress
    {
        public readonly DLCUpdateStage Stage;
        public readonly DLCUpdateError Error;
        public readonly string VersionName;
        public readonly string FailedResource;
        /// <summary>初始化可能只准备资源索引，不代表全量文件已下载。</summary>
        public readonly bool IsInitialization;
        public readonly int TotalFiles;
        public readonly int CompletedFiles;
        public readonly int CachedFiles;
        public readonly long TotalBytes;
        /// <summary>本轮需要下载的文件总长度，不含有效缓存。</summary>
        public readonly long DownloadBytes;
        /// <summary>已确认可用的文件字节，包括缓存命中。</summary>
        public readonly long VerifiedBytes;
        /// <summary>传输中、尚未通过校验的字节。文件完成或失败后移除。</summary>
        public readonly long InFlightBytes;

        /// <summary>文件准备进度。是否已成功切换版本必须检查 Stage 或 UpdateAsync 的返回值。</summary>
        public float Progress => Stage == DLCUpdateStage.Succeeded ? 1f
            : TotalBytes > 0 ? (float)(VerifiedBytes + InFlightBytes) / TotalBytes
            : TotalFiles > 0 ? (float)CompletedFiles / TotalFiles : 0f;

        internal DLCUpdateProgress(DLCUpdateOperation operation, DLCUpdateStage stage, DLCUpdateError error, string failedResource)
        {
            Stage = stage;
            Error = error;
            VersionName = operation.VersionName;
            FailedResource = failedResource;
            IsInitialization = operation.IsInitialization;
            TotalFiles = operation.TotalFiles;
            CompletedFiles = operation.CompletedFiles;
            CachedFiles = operation.CachedFiles;
            TotalBytes = operation.TotalBytes;
            DownloadBytes = operation.TotalBytes - operation.CachedBytes;
            VerifiedBytes = operation.VerifiedBytes;
            InFlightBytes = operation.InFlightBytes;
        }
    }

    // 同一轮的并发请求共用计数。在全部请求收尾后只发布一次终态。
    internal sealed class DLCUpdateOperation
    {
        private readonly Action<DLCUpdateProgress> _notify;
        public readonly bool IsInitialization;
        public string VersionName;
        public int TotalFiles, CompletedFiles, CachedFiles;
        public long TotalBytes, VerifiedBytes, CachedBytes, InFlightBytes;
        private DLCUpdateError _fileError;
        private string _failedResource;

        public DLCUpdateOperation(Action<DLCUpdateProgress> notify, bool isInitialization, string versionName = null)
        {
            _notify = notify;
            IsInitialization = isInitialization;
            VersionName = versionName;
        }

        public void Report(DLCUpdateStage stage) =>
            _notify(new DLCUpdateProgress(this, stage, DLCUpdateError.None, null));

        public void Fail(DLCUpdateError error) =>
            _notify(new DLCUpdateProgress(this, DLCUpdateStage.Failed, _fileError == DLCUpdateError.None ? error : _fileError, _failedResource));

        public void CompleteFile(HashFileInfo file, bool cached, DLCUpdateError error = DLCUpdateError.None)
        {
            if (error != DLCUpdateError.None)
            {
                if (_fileError == DLCUpdateError.None)
                {
                    _fileError = error;
                    _failedResource = file.resName;
                }
                return;
            }
            CompletedFiles++;
            VerifiedBytes += file.length;
            if (!cached) return;
            CachedFiles++;
            CachedBytes += file.length;
        }
    }
}
