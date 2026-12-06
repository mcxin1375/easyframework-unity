using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

namespace EasyFramework.HybridCLR
{
    internal sealed class HybridCLRManager : IHybridCLRManager
    {
        private const string FileExtension = ".bytes";
        private readonly List<Assembly> _loadAssemblies = new();
        private readonly HashSet<string> _loadedMetadata = new();
        private bool _entering;
        private bool _enteredSuccessfully;

        public HybridCLRLoadConfig Config { get; private set; }
        public IReadOnlyList<Assembly> LoadAssemblies => _loadAssemblies;

        public async ETask<IHybridCLRManager.EResult> EnterAsync()
        {
            if (_enteredSuccessfully) return IHybridCLRManager.EResult.Success;
            if (_entering) return IHybridCLRManager.EResult.LoadError;
            _entering = true;
            try
            {
                Config ??= await LoadConfigAsync();
                if (Config == null) return IHybridCLRManager.EResult.UpdateVersionError;

                foreach (var assemblyName in Config.stripDlls)
                {
                    if (_loadedMetadata.Contains(assemblyName)) continue;
                    if (!await F.DLCManager.DownloadAsync($"{assemblyName}{FileExtension}", out var path))
                        return IHybridCLRManager.EResult.DownloadError;
                    LoadMetadata(assemblyName, path);
                }

                foreach (var assemblyName in Config.loadDlls)
                {
                    if (await LoadAssemblyAsync(assemblyName) == null)
                        return IHybridCLRManager.EResult.DownloadError;
                }

                foreach (var assembly in _loadAssemblies)
                {
                    if (await HybridCLRHelper.EnterAsync(assembly, Config.enterType, Config.enterMethod))
                    {
                        _enteredSuccessfully = true;
                        return IHybridCLRManager.EResult.Success;
                    }
                }

                return IHybridCLRManager.EResult.LoadError;
            }
            catch (Exception exception)
            {
                UnityEngine.Debug.LogException(exception);
                return IHybridCLRManager.EResult.LoadError;
            }
            finally
            {
                _entering = false;
            }
        }

        public async ETask<bool> PreDownloadAsync(bool preLoadAssemblies = true)
        {
            try
            {
                Config ??= await LoadConfigAsync();
                if (Config == null) return false;

                foreach (var assemblyName in Config.stripDlls)
                {
                    if (preLoadAssemblies && _loadedMetadata.Contains(assemblyName)) continue;
                    if (!await F.DLCManager.DownloadAsync($"{assemblyName}{FileExtension}", out var path))
                        return false;
                    if (preLoadAssemblies && !LoadMetadata(assemblyName, path)) return false;
                }

                foreach (var assemblyName in Config.loadDlls)
                {
                    if (preLoadAssemblies)
                    {
                        if (await LoadAssemblyAsync(assemblyName) == null) return false;
                        continue;
                    }

                    if (!await F.DLCManager.DownloadAsync($"{assemblyName}{FileExtension}", out _))
                        return false;
                    await F.DLCManager.DownloadAsync($"{assemblyName}.pdb{FileExtension}", out _);
                }

                return true;
            }
            catch (Exception exception)
            {
                UnityEngine.Debug.LogException(exception);
                return false;
            }
        }

        public async ETask<Assembly> LoadAssemblyAsync(string assemblyName)
        {
            if (Config?.allDlls == null || !Config.allDlls.Contains(assemblyName)) return null;

            var loaded = _loadAssemblies.FirstOrDefault(assembly => assembly.GetName().Name == assemblyName);
            if (loaded != null) return loaded;

            if (!await F.DLCManager.DownloadAsync($"{assemblyName}{FileExtension}", out var dllPath)) return null;
            var pdbDownloaded = await F.DLCManager.DownloadAsync($"{assemblyName}.pdb{FileExtension}", out var pdbPath);
            if (!pdbDownloaded) pdbPath = string.Empty;
            loaded = HybridCLRHelper.LoadDll(dllPath, pdbPath);
            _loadAssemblies.Add(loaded);
            return loaded;
        }

        public bool HasLoadedAssembly(string assemblyName) =>
            _loadAssemblies.Any(assembly => assembly.GetName().Name == assemblyName);

        private bool LoadMetadata(string assemblyName, string path)
        {
            var result = HybridCLRHelper.LoadMetaData(path);
            if (result != global::HybridCLR.LoadImageErrorCode.OK &&
                result != global::HybridCLR.LoadImageErrorCode.HOMOLOGOUS_ASSEMBLY_HAS_LOADED)
            {
                FDebug.LogError($"[HybridCLR] Failed to load metadata for {assemblyName}: {result}");
                return false;
            }

            _loadedMetadata.Add(assemblyName);
            return true;
        }

        private static async ETask<HybridCLRLoadConfig> LoadConfigAsync()
        {
            if (!await F.DLCManager.DownloadAsync(HybridCLRLoadConfig.FileName, out var path)) return null;

            var config = ConfigHelper.LoadFromText<HybridCLRLoadConfig>(File.ReadAllText(path));
            if (config == null) return null;
            config.allDlls ??= System.Array.Empty<string>();
            config.loadDlls ??= System.Array.Empty<string>();
            config.stripDlls ??= System.Array.Empty<string>();
            return config;
        }
    }
}
