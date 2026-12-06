using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using UnityEditor;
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
            var startInfo = CreateStartInfo(settings);
            startInfo.Arguments += " --pause";
            startInfo.UseShellExecute = true;
            startInfo.WindowStyle = ProcessWindowStyle.Normal;
            using var process = Process.Start(startInfo) ?? throw new InvalidOperationException("无法启动 EasyFramework.SSH。");
            Debug.Log("已打开 EasyFramework.SSH 命令行窗口，请在窗口中查看上传进度和结果。");
        }

        public static void UploadSync(SSHUploaderSettings settings)
        {
            var showProgress = !Application.isBatchMode;
            try
            {
                if (showProgress) EditorUtility.DisplayProgressBar("SSH 上传", "正在准备上传...", 0f);
                UploadSync(settings, (message, progress) =>
                {
                    if (showProgress) EditorUtility.DisplayProgressBar("SSH 上传", message, progress);
                });
            }
            finally
            {
                if (showProgress) EditorUtility.ClearProgressBar();
            }
        }

        internal static void UploadSync(SSHUploaderSettings settings, Action<string, float> reportProgress)
        {
            var startInfo = CreateStartInfo(settings);
            startInfo.Arguments += " --progress";
            startInfo.UseShellExecute = false;
            startInfo.CreateNoWindow = true;
            startInfo.RedirectStandardOutput = true;
            startInfo.RedirectStandardError = true;
            startInfo.StandardOutputEncoding = Encoding.UTF8;
            startInfo.StandardErrorEncoding = Encoding.UTF8;
            using var process = Process.Start(startInfo) ?? throw new InvalidOperationException("无法启动 EasyFramework.SSH。");
            var errorTask = process.StandardError.ReadToEndAsync();
            var output = new StringBuilder();
            var progress = 0f;
            const string progressPrefix = "EASYFRAMEWORK_SSH_PROGRESS ";
            string line;
            while ((line = process.StandardOutput.ReadLine()) != null)
            {
                if (line.StartsWith(progressPrefix, StringComparison.Ordinal))
                {
                    var values = line.Substring(progressPrefix.Length).Split(' ');
                    progress = int.Parse(values[1]) / 100f;
                    reportProgress($"已处理 {values[0]} 个文件（{values[1]}%）", progress);
                }
                else
                {
                    output.AppendLine(line);
                    reportProgress(line, progress);
                }
            }
            process.WaitForExit();
            var error = errorTask.GetAwaiter().GetResult();
            if (process.ExitCode != 0)
                throw new InvalidOperationException($"EasyFramework.SSH 上传失败（退出码 {process.ExitCode}）。\n{output}\n{error}");
            if (output.Length > 0) Debug.Log(output.ToString());
            if (!string.IsNullOrWhiteSpace(error)) Debug.LogWarning(error);
        }

        private static ProcessStartInfo CreateStartInfo(SSHUploaderSettings settings)
        {
            if (Application.platform != RuntimePlatform.WindowsEditor)
                throw new PlatformNotSupportedException("EasyFramework.SSH 当前仅提供 Windows x64 工具。");
            Install();
            var configPath = ResolveConfigPath(settings.configFilePath);
            if (!File.Exists(configPath)) throw new FileNotFoundException("SSH 配置文件不存在。", configPath);
            return new ProcessStartInfo
            {
                FileName = Path.Combine(ToolDirectory, "EasyFramework.SSH.exe"),
                WorkingDirectory = ToolDirectory,
                Arguments = "--config " + ToolProcessUtility.Quote(configPath)
            };
        }
    }
}
