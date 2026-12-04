using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using EasyFramework;
using EasyFramework.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace EasyFramework.Tests
{
    public class ExcelImporterTests
    {
        private string _root;
        private string _input;
        private string _code;
        private string _data;
        private string _tools;
        private string _settingsJson;
        private string _packageTools;
        private bool _canRemoveTools;
        private FieldInfo _versionPathField;
        private object _previousVersionPath;
        private ToolVersion _previousVersion;

        [SetUp]
        public void SetUp()
        {
            _canRemoveTools = false;
            _root = null;
            _tools = null;
            _settingsJson = null;
            _previousVersion = null;
            Assume.That(Application.isBatchMode && Application.platform == RuntimePlatform.WindowsEditor, Is.True);
            var project = Directory.GetParent(Application.dataPath).FullName;
            _tools = Path.Combine(project, "EasyFramework.Tools");
            Assume.That(Directory.Exists(_tools), Is.False, "Tests must not replace an existing tools installation.");
            _canRemoveTools = true;
            _root = Path.Combine(project, "Library", "ExcelImporterTests", Guid.NewGuid().ToString("N"));
            _input = Path.Combine(_root, "输入 表格");
            _code = Path.Combine(_root, "代码 输出");
            _data = Path.Combine(_root, "数据 输出");
            Directory.CreateDirectory(_input);
            Directory.CreateDirectory(_code);
            Directory.CreateDirectory(_data);
            _packageTools = Path.Combine(PackageInfo.FindForAssembly(typeof(ExcelImporter).Assembly).resolvedPath, "Tool~", "EasyFramework.Excel");
            File.Copy(Path.Combine(_packageTools, "Settings", "#Template.xlsx"), Path.Combine(_input, "测试 表格.xlsx"));

            var settings = ExcelImporterSettings.Instance;
            _settingsJson = JsonUtility.ToJson(settings);
            settings.excelDirectory = _input;
            settings.codeOutputDirectory = _code;
            settings.dataOutputDirectory = _data;
            settings.useWorkbookSettings = true;
            settings.outputFormat = ExcelOutputFormat.Json;

            _versionPathField = typeof(ToolBase<ExcelImporter>).GetField("ToolsPlatformPath");
            _previousVersionPath = _versionPathField.GetValue(ExcelImporter.Instance);
            _previousVersion = new ToolVersion();
            _previousVersion.SetToolVersion(ExcelImporter.Instance.Version);
            _versionPathField.SetValue(ExcelImporter.Instance, Path.Combine(_root, "Version"));
        }

        [TearDown]
        public void TearDown()
        {
            if (_settingsJson != null) JsonUtility.FromJsonOverwrite(_settingsJson, ExcelImporterSettings.Instance);
            if (_previousVersion != null)
            {
                _versionPathField.SetValue(ExcelImporter.Instance, _previousVersionPath);
                ExcelImporter.Instance.Version.SetToolVersion(_previousVersion);
            }
            if (_root != null && Directory.Exists(_root)) Directory.Delete(_root, true);
            if (_canRemoveTools && _tools != null && Directory.Exists(_tools)) Directory.Delete(_tools, true);
        }

        [TestCase(ExcelOutputFormat.Json)]
        [TestCase(ExcelOutputFormat.Binary)]
        public void Menu_InstallsToolsAndExportsWithPanelSettings_PreservingOtherFilesAndMeta(ExcelOutputFormat format)
        {
            var settings = ExcelImporterSettings.Instance;
            settings.useWorkbookSettings = false;
            settings.tableNamespace = "Sample.Data";
            settings.classPrefix = "Config";
            settings.classSuffix = "Row";
            settings.outputDataFileName = "Export 数据.bytes";
            settings.outputFormat = format;
            File.WriteAllText(Path.Combine(_input, "#_Settings.xlsx"), "must not be used or changed");
            File.WriteAllText(Path.Combine(_code, "Table.Class.g.cs"), "old generated code");
            File.WriteAllText(Path.Combine(_code, "Table.Class.g.cs.meta"), "original guid");
            File.WriteAllText(Path.Combine(_code, "unrelated.cs"), "unrelated code");
            File.WriteAllText(Path.Combine(_data, "other.json"), "unrelated data");
            var version = ExcelImporter.Instance.Version.buildIndex;

            LogAssert.Expect(LogType.Log, new Regex("Processing: .*测试 表格\\.xlsx"));
            Assert.That(EditorApplication.ExecuteMenuItem("EasyFramework/Tools/ExcelImporter - Execute"), Is.True);

            Assert.That(File.Exists(Path.Combine(_tools, "EasyFramework.Excel", "EasyFramework.Excel.exe")), Is.True);
            var code = File.ReadAllText(Path.Combine(_code, "Table.Class.g.cs"));
            Assert.That(code, Does.Contain("namespace Sample.Data"));
            Assert.That(code, Does.Contain("class ConfigTemplateRow"));
            var dataPath = Path.Combine(_data, "Export 数据.bytes");
            if (format == ExcelOutputFormat.Binary)
                Assert.That(Encoding.ASCII.GetString(File.ReadAllBytes(dataPath).Take(9).ToArray()), Is.EqualTo("EASYEXCEL"));
            else
                Assert.That(File.ReadAllText(dataPath), Does.StartWith("{"));
            Assert.That(File.ReadAllText(Path.Combine(_code, "Table.Class.g.cs.meta")), Is.EqualTo("original guid"));
            Assert.That(File.ReadAllText(Path.Combine(_code, "unrelated.cs")), Is.EqualTo("unrelated code"));
            Assert.That(File.ReadAllText(Path.Combine(_data, "other.json")), Is.EqualTo("unrelated data"));
            Assert.That(File.ReadAllText(Path.Combine(_input, "#_Settings.xlsx")), Is.EqualTo("must not be used or changed"));
            Assert.That(ExcelImporter.Instance.Version.buildIndex, Is.EqualTo(version + 1));
        }

        [Test]
        public void WorkbookSettings_AreReadFromInputAndDoNotGetModified()
        {
            var workbook = Path.Combine(_input, "#_Settings.xlsx");
            File.Copy(Path.Combine(_packageTools, "Settings", "#_Settings.xlsx"), workbook);
            using (var archive = ZipFile.Open(workbook, ZipArchiveMode.Update))
            {
                var entry = archive.GetEntry("xl/sharedStrings.xml");
                XDocument xml;
                using (var stream = entry.Open()) xml = XDocument.Load(stream);
                var value = xml.Descendants().Single(element => element.Name.LocalName == "t" && element.Value == "Game");
                value.Value = "WorkbookNamespace";
                entry.Delete();
                using var output = archive.CreateEntry("xl/sharedStrings.xml").Open();
                xml.Save(output);
            }
            using (var archive = ZipFile.Open(workbook, ZipArchiveMode.Update))
            {
                var entry = archive.GetEntry("xl/worksheets/sheet1.xml");
                XDocument xml;
                using (var stream = entry.Open()) xml = XDocument.Load(stream);
                var cell = xml.Descendants().Single(element => element.Name.LocalName == "c" && (string)element.Attribute("r") == "B16");
                cell.Elements().Single(element => element.Name.LocalName == "v").Value = "1";
                entry.Delete();
                using var output = archive.CreateEntry("xl/worksheets/sheet1.xml").Open();
                xml.Save(output);
            }
            var before = File.ReadAllBytes(workbook);
            ExcelImporterSettings.Instance.tableNamespace = "IgnoredPanelValue";
            ExcelImporterSettings.Instance.outputFormat = ExcelOutputFormat.Json;

            ExcelImporterUtility.Import(ExcelImporterSettings.Instance);

            Assert.That(File.ReadAllText(Path.Combine(_code, "Table.Class.g.cs")), Does.Contain("namespace WorkbookNamespace"));
            Assert.That(Encoding.ASCII.GetString(File.ReadAllBytes(Path.Combine(_data, "ConfigData.bytes")).Take(9).ToArray()), Is.EqualTo("EASYEXCEL"));
            CollectionAssert.AreEqual(before, File.ReadAllBytes(workbook));
        }

        [Test]
        public void InvalidWorkbook_LeavesExistingOutputAndToolVersionUnchanged()
        {
            File.WriteAllText(Path.Combine(_input, "#_Settings.xlsx"), "invalid workbook");
            File.WriteAllText(Path.Combine(_code, "Table.Class.g.cs"), "previous code");
            File.WriteAllText(Path.Combine(_data, "ConfigData.bytes"), "previous data");
            var version = ExcelImporter.Instance.Version.buildIndex;

            var exception = Assert.Throws<InvalidOperationException>(() => ExcelImporter.Instance.Execute());

            Assert.That(exception.Message, Does.Contain("退出码"));
            Assert.That(File.ReadAllText(Path.Combine(_code, "Table.Class.g.cs")), Is.EqualTo("previous code"));
            Assert.That(File.ReadAllText(Path.Combine(_data, "ConfigData.bytes")), Is.EqualTo("previous data"));
            Assert.That(ExcelImporter.Instance.Version.buildIndex, Is.EqualTo(version));
        }

        [Test]
        public void OverlappingDirectories_AreRejectedBeforeInstallingTools()
        {
            ExcelImporterSettings.Instance.codeOutputDirectory = _input;

            Assert.Throws<ArgumentException>(() => ExcelImporterUtility.Import(ExcelImporterSettings.Instance));
            Assert.That(Directory.Exists(_tools), Is.False);
        }

        [Test]
        public void Settings_AreSavedAndReloadedAtTheProjectSettingsPath()
        {
            var factory = typeof(ExcelImporterProvider).GetMethod(nameof(ExcelImporterProvider.Create));
            Assert.That(factory.IsDefined(typeof(SettingsProviderAttribute), false), Is.True);
            Assert.That(typeof(ProjectSettingsProvider<ExcelImporterSettings>).IsAssignableFrom(typeof(ExcelImporterProvider)), Is.True);
            var settingsPath = typeof(ExcelImporterProvider).GetField("SettingsPath", BindingFlags.NonPublic | BindingFlags.Static).GetRawConstantValue();
            Assert.That(settingsPath, Is.EqualTo("Project/EasyFramework Tools/ExcelImporter"));
            var path = UnityEditorHelper.GetProjectSettingsFilePath(typeof(ExcelImporterSettings));
            var existed = File.Exists(path);
            var previous = existed ? File.ReadAllBytes(path) : null;
            try
            {
                var settings = ExcelImporterSettings.Instance;
                settings.useWorkbookSettings = false;
                settings.tableNamespace = "Persisted.Config";
                settings.rowKey = 12;
                settings.SaveEx();

                var reloaded = ExcelImporterSettings.ReloadEditorOnly();
                Assert.That(reloaded.excelDirectory, Is.EqualTo(_input));
                Assert.That(reloaded.useWorkbookSettings, Is.False);
                Assert.That(reloaded.tableNamespace, Is.EqualTo("Persisted.Config"));
                Assert.That(reloaded.rowKey, Is.EqualTo(12));
            }
            finally
            {
                if (existed) File.WriteAllBytes(path, previous);
                else if (File.Exists(path)) File.Delete(path);
                ExcelImporterSettings.ReloadEditorOnly();
            }
        }
    }
}
