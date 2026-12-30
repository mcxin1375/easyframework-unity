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
    internal class DLCManager : Singleton<DLCManager>, IDLCManager
    {
        private bool _updating;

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
                if (!await DLCUpdater.Instance.InitializeAsync(url))
                    throw new InvalidOperationException("DLC manifest initialization failed.");
                return;
            }

            if (!await InitVersionAsync(EasyFrameworkSettings.AppSettings.DLCVersionUrl))
                throw new InvalidOperationException("DLC version initialization failed.");
        }

        public ETask<IDLCManager.EResult> UpdateAsync() => UpdateAsync(null);

        public ETask<IDLCManager.EResult> UpdateAsync(string dlcVersion)
        {
            if (EasyFrameworkSettings.Instance.resLoaderMode != EResLoaderMode.HotUpdate)
                return ETask.FromResult(IDLCManager.EResult.DLCUpdaterError);

            return EnterAsync(string.IsNullOrEmpty(dlcVersion)
                ? EasyFrameworkSettings.AppSettings.DLCVersionUrl : DLCHelper.GetDLCVersionURL(dlcVersion));
        }

        internal async ETask<bool> InitVersionAsync(string versionUrl) =>
            await EnterAsync(versionUrl, false) == IDLCManager.EResult.Success;

        private async ETask<IDLCManager.EResult> EnterAsync(string versionUrl, bool downloadAll = true)
        {
            if (_updating) return IDLCManager.EResult.DLCUpdaterError;
            _updating = true;
            try
            {
                var version = await ReadVersionAsync(versionUrl);
                if (version == null) return IDLCManager.EResult.InitVersionError;
                var result = await DLCUpdater.Instance.UpdateAsync(AssetBundleLoader.Instance, version, downloadAll);
                return result == DLCUpdater.EResult.Success
                    ? IDLCManager.EResult.Success : IDLCManager.EResult.DLCUpdaterError;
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
