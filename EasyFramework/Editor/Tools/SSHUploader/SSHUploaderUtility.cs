using System;
using System.Diagnostics;
using System.IO;
using UnityEngine;
using Debug = UnityEngine.Debug;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace EasyFramework.Editor
{
    public static class SSHUploaderUtility
    {
        private static string ToolDirectory => Path.Combine(Directory.GetParent(Application.dataPath).FullName, "EasyFramework.Tools", "EasyFramework.SSH");
        internal static bool IsInstalled => File.Exists(Path.Combine(ToolDirectory, "EasyFramework.SSH.exe"));

        internal static void Install()
        {
            var package = PackageInfo.FindForAssembly(typeof(SSHUploaderUtility).Assembly)
                          ?? throw new InvalidOperationException("无法找到 EasyFramework 包，不能安装 SSH 工具。");
            var source = Path.Combine(package.resolvedPath, "Tool~", "EasyFramework.SSH");
            if (!File.Exists(Path.Combine(source, "EasyFramework.SSH.exe")))
                throw new FileNotFoundException("包中未找到 SSH 工具。", source);
            ToolInstaller.Install(source, ToolDirectory);
            Debug.Log($"EasyFramework.SSH 已安装到：{ToolDirectory}");
        }

        internal static string ResolveConfigPath(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("配置文件路径不能为空。");
            return Path.GetFullPath(Path.Combine(Directory.GetParent(Application.dataPath).FullName, path));
        }

        public static void Upload(SSHUploaderSettings settings)
        {
            if (Application.platform != RuntimePlatform.WindowsEditor)
                throw new PlatformNotSupportedException("EasyFramework.SSH 当前仅提供 Windows x64 工具。");
            Install();
            var configPath = ResolveConfigPath(settings.configFilePath);
            if (!File.Exists(configPath)) throw new FileNotFoundException("SSH 配置文件不存在。", configPath);
            var startInfo = new ProcessStartInfo
            {
                FileName = Path.Combine(ToolDirectory, "EasyFramework.SSH.exe"),
                WorkingDirectory = ToolDirectory,
                Arguments = "--config " + ToolProcessUtility.Quote(configPath) + " --pause",
                UseShellExecute = true,
                CreateNoWindow = false,
                WindowStyle = ProcessWindowStyle.Normal
            };
            using var process = Process.Start(startInfo) ?? throw new InvalidOperationException("无法启动 EasyFramework.SSH。");
            Debug.Log("已打开 EasyFramework.SSH 命令行窗口，请在窗口中查看上传进度和结果。");
        }
    }
}
