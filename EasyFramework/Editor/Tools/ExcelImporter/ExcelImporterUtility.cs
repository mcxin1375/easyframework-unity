using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Debug = UnityEngine.Debug;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace EasyFramework.Editor
{
    public static class ExcelImporterUtility
    {
        private static string ToolDirectory => Path.Combine(Directory.GetParent(Application.dataPath).FullName, "EasyFramework.Tools", "EasyFramework.Excel");
        internal static bool IsInstalled => File.Exists(Path.Combine(ToolDirectory, "EasyFramework.Excel.exe"));

        [DllImport("kernel32.dll")]
        private static extern uint GetOEMCP();

        internal static void Install()
        {
            var package = PackageInfo.FindForAssembly(typeof(ExcelImporterUtility).Assembly)
                          ?? throw new InvalidOperationException("无法找到 EasyFramework 包，不能安装 Excel 工具。");
            var source = Path.Combine(package.resolvedPath, "Tool~", "EasyFramework.Excel");
            if (!File.Exists(Path.Combine(source, "EasyFramework.Excel.exe")))
                throw new FileNotFoundException("包中未找到 Excel 导出器。", source);

            foreach (var file in Directory.GetFiles(source, "*", SearchOption.AllDirectories))
            {
                var target = Path.Combine(ToolDirectory, Path.GetRelativePath(source, file));
                Directory.CreateDirectory(Path.GetDirectoryName(target));
                if (!File.Exists(target)) File.Copy(file, target);
            }
            Debug.Log($"EasyFramework.Excel 已安装到：{ToolDirectory}");
        }

        internal static string ResolveConfigPath(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("配置文件路径不能为空。");
            return Path.GetFullPath(Path.Combine(Directory.GetParent(Application.dataPath).FullName, path));
        }

        public static void Import(ExcelImporterSettings settings)
        {
            if (Application.platform != RuntimePlatform.WindowsEditor)
                throw new PlatformNotSupportedException("EasyFramework.Excel 当前仅提供 Windows x64 工具。");

            if (!IsInstalled) Install();
            var executable = Path.Combine(ToolDirectory, "EasyFramework.Excel.exe");
            var configPath = ResolveConfigPath(settings.configFilePath);
            JObject config;
            try { config = JObject.Parse(File.ReadAllText(configPath)); }
            catch (JsonException ex) { throw new InvalidOperationException($"无法读取 Excel 导出配置：{configPath}", ex); }

            var configDirectory = Path.GetDirectoryName(configPath);
            var input = ResolveDirectory(configDirectory, (string)config["InputExcelPath"], "InputExcelPath");
            var codeOutput = ResolveDirectory(configDirectory, (string)config["OutputScriptPath"], "OutputScriptPath");
            var dataOutput = ResolveDirectory(configDirectory, (string)config["OutputDataPath"], "OutputDataPath");
            if (!Directory.Exists(input)) throw new DirectoryNotFoundException($"Excel 输入目录不存在：{input}");
            if (Overlaps(input, codeOutput) || Overlaps(input, dataOutput) || Overlaps(codeOutput, dataOutput))
                throw new ArgumentException("Excel 输入、代码输出和数据输出目录不能相同或互相包含。");
            var hasInput = Directory.EnumerateFiles(input, "*.xlsx", SearchOption.AllDirectories).Any(file =>
            {
                var parts = Path.GetRelativePath(input, file).Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                return !parts.Any(part => part.StartsWith("#", StringComparison.Ordinal))
                       && !parts[parts.Length - 1].StartsWith("~$", StringComparison.Ordinal);
            });
            if (!hasInput) throw new InvalidOperationException($"Excel 输入目录中没有可导出的 .xlsx 文件：{input}");

            var temporary = Path.Combine(Path.GetTempPath(), "EasyFramework.ExcelImporter", Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(temporary);
                var stagedCode = Path.Combine(temporary, "Code");
                var stagedData = Path.Combine(temporary, "Data");
                config["InputExcelPath"] = input;
                config["OutputScriptPath"] = stagedCode;
                config["OutputDataPath"] = stagedData;
                var stagedConfig = Path.Combine(temporary, "EasyFramework.Excel.Config.json");
                File.WriteAllText(stagedConfig, config.ToString(Formatting.Indented), new UTF8Encoding(false));

                var startInfo = new ProcessStartInfo
                {
                    FileName = executable,
                    WorkingDirectory = ToolDirectory,
                    Arguments = "--config " + Quote(stagedConfig),
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    StandardOutputEncoding = Encoding.GetEncoding((int)GetOEMCP()),
                    StandardErrorEncoding = Encoding.GetEncoding((int)GetOEMCP())
                };
                using (var process = Process.Start(startInfo))
                {
                    if (process == null) throw new InvalidOperationException("无法启动 EasyFramework.Excel。");
                    var outputTask = process.StandardOutput.ReadToEndAsync();
                    var errorTask = process.StandardError.ReadToEndAsync();
                    process.WaitForExit();
                    var output = outputTask.GetAwaiter().GetResult();
                    var error = errorTask.GetAwaiter().GetResult();
                    if (process.ExitCode != 0)
                        throw new InvalidOperationException($"EasyFramework.Excel 导出失败（退出码 {process.ExitCode}）。\n{output}\n{error}");
                    if (!string.IsNullOrWhiteSpace(output)) Debug.Log(output);
                    if (!string.IsNullOrWhiteSpace(error)) Debug.LogWarning(error);
                }

                // 导出器会清空输出目录，因此先写入临时目录，只更新实际生成的文件。
                var generatedFiles = Directory.GetFiles(stagedCode, "*", SearchOption.AllDirectories)
                    .Concat(Directory.GetFiles(stagedData, "*", SearchOption.AllDirectories)).ToArray();
                if (generatedFiles.Any(file => file.EndsWith(".meta", StringComparison.OrdinalIgnoreCase)))
                    throw new InvalidOperationException("导出文件不能使用 .meta 扩展名。");
                CopyGeneratedFiles(stagedCode, codeOutput);
                CopyGeneratedFiles(stagedData, dataOutput);
            }
            finally
            {
                if (Directory.Exists(temporary)) Directory.Delete(temporary, true);
            }
        }

        private static string ResolveDirectory(string configDirectory, string path, string label)
        {
            if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException(label + " 不能为空。");
            return Path.GetFullPath(Path.Combine(configDirectory, path));
        }

        private static bool Overlaps(string first, string second)
        {
            first = first.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            second = second.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            return first.Equals(second, StringComparison.OrdinalIgnoreCase)
                   || first.StartsWith(second + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
                   || second.StartsWith(first + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
        }

        private static string Quote(string argument)
        {
            var result = new StringBuilder("\"");
            var slashes = 0;
            foreach (var character in argument)
            {
                if (character == '\\') { slashes++; continue; }
                result.Append('\\', character == '"' ? slashes * 2 + 1 : slashes);
                result.Append(character);
                slashes = 0;
            }
            return result.Append('\\', slashes * 2).Append('"').ToString();
        }

        private static void CopyGeneratedFiles(string source, string destination)
        {
            foreach (var file in Directory.GetFiles(source, "*", SearchOption.AllDirectories))
            {
                var target = Path.Combine(destination, Path.GetRelativePath(source, file));
                Directory.CreateDirectory(Path.GetDirectoryName(target));
                File.Copy(file, target, true);
            }
        }
    }
}
