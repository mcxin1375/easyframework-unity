using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Xml;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace EasyFramework.Editor
{
    public static class ExcelImporterUtility
    {
        [DllImport("kernel32.dll")]
        private static extern uint GetOEMCP();

        public static void Import(ExcelImporterSettings settings)
        {
            if (Application.platform != RuntimePlatform.WindowsEditor)
                throw new PlatformNotSupportedException("EasyFramework.Excel 当前仅提供 Windows x64 工具。");

            var projectDirectory = Directory.GetParent(Application.dataPath).FullName;
            var input = ResolveDirectory(projectDirectory, settings.excelDirectory, "Excel 输入目录");
            var codeOutput = ResolveDirectory(projectDirectory, settings.codeOutputDirectory, "代码输出目录");
            var dataOutput = ResolveDirectory(projectDirectory, settings.dataOutputDirectory, "数据输出目录");
            if (!Directory.Exists(input)) throw new DirectoryNotFoundException($"Excel 输入目录不存在：{input}");
            if (Overlaps(input, codeOutput) || Overlaps(input, dataOutput) || Overlaps(codeOutput, dataOutput))
                throw new ArgumentException("Excel 输入、代码输出和数据输出目录不能相同或互相包含。");

            var inputFiles = Directory.EnumerateFiles(input, "*.xlsx", SearchOption.AllDirectories)
                .Where(file =>
                {
                    var parts = Path.GetRelativePath(input, file).Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                    return !parts.Any(part => part.StartsWith("#", StringComparison.Ordinal))
                           && !parts[parts.Length - 1].StartsWith("~$", StringComparison.Ordinal);
                }).ToArray();
            if (inputFiles.Length == 0) throw new InvalidOperationException($"Excel 输入目录中没有可导出的 .xlsx 文件：{input}");

            if (!settings.useWorkbookSettings)
            {
                if (string.IsNullOrWhiteSpace(settings.tableNamespace)) throw new ArgumentException("命名空间不能为空。");
                if (string.IsNullOrWhiteSpace(settings.outputDataFileName)
                    || settings.outputDataFileName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0
                    || settings.outputDataFileName == "." || settings.outputDataFileName == "..")
                    throw new ArgumentException("数据文件名无效：" + settings.outputDataFileName);
                if (settings.rowDesc < 1 || settings.rowKey < 1 || settings.rowType < 1 || settings.rowCS < 1 || settings.rowDataIndex < 1)
                    throw new ArgumentException("Excel 行号必须大于 0。");
            }

            var toolsDirectory = Path.Combine(projectDirectory, "EasyFramework.Tools");
            if (!Directory.Exists(toolsDirectory))
            {
                if (!EditorApplication.ExecuteMenuItem("EasyFramework/Editor/Install Tools") || !Directory.Exists(toolsDirectory))
                    throw new InvalidOperationException("安装 EasyFramework.Tools 失败，请检查 Editor/Install Tools 的日志。");
            }
            var executable = Path.Combine(toolsDirectory, "EasyFramework.Excel", "EasyFramework.Excel.exe");
            if (!File.Exists(executable))
                throw new FileNotFoundException("未找到 Excel 导出器，请通过 EasyFramework/Editor/Install Tools 安装或更新工具。", executable);

            var temporary = Path.Combine(Path.GetTempPath(), "EasyFramework.ExcelImporter", Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(temporary);
                var processInput = input;
                if (!settings.useWorkbookSettings)
                {
                    processInput = Path.Combine(temporary, "Excel");
                    foreach (var file in inputFiles)
                    {
                        var copy = Path.Combine(processInput, Path.GetRelativePath(input, file));
                        Directory.CreateDirectory(Path.GetDirectoryName(copy));
                        File.Copy(file, copy);
                    }
                    WriteSettingsWorkbook(Path.Combine(processInput, "#_Settings.xlsx"), settings);
                }

                var stagedCode = Path.Combine(temporary, "Code");
                var stagedData = Path.Combine(temporary, "Data");
                var arguments = $"{Quote(processInput)} {Quote(stagedCode)} {Quote(stagedData)}";

                var startInfo = new ProcessStartInfo
                {
                    FileName = executable,
                    WorkingDirectory = toolsDirectory,
                    Arguments = arguments,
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

        private static string ResolveDirectory(string projectDirectory, string path, string label)
        {
            if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException(label + "不能为空。");
            return Path.GetFullPath(Path.Combine(projectDirectory, path));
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

        private static void WriteSettingsWorkbook(string path, ExcelImporterSettings settings)
        {
            using var archive = ZipFile.Open(path, ZipArchiveMode.Create);
            WriteEntry(archive, "[Content_Types].xml", "<?xml version=\"1.0\" encoding=\"UTF-8\"?><Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\"><Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/><Default Extension=\"xml\" ContentType=\"application/xml\"/><Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/><Override PartName=\"/xl/worksheets/sheet1.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/></Types>");
            WriteEntry(archive, "_rels/.rels", "<?xml version=\"1.0\" encoding=\"UTF-8\"?><Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\"><Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"xl/workbook.xml\"/></Relationships>");
            WriteEntry(archive, "xl/workbook.xml", "<?xml version=\"1.0\" encoding=\"UTF-8\"?><workbook xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\"><sheets><sheet name=\"Settings\" sheetId=\"1\" r:id=\"rId1\"/></sheets></workbook>");
            WriteEntry(archive, "xl/_rels/workbook.xml.rels", "<?xml version=\"1.0\" encoding=\"UTF-8\"?><Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\"><Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet\" Target=\"worksheets/sheet1.xml\"/></Relationships>");
            var rows = new[]
            {
                ("Key", "Value"),
                ("RowDesc", settings.rowDesc.ToString(CultureInfo.InvariantCulture)),
                ("RowKey", settings.rowKey.ToString(CultureInfo.InvariantCulture)),
                ("RowType", settings.rowType.ToString(CultureInfo.InvariantCulture)),
                ("RowCS", settings.rowCS.ToString(CultureInfo.InvariantCulture)),
                ("RowDataIndex", settings.rowDataIndex.ToString(CultureInfo.InvariantCulture)),
                ("Namespace", settings.tableNamespace),
                ("ClassPrefix", settings.classPrefix ?? ""),
                ("ClassSuffix", settings.classSuffix ?? ""),
                ("OutputDataFileName", settings.outputDataFileName),
                ("OutputDataType", settings.outputFormat == ExcelOutputFormat.Binary ? "1" : "0")
            };
            using var stream = archive.CreateEntry("xl/worksheets/sheet1.xml").Open();
            using var writer = XmlWriter.Create(stream, new XmlWriterSettings { Encoding = new UTF8Encoding(false) });
            writer.WriteStartDocument();
            writer.WriteStartElement("worksheet", "http://schemas.openxmlformats.org/spreadsheetml/2006/main");
            writer.WriteStartElement("sheetData");
            for (var i = 0; i < rows.Length; i++)
            {
                writer.WriteStartElement("row");
                writer.WriteAttributeString("r", (i + 1).ToString(CultureInfo.InvariantCulture));
                foreach (var cell in new[] { ("A", rows[i].Item1), ("B", rows[i].Item2) })
                {
                    writer.WriteStartElement("c");
                    writer.WriteAttributeString("r", cell.Item1 + (i + 1).ToString(CultureInfo.InvariantCulture));
                    writer.WriteAttributeString("t", "inlineStr");
                    writer.WriteStartElement("is");
                    writer.WriteElementString("t", cell.Item2);
                    writer.WriteEndElement();
                    writer.WriteEndElement();
                }
                writer.WriteEndElement();
            }
            writer.WriteEndElement();
            writer.WriteEndElement();
            writer.WriteEndDocument();
        }

        private static void WriteEntry(ZipArchive archive, string name, string contents)
        {
            using var writer = new StreamWriter(archive.CreateEntry(name).Open(), new UTF8Encoding(false));
            writer.Write(contents);
        }
    }
}
