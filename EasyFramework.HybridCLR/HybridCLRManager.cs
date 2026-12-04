/*----------------------------------------------------------------
// author:Cookie(mcx)
// date:2024/5/8
// describe:
//----------------------------------------------------------------*/

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace EasyFramework.HybridCLR
{
    public interface IHybridCLREditorBridge
    {
        HybridCLRBuilderVersion HybridCLRBuilderVersion { get; }
    }

    public class HybridCLRManager : Singleton<HybridCLRManager>
    {
        public const string FileExtension = ".bytes";
        
        public EState State { get; private set; }
        
        public enum EResult
        {
            Success,
            UpdateVersionError,
            DownloadError,
            LoadError,
        }
        public enum EState
        {
            None,
            UpdateVersion,
            Downloading,
            Loading,
            Completed,
        }

        public enum ELoadType
        {
            Dll,
            MetaData
        }

        private readonly List<Assembly> _assemblies = new();
        private HybridCLRBuilderVersion _versionInfo;
        private Action<EResult> _callback = null;
        
        public void Enter(Action<EResult> callback = null)
        {
            if (State != EState.None || State == EState.Completed)
            {
                Debug.LogError($"HybridCLRManager is busying, current state: {State}");
                return;
            }

            _callback = callback;
            EnterState(EState.UpdateVersion);
        }

        public void EnterEditor(Action<EResult> callback = null)
        {
            if (State != EState.None || State == EState.Completed)
            {
                Debug.LogError($"HybridCLRManager is busying, current state: {State}");
                return;
            }
            
            _callback = callback;
            if (Application.isEditor) HybridCLRLoadingEditor();
        }

        public async ETask<Assembly> LoadAsync(string assemblyName, ELoadType loadType = ELoadType.Dll)
        {
            if (Application.isEditor)
            {
                Assembly assemblyEditor = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == assemblyName);
                HybridCLRHelper.Enter(assemblyEditor);
                return assemblyEditor;
            }
            
            // var result = await F.DLCManager.DownloadFileAsync(assemblyName);
            // if (result)
            // {
            //     switch (loadType)
            //     {
            //         case ELoadType.Dll:
            //             
            //             var dllDataFile = $"{EasyFrameworkSettings.Instance.DLCPath}/{assemblyName}{FileExtension}";
            //             var dllPdbDataFile = $"{EasyFrameworkSettings.Instance.DLCPath}/{assemblyName}.pdb{FileExtension}";
            //             
            //             var assembly = HybridCLRHelper.LoadDll(dllDataFile, dllPdbDataFile);
            //             _assemblies.Add(assembly);
            //             
            //             HybridCLRHelper.Enter(assembly);
            //
            //             return assembly;
            //         case ELoadType.MetaData:
            //             var metaDataFileName = assemblyName.EndsWith(FileExtension)
            //                 ? assemblyName
            //                 : $"{assemblyName}{FileExtension}";
            //             var metaDataFile = $"{EasyFrameworkSettings.Instance.DLCPath}/{metaDataFileName}";
            //             HybridCLRHelper.LoadMetaData(metaDataFile);
            //             
            //             break;
            //     }
            // }
            return null;
        }

        private void OnCompleted(EResult result)
        {
            State = EState.Completed;
            _callback?.Invoke(result);
            _callback = null;
        }

        private void EnterState(EState state)
        {
            State = state;
            switch (state)
            {
                case EState.UpdateVersion:
                    UpdateVersion();
                    break;
                case EState.Downloading:
                    DownloadFiles();
                    break;
                case EState.Loading:
                    if (Application.isEditor) HybridCLRLoadingEditor();
                    else HybridCLRLoading();
                    break;
            }
        }

        private void UpdateVersion()
        {
            // if (F.LocalStorageManager.Exists(HybridCLRBuilderVersion.FileName, ELocalStorageType.DLC))
            // {
            //     _versionInfo = F.LocalStorageManager.LoadObject<HybridCLRBuilderVersion>(HybridCLRBuilderVersion.FileName, ELocalStorageType.DLC);
            //     EnterState(EState.Loading);
            //     return;
            // }
            //
            // FDebug.Log($"更新版本：{HybridCLRBuilderVersion.FileName}");
            // F.DLCManager.DownloadFile(HybridCLRBuilderVersion.FileName, b =>
            // {
            //     FDebug.Log($"更新版本：{HybridCLRBuilderVersion.FileName}, {b}");
            //     if (b)
            //     {
            //         _versionInfo = F.LocalStorageManager.LoadObject<HybridCLRBuilderVersion>(HybridCLRBuilderVersion.FileName, ELocalStorageType.DLC);
            //         EnterState(EState.Downloading);
            //     }
            //     else
            //     {
            //         OnCompleted(EResult.UpdateVersionError);
            //     }
            // });
        }

        private void DownloadFiles()
        {
            List<string> tmpList = new();
            if (_versionInfo.stripDlls?.Length > 0)
            {
                foreach (var stripDll in _versionInfo.stripDlls)
                {
                    var fileName = $"{stripDll}{FileExtension}";
                    tmpList.Add(fileName);
                }
            }
            if (_versionInfo.allDlls?.Length > 0)
            {
                foreach (var dllName in _versionInfo.allDlls)
                {
                    var fileName = $"{dllName}{FileExtension}";
                    var pdbFileName = $"{dllName}.pdb{FileExtension}";
                    tmpList.Add(fileName);
                    tmpList.Add(pdbFileName);
                }
            }
            // F.DLCManager.DownloadFiles(tmpList.ToArray(), b =>
            // {
            //     if (b)
            //     {
            //         EnterState(EState.Loading);
            //     }
            //     else
            //     {
            //         OnCompleted(EResult.DownloadError);
            //     }
            // });
        }

        private void HybridCLRLoading()
        {
            // try
            // {
            //     if (_versionInfo.stripDlls?.Length > 0)
            //     {
            //         for (int i = 0; i < _versionInfo.stripDlls.Length; i++)
            //         {
            //             var stripDll = _versionInfo.stripDlls[i];
            //             var fileName = $"{stripDll}{FileExtension}";
            //
            //             HybridCLRHelper.LoadMetaData(F.LocalStorageManager.ReadAllBytes(fileName, ELocalStorageType.DLC));
            //         }
            //     }
            //     if (_versionInfo.loadDlls?.Length > 0)
            //     {
            //         for (int i = 0; i < _versionInfo.loadDlls.Length; i++)
            //         {
            //             var dllName = _versionInfo.loadDlls[i];
            //             var fileName = $"{dllName}{FileExtension}";
            //             var pdbFileName = $"{dllName}.pdb{FileExtension}";
            //
            //             var dllData = F.LocalStorageManager.ReadAllBytes(fileName, ELocalStorageType.DLC);
            //             var dllPdbData = F.LocalStorageManager.ReadAllBytes(pdbFileName, ELocalStorageType.DLC);
            //             _assemblies.Add(HybridCLRHelper.LoadDll(dllData, dllPdbData));
            //         }
            //     }
            //     foreach (var assembly in _assemblies)
            //     {
            //         HybridCLRHelper.Enter(assembly);
            //     }
            //     OnCompleted(EResult.Success);
            // }
            // catch (Exception e)
            // {
            //     Debug.LogException(e);
            //     OnCompleted(EResult.LoadError);
            // }
        }

        private void HybridCLRLoadingEditor()
        {
            try
            {
                var info = ReflectionUtility.CreateInstance<IHybridCLREditorBridge>().HybridCLRBuilderVersion;
                if (info == null)
                {
                    Debug.LogError($"EasyFrameworkAOTEditorBridge.DllVersion is null");
                    return;
                }

                if (info.loadDlls?.Length > 0)
                {
                    foreach (var dllName in info.loadDlls)
                    {
                        var assembly = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == dllName);
                        _assemblies.Add(assembly);
                    }
                }

                foreach (var assembly in _assemblies)
                {
                    HybridCLRHelper.Enter(assembly);
                }
                OnCompleted(EResult.Success);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                OnCompleted(EResult.LoadError);
            }
        }

    }
}
