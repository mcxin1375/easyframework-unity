using System;

namespace EasyFramework.HybridCLR
{
    [Serializable]
    public class HybridCLRLoadConfig
    {
        public const string FileName = "HybridCLRLoadConfig.json";

        public string[] allDlls = Array.Empty<string>();
        public string[] loadDlls = Array.Empty<string>();
        public string[] stripDlls = Array.Empty<string>();
        public string enterType;
        public string enterMethod;
    }
}
