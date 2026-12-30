
using UnityEngine;

namespace EasyFramework
{
    public static class PlatformHelper
    {
        public static readonly string PlatformName;
        
        static PlatformHelper()
        {
#if UNITY_EDITOR
            PlatformName = UnityEditor.EditorUserBuildSettings.activeBuildTarget.ToPlatformName();
#else
            PlatformName = Application.platform.ToPlatformName();
#endif
        }

        public static Platform ToPlatform(this RuntimePlatform platform)
        {
            switch (platform)
            {
                case RuntimePlatform.Android: return Platform.Android;
                case RuntimePlatform.IPhonePlayer: return Platform.IOS;
                case RuntimePlatform.WebGLPlayer: return Platform.WebGL;
                case RuntimePlatform.WindowsPlayer: return Platform.Windows;
                case RuntimePlatform.OSXPlayer: return Platform.MacOS;
                case RuntimePlatform.LinuxPlayer: return Platform.Linux;
                case RuntimePlatform.tvOS: return Platform.TvOS;
                case RuntimePlatform.WSAPlayerARM:
                case RuntimePlatform.WSAPlayerX86:
                case RuntimePlatform.WSAPlayerX64: return Platform.WSA;
                default: return Platform.Unknown;
            }
        }
        
        public static string ToPlatformName(this RuntimePlatform platform) => platform.ToPlatform().ToString();
        
        public static string ToPlatformName(this Platform platform)
        {
            return platform.ToString();
        }

#if UNITY_EDITOR
        
        public static string ToPlatformName(this UnityEditor.BuildTarget target)
        {
            var platform = target.ToPlatform();
            return platform == Platform.Unknown ? target.ToString() : platform.ToString();
        }
        
        public static Platform ToPlatform(this UnityEditor.BuildTarget target)
        {
            switch (target)
            {
                case UnityEditor.BuildTarget.Android: return Platform.Android;
                case UnityEditor.BuildTarget.iOS: return Platform.IOS;
                case UnityEditor.BuildTarget.WebGL: return Platform.WebGL;
                case UnityEditor.BuildTarget.StandaloneOSX: return Platform.MacOS;
                case UnityEditor.BuildTarget.StandaloneLinux64: return Platform.Linux;
                case UnityEditor.BuildTarget.tvOS: return Platform.TvOS;
                case UnityEditor.BuildTarget.WSAPlayer: return Platform.WSA;
                case UnityEditor.BuildTarget.StandaloneWindows: 
                case UnityEditor.BuildTarget.StandaloneWindows64: 
                    return Platform.Windows;
                default: return Platform.Unknown;
            }
        }
        
        public static UnityEditor.BuildTarget ToBuildTarget(this Platform platform)
        {
            switch (platform)
            {
                case Platform.Android: return UnityEditor.BuildTarget.Android;
                case Platform.IOS: return UnityEditor.BuildTarget.iOS;
                case Platform.WebGL: return UnityEditor.BuildTarget.WebGL;
                case Platform.Windows: return UnityEditor.BuildTarget.StandaloneWindows64;
                case Platform.MacOS: return UnityEditor.BuildTarget.StandaloneOSX;
                case Platform.Linux: return UnityEditor.BuildTarget.StandaloneLinux64;
                case Platform.TvOS: return UnityEditor.BuildTarget.tvOS;
                case Platform.WSA: return UnityEditor.BuildTarget.WSAPlayer;
                default: return UnityEditor.BuildTarget.NoTarget;
            }
        }
        
#endif
    }
}
