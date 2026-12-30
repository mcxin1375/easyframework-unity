/*----------------------------------------------------------------
// author:Cookie(mcx)
// date:2024/5/8
// describe:
//----------------------------------------------------------------*/

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
#if !UNITY_WEBGL
using System.Net.Http;
#endif
using System.Threading;
using System.Threading.Tasks;
using UnityEngine.Networking;

namespace EasyFramework
{
    internal class DLCUpdater : Singleton<DLCUpdater>
    {
        public enum EResult
        {
            Success,
            VersionError,
            DownloadError,
        }
        
        public string DLCVersionInfoLocalFile => Path.Combine(_dlcPath, DLCVersionInfo.FileName);
        public DLCVersionInfo VersionInfo { get; private set; }

        protected virtual string VersionUid => DLCConfig.Instance.DLCVersionInfoUid;
        protected virtual string ServerUrl => DLCConfig.Instance.DLCServerUrl;

        private readonly string _dlcPath;
        private readonly SemaphoreSlim _downloadSlots;
        private readonly Dictionary<string, FileDownload> _downloads = new();
        private string _currentServerUrl;

        public DLCUpdater() : this(EasyFrameworkSettings.Instance.DLCPath, EasyFrameworkSettings.Instance.downloadParallel) { }

        internal DLCUpdater(string dlcPath, int parallel = 3)
        {
            _dlcPath = Path.GetFullPath(dlcPath);
            _downloadSlots = new SemaphoreSlim(Math.Max(1, parallel));
        }

        public ETask<EResult> UpdateAsync(AssetBundleLoader loader = null, DLCVersion version = null,
            bool downloadAll = true, DLCUpdateOperation progress = null)
            => ActivateAsync(null, downloadAll, loader, version, progress);

        public string GetResServerUrl(string resName)
        {
            var info = GetFileInfo(resName);
            if (info == null) return string.Empty;
            return $"{_currentServerUrl}/{info.fileName}";
        }

        public string GetFileName(string resName) => GetFileInfo(resName)?.fileName;
        public string GetFilePath(string resName)
        {
            var info = GetFileInfo(resName);
            return info == null ? string.Empty : Path.Combine(_dlcPath, info.fileName);
        }

        public bool Exists(string resName)
        {
            var info = GetFileInfo(resName);
            return info != null && IsValidFile(Path.Combine(_dlcPath, info.fileName), info);
        }

        public async ETask<bool> DownloadAsync(string resName)
        {
            var filePath = await DownloadAndReturnFileAsync(resName);
            return !filePath.IsNullOrWhiteSpace();
        }

        public async ETask<string> DownloadAndReturnFileAsync(string resName)
        {
            var versionInfo = VersionInfo;
            var info = GetFileInfo(resName);
            if (info == null) return string.Empty;
            var file = await GetOrDownloadAsync(info, _currentServerUrl);
            return VersionInfo == versionInfo ? file : string.Empty;
        }

        public async ETask<bool> InitializeAsync(string url = null, DLCUpdateOperation progress = null) =>
            await ActivateAsync(url, false, null, null, progress) == EResult.Success;

        private async ETask<EResult> ActivateAsync(string url, bool downloadAll, AssetBundleLoader loader,
            DLCVersion version, DLCUpdateOperation progress)
        {
            var error = DLCUpdateError.Manifest;
            EResult Fail(DLCUpdateError reason)
            {
                progress?.Fail(reason);
                return reason == DLCUpdateError.Download ? EResult.DownloadError : EResult.VersionError;
            }

            try
            {
                progress?.Report(DLCUpdateStage.ReadingManifest);
                var previous = VersionInfo;
                var uid = version?.dlcVersionInfoUid ?? VersionUid;
                var server = version == null ? ServerUrl : DLCHelper.GetDLCResListURL(version.versionName);
                var candidate = await ReadManifestAsync(uid, server, url);
                if (candidate == null) return Fail(DLCUpdateError.Manifest);

                // 同一版本可在运行时补全文件。不同版本只在业务加载前或完全释放后切换。
                bool replaceIndex = loader != null && (candidate != previous || loader.Manifest == null);
                if (replaceIndex && !loader.CanChangeVersion) return Fail(DLCUpdateError.InUse);
                var indexFile = replaceIndex ? candidate.GetFileInfo(AssetBundleManifest.FileName) : null;
                if (replaceIndex && indexFile == null) return Fail(DLCUpdateError.Index);
                error = DLCUpdateError.Download;
                if ((downloadAll || replaceIndex) &&
                    !await PrepareFilesAsync(downloadAll ? candidate.hashFiles : new[] { indexFile }, server, progress))
                    return Fail(DLCUpdateError.Download);

                // 观察者可在回调中发起业务加载，因此最后一次占用检查必须放在通知之后。
                progress?.Report(DLCUpdateStage.Switching);
                if (replaceIndex)
                {
                    error = DLCUpdateError.Index;
                    var path = Path.Combine(_dlcPath, indexFile.fileName);
                    var index = AssetBundleLoader.PrepareIndex(File.ReadAllText(path), _dlcPath, candidate.GetFileName);
                    if (previous != VersionInfo || !loader.CanChangeVersion) return Fail(DLCUpdateError.InUse);
                    error = DLCUpdateError.Publication;
                    Publish(candidate, server, version);
                    loader.ApplyIndex(index);
                }
                else
                {
                    if (previous != VersionInfo || version == null && (uid != VersionUid || server != ServerUrl))
                        return Fail(DLCUpdateError.InUse);
                    if (candidate == previous && server == _currentServerUrl && version == null)
                    {
                        progress?.Report(DLCUpdateStage.Succeeded);
                        return EResult.Success;
                    }
                    error = DLCUpdateError.Publication;
                    Publish(candidate, server, version);
                }

                DeleteUnversionedFiles();
                progress?.Report(DLCUpdateStage.Succeeded);
                return EResult.Success;
            }
            catch (Exception e)
            {
                FDebug.LogException(e);
                return Fail(error);
            }
        }

        private async Task<bool> PrepareFilesAsync(HashFileInfo[] files, string server, DLCUpdateOperation progress)
        {
            // 注册完整计划后才启动传输，避免同步完成的请求导致总量来回变化。
            var names = new HashSet<string>();
            var pending = new List<HashFileInfo>();
            foreach (var info in files)
            {
                if (!names.Add(info.fileName)) continue;
                if (progress != null)
                {
                    progress.TotalFiles++;
                    progress.TotalBytes = checked(progress.TotalBytes + info.length);
                }
                if (IsValidFile(Path.Combine(_dlcPath, info.fileName), info))
                    progress?.CompleteFile(info, true);
                else
                    pending.Add(info);
            }

            if (pending.Count == 0)
            {
                progress?.Report(DLCUpdateStage.Verifying);
                return true;
            }
            progress?.Report(DLCUpdateStage.Downloading);
            var tasks = new List<Task<string>>(pending.Count);
            foreach (var info in pending) tasks.Add(GetOrDownloadAsync(info, server, progress, cacheChecked: true));
            return !(await Task.WhenAll(tasks)).Any(string.IsNullOrEmpty);
        }

        private async ETask<DLCVersionInfo> ReadManifestAsync(string uid, string server, string url)
        {
            if (string.IsNullOrEmpty(url))
            {
                if (VersionInfo != null && VersionInfo.uid == uid) return VersionInfo;
                if (File.Exists(DLCVersionInfoLocalFile))
                {
                    try
                    {
                        var local = LoadVersionInfo(File.ReadAllText(DLCVersionInfoLocalFile));
                        if (IsValidVersion(local, uid))
                        {
                            local.RefreshNames();
                            return local;
                        }
                    }
                    catch (Exception e) { FDebug.LogException(e); }
                }
                url = $"{server}/{DLCVersionInfo.FileName}";
            }
            else uid = null; // StreamingAssets 的显式清单不依赖历史热更 UID。

            var result = LoadVersionInfo(await LoadTextAsync(url));
            if (!IsValidVersion(result, uid)) return null;
            result.RefreshNames();
            return result;
        }

        private void Publish(DLCVersionInfo candidate, string server, DLCVersion version)
        {
            string tempManifest = FileHelper.CreateDownloadTempPath(DLCVersionInfoLocalFile);
            string tempConfig = null;
            try
            {
                ConfigHelper.Save(candidate, tempManifest);
                if (version == null)
                    FileHelper.ReplaceFileFromTemp(tempManifest, DLCVersionInfoLocalFile);
                else
                {
                    var config = DLCConfig.Instance;
                    tempConfig = FileHelper.CreateTempPath(config.FilePath);
                    ConfigHelper.Save(new DLCConfig { mainResUid = config.mainResUid, dlcVersion = version }, tempConfig);
                    FileHelper.ReplacePathsFromTemp(new[] { (tempManifest, DLCVersionInfoLocalFile), (tempConfig, config.FilePath) });
                    config.dlcVersion = version;
                    config.Refresh();
                }
                VersionInfo = candidate;
                _currentServerUrl = server;
            }
            finally
            {
                FileHelper.DeleteFile(tempManifest);
                FileHelper.DeleteFile(tempConfig);
            }
        }

        public void DeleteUnversionedFiles()
        {
            if (!IsValidVersion(VersionInfo, null) || !Directory.Exists(_dlcPath)) return;
            try
            {
                if ((File.GetAttributes(_dlcPath) & FileAttributes.ReparsePoint) != 0) return;
                var filesToKeep = VersionInfo.hashFiles.Select(info => info.fileName).ToHashSet(StringComparer.OrdinalIgnoreCase);
                foreach (var file in Directory.GetFiles(_dlcPath))
                {
                    var fileName = Path.GetFileName(file);
                    if (filesToKeep.Contains(fileName) || FileHelper.ExtractMD5FromFileName(fileName) == null) continue;
                    if ((File.GetAttributes(file) & FileAttributes.ReparsePoint) != 0) continue;
                    lock (_downloads) if (_downloads.ContainsKey(file)) continue;
                    File.Delete(file);
                    FDebug.Log($"Delete: {file}");
                }
            }
            catch (Exception e) { FDebug.LogException(e); }
        }

        private HashFileInfo GetFileInfo(string resName) =>
            string.IsNullOrEmpty(resName) ? null : VersionInfo?.GetFileInfo(resName);

        private static DLCVersionInfo LoadVersionInfo(string content) =>
            ConfigHelper.LoadFromText<DLCVersionInfo>(content, EConfigType.Newtonsoft, EConfigEncrypt.None, null);

        private static bool IsValidVersion(DLCVersionInfo versionInfo, string uid)
        {
            if (versionInfo == null || string.IsNullOrWhiteSpace(versionInfo.uid) || versionInfo.hashFiles == null) return false;
            if (!string.IsNullOrEmpty(uid) && versionInfo.uid != uid) return false;
            var names = new HashSet<string>();
            var lengths = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
            foreach (var info in versionInfo.hashFiles)
            {
                if (info == null || string.IsNullOrWhiteSpace(info.resName) || !names.Add(info.resName) || info.length < 0) return false;
                if (string.IsNullOrEmpty(info.fileName) || info.fileName.IndexOfAny(new[] { '/', '\\', ':' }) >= 0) return false;
                if (info.fileName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || FileHelper.ExtractMD5FromFileName(info.fileName) == null) return false;
                if (lengths.TryGetValue(info.fileName, out var length) && length != info.length) return false;
                lengths[info.fileName] = info.length;
            }
            return true;
        }

        private static bool IsValidFile(string file, HashFileInfo info)
        {
            try { return FileHelper.VerifyFileIntegrity(file, info.length, FileHelper.ExtractMD5FromFileName(info.fileName)); }
            catch (Exception e) { FDebug.LogException(e); return false; }
        }

        // 同一个物理文件可先由按需加载发起，再被整版更新加入。
        private sealed class FileDownload : TaskCompletionSource<string>, IHttpReceiver
        {
            private DLCUpdateOperation _progress;
            private readonly HashFileInfo _file;
            private long _received;

            public FileDownload(HashFileInfo file) => _file = file;

            public void Track(DLCUpdateOperation progress)
            {
                if (progress == null) return;
                _progress = progress;
                progress.InFlightBytes += _received;
                if (_received > 0) progress.Report(DLCUpdateStage.Downloading);
            }

            public void OnProgress(int requestIndex, ulong bytesReceived)
            {
                var bytes = (long)Math.Min(bytesReceived, (ulong)_file.length);
                var delta = bytes - _received;
                _received = bytes;
                if (_progress == null || delta == 0) return;
                _progress.InFlightBytes += delta;
                _progress.Report(DLCUpdateStage.Downloading);
            }

            public void Verifying() => _progress?.Report(DLCUpdateStage.Verifying);

            public void Finish(string result, bool cached, DLCUpdateError error)
            {
                if (_progress != null)
                {
                    _progress.InFlightBytes -= _received;
                    _progress.CompleteFile(_file, cached, error);
                    if (error == DLCUpdateError.None) _progress.Report(DLCUpdateStage.Verifying);
                }
                TrySetResult(result);
            }
        }

        private Task<string> GetOrDownloadAsync(HashFileInfo info, string serverUrl,
            DLCUpdateOperation progress = null, bool cacheChecked = false)
        {
            var file = Path.Combine(_dlcPath, info.fileName);
            if (!cacheChecked && IsValidFile(file, info)) return Task.FromResult(file);
            FileDownload completion;
            bool start;
            lock (_downloads)
            {
                start = !_downloads.TryGetValue(file, out completion);
                if (start)
                {
                    completion = new FileDownload(info);
                    _downloads.Add(file, completion);
                }
            }
            completion.Track(progress);
            if (start) _ = DownloadAsync(info, serverUrl, file, completion);
            return completion.Task;
        }

        private async Task DownloadAsync(HashFileInfo info, string serverUrl, string file, FileDownload completion)
        {
            var result = string.Empty;
            var error = DLCUpdateError.Download;
            string tempFile = null;
            await _downloadSlots.WaitAsync();
            try
            {
                if (IsValidFile(file, info)) result = file;
                else
                {
                    tempFile = FileHelper.CreateDownloadTempPath(file);
                    bool streamingAssets = EasyFrameworkSettings.Instance.resLoaderMode == EResLoaderMode.StreamingAssets;
                    long start = Stopwatch.GetTimestamp();
                    bool success = streamingAssets
                        ? await DownloadWithUnityWebRequestAsync($"{EasyFrameworkSettings.Instance.StreamingAssetsDLCPath}/{info.fileName}", tempFile, completion)
                        : await DownloadFileAsync($"{serverUrl}/{info.fileName}", tempFile, completion);
                    long elapsed = Stopwatch.GetTimestamp() - start;
                    if (success)
                    {
                        error = DLCUpdateError.Verification;
                        completion.Verifying();
                        if (!IsValidFile(tempFile, info)) return;
                        error = DLCUpdateError.Publication;
                        FileHelper.ReplaceFileFromTemp(tempFile, file);
                        result = file;
                        if (EasyFrameworkSettings.Instance.dlcDownloadLog)
                            FDebug.Log($"DLC download: {info.fileName} ({info.resName}), size: {info.length} bytes, time: {elapsed * 1000d / Stopwatch.Frequency:F2} ms");
                    }
                }
            }
            catch (Exception e) { FDebug.LogException(e); }
            finally
            {
                FileHelper.DeleteFile(tempFile);
                _downloadSlots.Release();
                lock (_downloads) _downloads.Remove(file);
                completion.Finish(result, tempFile == null, string.IsNullOrEmpty(result) ? error : DLCUpdateError.None);
            }
        }

        private static async ETask<bool> DownloadWithUnityWebRequestAsync(string url, string file, IHttpReceiver receiver)
        {
            var request = await ETask.UnityWebRequest(url, receiver);
            if (request == null || request.result != UnityWebRequest.Result.Success) return false;
            File.WriteAllBytes(file, request.downloadHandler.data);
            return true;
        }

        protected virtual async ETask<string> LoadTextAsync(string url)
        {
            long start = Stopwatch.GetTimestamp();
            var request = await ETask.UnityWebRequest(url);
            if (request == null || request.result != UnityWebRequest.Result.Success) return null;
            if (EasyFrameworkSettings.Instance.dlcDownloadLog)
                FDebug.Log($"DLC download: {Path.GetFileName(request.uri.LocalPath)}, size: {request.downloadedBytes} bytes, time: {(Stopwatch.GetTimestamp() - start) * 1000d / Stopwatch.Frequency:F2} ms");
            return request.downloadHandler.text;
        }

        protected virtual ETask<bool> DownloadFileAsync(string url, string file, IHttpReceiver receiver)
        {
#if UNITY_WEBGL
            return DownloadWithUnityWebRequestAsync(url, file, receiver);
#else
            return Singleton<HttpClient>.Instance.DownloadAsync(url, file, httpReceiver: receiver);
#endif
        }
    }
}
