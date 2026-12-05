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
                    var path = await F.DLCManager.DownloadAndReturnFileAsync($"{assemblyName}{FileExtension}");
                    if (string.IsNullOrEmpty(path)) return IHybridCLRManager.EResult.DownloadError;
                    HybridCLRHelper.LoadMetaData(path);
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

        public async ETask<bool> PreDownloadAsync()
        {
            try
            {
                Config ??= await LoadConfigAsync();
                if (Config == null) return false;

                foreach (var assemblyName in Config.stripDlls)
                {
                    if (string.IsNullOrEmpty(await F.DLCManager.DownloadAndReturnFileAsync($"{assemblyName}{FileExtension}")))
                        return false;
                }

                foreach (var assemblyName in Config.loadDlls)
                {
                    if (string.IsNullOrEmpty(await F.DLCManager.DownloadAndReturnFileAsync($"{assemblyName}{FileExtension}")))
                        return false;
                    await F.DLCManager.DownloadAndReturnFileAsync($"{assemblyName}.pdb{FileExtension}");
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

            var dllPath = await F.DLCManager.DownloadAndReturnFileAsync($"{assemblyName}{FileExtension}");
            if (string.IsNullOrEmpty(dllPath)) return null;
            var pdbPath = await F.DLCManager.DownloadAndReturnFileAsync($"{assemblyName}.pdb{FileExtension}");
            loaded = HybridCLRHelper.LoadDll(dllPath, pdbPath);
            _loadAssemblies.Add(loaded);
            return loaded;
        }

        public bool HasLoadedAssembly(string assemblyName) =>
            _loadAssemblies.Any(assembly => assembly.GetName().Name == assemblyName);

        private static async ETask<HybridCLRLoadConfig> LoadConfigAsync()
        {
            var path = await F.DLCManager.DownloadAndReturnFileAsync(HybridCLRLoadConfig.FileName);
            if (string.IsNullOrEmpty(path)) return null;

            var config = ConfigHelper.LoadFromText<HybridCLRLoadConfig>(File.ReadAllText(path));
            if (config == null) return null;
            config.allDlls ??= System.Array.Empty<string>();
            config.loadDlls ??= System.Array.Empty<string>();
            config.stripDlls ??= System.Array.Empty<string>();
            return config;
        }
    }
}
