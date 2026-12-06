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
        public enum EState
        {
            None,
            UpdateVersion,
            UpdateVersionInfo,
            Completed,
        }
        
        public EState State { get; private set; }
        public bool Initialized { get; private set; }
        
        public DLCConfig Config => DLCConfig.Instance;

        public async ETask InitializeAsync()
        {
#if UNITY_EDITOR
            if (EasyFrameworkSettings.Instance.resLoaderEditorMode)
            {
                return;
            }
#endif
            try
            {
                switch (EasyFrameworkSettings.Instance.resLoaderMode)
                {
                    case EResLoaderMode.StreamingAssets:
                    
                        var url = $"{EasyFrameworkSettings.Instance.StreamingAssetsDLCPath}/{DLCVersionInfo.FileName}";
                        if (!await DLCUpdater.Instance.InitializeAsync(url))
                            throw new InvalidOperationException("DLC manifest initialization failed.");
                    
                        break;
                    case EResLoaderMode.HotUpdate:
                    
                        var versionUrl = EasyFrameworkSettings.AppSettings.DLCVersionUrl;
                        if (!await InitVersionAsync(versionUrl))
                            throw new InvalidOperationException("DLC version initialization failed.");
                        if (!await DLCUpdater.Instance.InitializeAsync())
                            throw new InvalidOperationException("DLC manifest initialization failed.");
                    
                        break;
                }
            }
            catch (Exception e)
            {
                FDebug.LogException(e);
                throw;
            }
        }

        public ETask<IDLCManager.EResult> UpdateAsync()
        {
            var versionUrl = EasyFrameworkSettings.AppSettings.DLCVersionUrl;
            return EnterAsync(versionUrl);
        }
        public ETask<IDLCManager.EResult> UpdateAsync(string dlcVersion)
        {
            var versionUrl = DLCHelper.GetDLCVersionURL(dlcVersion);
            return EnterAsync(versionUrl);
        }
        public async ETask<IDLCManager.EResult> EnterAsync(string dlcVersionUrl)
        {
            var initResult = await InitVersionAsync(dlcVersionUrl);
            if (!initResult) return IDLCManager.EResult.InitVersionError;
            
            var updateResult = await DLCUpdater.Instance.UpdateAsync();
            if (updateResult != DLCUpdater.EResult.Success) return IDLCManager.EResult.DLCUpdaterError;
            
            return IDLCManager.EResult.Success;
        }

        public async ETask<bool> InitVersionAsync(string versionUrl)
        {
            long start = Stopwatch.GetTimestamp();
            var webRequest = await ETask.UnityWebRequest(versionUrl);
            if (webRequest.result != UnityWebRequest.Result.Success)
            {
                FDebug.LogError($"AppVersionUrl: {versionUrl}\nresult: {webRequest.result}");
                return false;
            }
            if (EasyFrameworkSettings.Instance.dlcDownloadLog)
                FDebug.Log($"DLC download: {Path.GetFileName(webRequest.uri.LocalPath)}, size: {webRequest.downloadedBytes} bytes, time: {(Stopwatch.GetTimestamp() - start) * 1000d / Stopwatch.Frequency:F2} ms");
            FDebug.Log($"AppVersionUrl: {versionUrl}\n{webRequest.downloadHandler.text}");
            
            var dlcVersion = ConfigHelper.LoadFromText<DLCVersion>(webRequest.downloadHandler.text);
            if (dlcVersion == null)
            {
                FDebug.LogError($"DLCManager init dlcVersion is null");
                return false;
            }

            var localIndex = EasyFrameworkSettings.Instance.dlcVersionIndex;
            if (dlcVersion.versionIndex > localIndex)
            {
                FDebug.LogError($"DLCManager init failed because version too low. {localIndex} - {dlcVersion.versionIndex}");
                return false;
            }
            
            Config.dlcVersion = dlcVersion;
            Config.Save();
            
            FDebug.Log($"DLCVersion index to: {dlcVersion.versionName}, {dlcVersion.versionUid}");

            return true;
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
