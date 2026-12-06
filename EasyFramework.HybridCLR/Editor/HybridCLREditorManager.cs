using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using EasyFramework.HybridCLR.Editor;

namespace EasyFramework.HybridCLR
{
    public sealed class HybridCLREditorManager : IHybridCLRManager
    {
        private readonly List<Assembly> _loadAssemblies = new();
        private bool _entering;
        private bool enteredSuccessfully;

        public HybridCLRLoadConfig Config { get; private set; }
        public IReadOnlyList<Assembly> LoadAssemblies => _loadAssemblies;

        public async ETask<IHybridCLRManager.EResult> EnterAsync()
        {
            if (enteredSuccessfully) return IHybridCLRManager.EResult.Success;
            if (_entering) return IHybridCLRManager.EResult.LoadError;
            _entering = true;

            try
            {
                Config ??= LoadConfig();
                if (Config == null) return IHybridCLRManager.EResult.LoadError;
                foreach (var assemblyName in Config.loadDlls)
                {
                    var assembly = await LoadAssemblyAsync(assemblyName);
                    if (assembly == null) return IHybridCLRManager.EResult.LoadError;
                }

                foreach (var assembly in _loadAssemblies)
                {
                    if (await HybridCLRHelper.EnterAsync(assembly, Config.enterType, Config.enterMethod))
                    {
                        enteredSuccessfully = true;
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
                Config ??= LoadConfig();
                if (Config == null) return false;

                foreach (var assemblyName in Config.loadDlls)
                {
                    if (preLoadAssemblies)
                    {
                        if (await LoadAssemblyAsync(assemblyName) == null) return false;
                    }
                    else if (FindAssembly(assemblyName) == null) return false;
                }

                return true;
            }
            catch (Exception exception)
            {
                UnityEngine.Debug.LogException(exception);
                return false;
            }
        }

        public ETask<Assembly> LoadAssemblyAsync(string assemblyName)
        {
            var loaded = FindAssembly(assemblyName);
            if (loaded != null && !_loadAssemblies.Contains(loaded)) _loadAssemblies.Add(loaded);
            return ETask.FromResult(loaded);
        }

        public bool HasLoadedAssembly(string assemblyName) =>
            _loadAssemblies.Any(assembly => assembly.GetName().Name == assemblyName);

        private Assembly FindAssembly(string assemblyName)
        {
            if (Config?.allDlls == null || !Config.allDlls.Contains(assemblyName)) return null;
            return _loadAssemblies.FirstOrDefault(assembly => assembly.GetName().Name == assemblyName)
                   ?? AppDomain.CurrentDomain.GetAssemblies()
                       .FirstOrDefault(assembly => assembly.GetName().Name == assemblyName);
        }

        private static HybridCLRLoadConfig LoadConfig()
        {
            var config = HybridCLRBuilder.Instance.GetLoadConfig();
            if (config == null) return null;
            config.allDlls ??= Array.Empty<string>();
            config.loadDlls ??= Array.Empty<string>();
            config.stripDlls ??= Array.Empty<string>();
            return config;
        }
    }
}
