/*----------------------------------------------------------------
// author:Cookie(mcx)
// date:2024/5/8
// describe:
//----------------------------------------------------------------*/

using System;
using System.Diagnostics;
using System.IO;
using UnityEngine.Networking;

namespace EasyFramework
{
    internal class DLCManager : Singleton<DLCManager>, IDLCManager, IDLCProgressSource
    {
        private bool _updating;
        private Action<DLCUpdateProgress> _progressChanged;
        private Delegate[] _listeners;
        public DLCUpdateProgress CurrentProgress { get; private set; }
        public event Action<DLCUpdateProgress> ProgressChanged
        {
            add { _progressChanged += value; _listeners = null; }
            remove { _progressChanged -= value; _listeners = null; }
        }

        private void Notify(DLCUpdateProgress value)
        {
            CurrentProgress = value;
            if (_progressChanged == null) return;
            // 只在订阅变化时取快照，传输回调不为每块数据创建委托数组。
            var handlers = _listeners ??= _progressChanged.GetInvocationList();
            foreach (Action<DLCUpdateProgress> handler in handlers)
            {
                try { handler(value); }
                catch (Exception exception) { FDebug.LogException(exception); }
            }
        }

        public async ETask InitializeAsync()
        {
#if UNITY_EDITOR
            if (EasyFrameworkSettings.Instance.resLoaderEditorMode)
            {
                return;
            }
#endif
            if (EasyFrameworkSettings.Instance.resLoaderMode == EResLoaderMode.StreamingAssets)
            {
                var url = $"{EasyFrameworkSettings.Instance.StreamingAssetsDLCPath}/{DLCVersionInfo.FileName}";
                if (await EnterAsync(url, false, streamingAssets: true) != IDLCManager.EResult.Success)
                    throw new InvalidOperationException("DLC manifest initialization failed.");
                return;
            }

            if (!await InitVersionAsync(EasyFrameworkSettings.AppSettings.DLCVersionUrl))
                throw new InvalidOperationException("DLC version initialization failed.");
        }

        public ETask<IDLCManager.EResult> UpdateAsync() => UpdateAsync(null);

        public ETask<IDLCManager.EResult> UpdateAsync(string dlcVersion) => EnterAsync(null, true, dlcVersion);

        internal async ETask<bool> InitVersionAsync(string versionUrl) =>
            await EnterAsync(versionUrl, false) == IDLCManager.EResult.Success;

        private async ETask<IDLCManager.EResult> EnterAsync(string versionUrl, bool downloadAll,
            string versionName = null, bool streamingAssets = false)
        {
            if (_updating) return IDLCManager.EResult.DLCUpdaterError;
            _updating = true;
            var progress = new DLCUpdateOperation(Notify, !downloadAll, versionName);
            try
            {
                if (streamingAssets)
                    return await DLCUpdater.Instance.InitializeAsync(versionUrl, progress)
                        ? IDLCManager.EResult.Success : IDLCManager.EResult.DLCUpdaterError;
                if (downloadAll)
                {
                    if (EasyFrameworkSettings.Instance.resLoaderMode != EResLoaderMode.HotUpdate)
                    {
                        progress.Fail(DLCUpdateError.UnsupportedMode);
                        return IDLCManager.EResult.DLCUpdaterError;
                    }
                    versionUrl = string.IsNullOrEmpty(versionName)
                        ? EasyFrameworkSettings.AppSettings.DLCVersionUrl : DLCHelper.GetDLCVersionURL(versionName);
                }
                progress.Report(DLCUpdateStage.CheckingVersion);
                var version = await ReadVersionAsync(versionUrl);
                if (version == null)
                {
                    progress.Fail(DLCUpdateError.Version);
                    return IDLCManager.EResult.InitVersionError;
                }
                progress.VersionName = version.versionName;
                var result = await DLCUpdater.Instance.UpdateAsync(AssetBundleLoader.Instance, version, downloadAll, progress);
                return result == DLCUpdater.EResult.Success
                    ? IDLCManager.EResult.Success : IDLCManager.EResult.DLCUpdaterError;
            }
            catch
            {
                progress.Fail(streamingAssets ? DLCUpdateError.Manifest : DLCUpdateError.Version);
                throw;
            }
            finally { _updating = false; }
        }

        private static async ETask<DLCVersion> ReadVersionAsync(string versionUrl)
        {
            long start = Stopwatch.GetTimestamp();
            var webRequest = await ETask.UnityWebRequest(versionUrl);
            if (webRequest.result != UnityWebRequest.Result.Success)
            {
                FDebug.LogError($"AppVersionUrl: {versionUrl}\nresult: {webRequest.result}");
                return null;
            }
            if (EasyFrameworkSettings.Instance.dlcDownloadLog)
                FDebug.Log($"DLC download: {Path.GetFileName(webRequest.uri.LocalPath)}, size: {webRequest.downloadedBytes} bytes, time: {(Stopwatch.GetTimestamp() - start) * 1000d / Stopwatch.Frequency:F2} ms");
            FDebug.Log($"AppVersionUrl: {versionUrl}\n{webRequest.downloadHandler.text}");
            
            DLCVersion dlcVersion;
            try { dlcVersion = ConfigHelper.LoadFromText<DLCVersion>(webRequest.downloadHandler.text); }
            catch (ArgumentException error)
            {
                FDebug.LogError($"Invalid DLC version: {error.Message}");
                return null;
            }
            if (dlcVersion == null)
            {
                FDebug.LogError($"DLCManager init dlcVersion is null");
                return null;
            }

            var localIndex = EasyFrameworkSettings.Instance.dlcVersionIndex;
            if (dlcVersion.versionIndex > localIndex)
            {
                FDebug.LogError($"DLCManager init failed because version too low. {localIndex} - {dlcVersion.versionIndex}");
                return null;
            }
            
            if (string.IsNullOrWhiteSpace(dlcVersion.versionName) || string.IsNullOrWhiteSpace(dlcVersion.dlcVersionInfoUid))
            {
                FDebug.LogError("DLC version has no name or manifest UID.");
                return null;
            }
            return dlcVersion;
        }

        public string GetFileName(string resName) => DLCUpdater.Instance.GetFileName(resName);
        public string GetFilePath(string resName) => DLCUpdater.Instance.GetFilePath(resName);
        public bool Exists(string resName) => DLCUpdater.Instance.Exists(resName);
        public ETask<bool> DownloadAsync(string resName) => DLCUpdater.Instance.DownloadAsync(resName);
        public ETask<bool> DownloadAsync(string resName, out string filePath)
        {
            filePath = DLCUpdater.Instance.GetFilePath(resName);
            return DLCUpdater.Instance.DownloadAsync(resName);
        }
    }
}
