using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using EasyFramework;
using EasyFramework.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace EasyFramework.Tests
{
    public class ExcelImporterTests
    {
        [Serializable]
        private sealed class ExportConfig
        {
            public string InputExcelPath;
            public string OutputScriptPath;
            public string OutputDataPath;
            public string Namespace;
            public string ClassPrefix;
            public string ClassSuffix;
            public string OutputDataFileName;
            public string OutputDataType;
            public int RowDesc;
            public int RowKey;
            public int RowType;
            public int RowCS;
            public int RowDataIndex;
        }

        private string _root;
        private string _input;
        private string _code;
        private string _data;
        private string _configPath;
        private string _tools;
        private string _settingsJson;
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
            var configDirectory = Path.Combine(_root, "配置 文件");
            _configPath = Path.Combine(configDirectory, "export.json");
            Directory.CreateDirectory(_input);
            Directory.CreateDirectory(_code);
            Directory.CreateDirectory(_data);
            Directory.CreateDirectory(configDirectory);
            var packageTools = Path.Combine(PackageInfo.FindForAssembly(typeof(ExcelImporter).Assembly).resolvedPath, "Tool~", "EasyFramework.Excel");
            File.Copy(Path.Combine(packageTools, "#Template.xlsx"), Path.Combine(_input, "测试 表格.xlsx"));
            var config = JsonUtility.FromJson<ExportConfig>(File.ReadAllText(Path.Combine(packageTools, "EasyFramework.Excel.Config.json")));
            config.InputExcelPath = "../输入 表格";
            config.OutputScriptPath = "../代码 输出";
            config.OutputDataPath = "../数据 输出";
            File.WriteAllText(_configPath, JsonUtility.ToJson(config, true));

            var settings = ExcelImporterSettings.Instance;
            _settingsJson = JsonUtility.ToJson(settings);
            settings.configFilePath = _configPath;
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

        [TestCase("json", "Export 数据.bytes", "Export 数据.json")]
        [TestCase("binary", "Export 数据.json", "Export 数据.bytes")]
        [TestCase("JsOn", "Export 数据", "Export 数据.json")]
        [TestCase("BINARY", "Export 数据", "Export 数据.bytes")]
        public void Menu_ExportsWithConfigAndPreservesOtherFilesAndMeta(string format, string configuredName, string expectedName)
        {
            var config = JsonUtility.FromJson<ExportConfig>(File.ReadAllText(_configPath));
            config.Namespace = "Sample.Data";
            config.ClassPrefix = "Config";
            config.ClassSuffix = "Row";
            config.OutputDataFileName = configuredName;
            config.OutputDataType = format;
            File.WriteAllText(_configPath, JsonUtility.ToJson(config, true));
            var originalConfig = File.ReadAllBytes(_configPath);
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
            Assert.That(File.Exists(Path.Combine(_code, "Table.Loader.g.cs")), Is.True);
            var dataPath = Path.Combine(_data, expectedName);
            if (format.Equals("binary", StringComparison.OrdinalIgnoreCase))
                Assert.That(Encoding.ASCII.GetString(File.ReadAllBytes(dataPath).Take(9).ToArray()), Is.EqualTo("EASYEXCEL"));
            else
                Assert.That(File.ReadAllText(dataPath), Does.StartWith("{"));
            Assert.That(File.ReadAllText(Path.Combine(_code, "Table.Class.g.cs.meta")), Is.EqualTo("original guid"));
            Assert.That(File.ReadAllText(Path.Combine(_code, "unrelated.cs")), Is.EqualTo("unrelated code"));
            Assert.That(File.ReadAllText(Path.Combine(_data, "other.json")), Is.EqualTo("unrelated data"));
            CollectionAssert.AreEqual(originalConfig, File.ReadAllBytes(_configPath));
            Assert.That(ExcelImporter.Instance.Version.buildIndex, Is.EqualTo(version + 1));
        }

        [UnityTest]
        public IEnumerator A_ProjectSettings_OpensExcelImporter()
        {
            var settingsPath = UnityEditorHelper.GetProjectSettingsFilePath(typeof(ExcelImporterSettings));
            var existed = File.Exists(settingsPath);
            var previous = existed ? File.ReadAllBytes(settingsPath) : null;
            var openWindows = Resources.FindObjectsOfTypeAll<EditorWindow>().Select(window => window.GetInstanceID()).ToArray();
            EditorWindow settingsWindow = null;
            try
            {
                SettingsService.OpenProjectSettings("Project/EasyFramework Tools/ExcelImporter");
                for (var i = 0; i < 30 && settingsWindow == null; i++)
                {
                    yield return null;
                    settingsWindow = Resources.FindObjectsOfTypeAll<EditorWindow>()
                        .FirstOrDefault(window => window.GetType().Name == "ProjectSettingsWindow");
                }
                Assert.That(settingsWindow, Is.Not.Null, string.Join(", ", Resources.FindObjectsOfTypeAll<EditorWindow>().Select(window => window.GetType().FullName)));
                Assert.That(Singleton<ExcelImporterProvider>.HasInstance(), Is.True);
            }
            finally
            {
                if (settingsWindow != null && !openWindows.Contains(settingsWindow.GetInstanceID())) settingsWindow.Close();
                if (existed) File.WriteAllBytes(settingsPath, previous);
                else if (File.Exists(settingsPath)) File.Delete(settingsPath);
                ExcelImporterSettings.ReloadEditorOnly();
            }
        }

        [Test]
        public void InvalidConfig_LeavesExistingOutputAndToolVersionUnchanged()
        {
            var config = JsonUtility.FromJson<ExportConfig>(File.ReadAllText(_configPath));
            config.OutputDataType = "invalid";
            File.WriteAllText(_configPath, JsonUtility.ToJson(config, true));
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
        public void CorruptWorkbook_DoesNotPublishPartialData()
        {
            File.WriteAllText(Path.Combine(_input, "broken.xlsx"), "invalid workbook");
            var code = Path.Combine(_code, "Table.Loader.g.cs");
            var data = Path.Combine(_data, "ConfigData.bytes");
            File.WriteAllText(code, "old code");
            File.WriteAllText(data, "old data");
            var error = Assert.Throws<InvalidOperationException>(() => ExcelImporterUtility.Import(ExcelImporterSettings.Instance));
            Assert.That(error.Message, Does.Contain("broken.xlsx"));
            Assert.That(File.ReadAllText(code), Is.EqualTo("old code"));
            Assert.That(File.ReadAllText(data), Is.EqualTo("old data"));
        }

        [Test]
        public void OverlappingDirectories_AreRejected()
        {
            var config = JsonUtility.FromJson<ExportConfig>(File.ReadAllText(_configPath));
            config.OutputScriptPath = "../输入 表格";
            File.WriteAllText(_configPath, JsonUtility.ToJson(config, true));

            Assert.Throws<ArgumentException>(() => ExcelImporterUtility.Import(ExcelImporterSettings.Instance));
            Assert.That(File.Exists(Path.Combine(_input, "测试 表格.xlsx")), Is.True);
        }

        [Test]
        public void InstallExcel_PreservesExistingConfigAndOtherTools()
        {
            var excel = Path.Combine(_tools, "EasyFramework.Excel");
            var config = Path.Combine(excel, "EasyFramework.Excel.Config.json");
            var other = Path.Combine(_tools, "OtherTool", "keep.txt");
            Directory.CreateDirectory(excel);
            Directory.CreateDirectory(Path.GetDirectoryName(other));
            File.WriteAllText(config, "existing configuration");
            File.WriteAllText(other, "other tool");
            var installed = typeof(ExcelImporterUtility).GetProperty("IsInstalled", BindingFlags.NonPublic | BindingFlags.Static);
            var install = typeof(ExcelImporterUtility).GetMethod("Install", BindingFlags.NonPublic | BindingFlags.Static);

            Assert.That(installed.GetValue(null), Is.False);
            install.Invoke(null, null);

            Assert.That(installed.GetValue(null), Is.True);
            Assert.That(File.Exists(Path.Combine(excel, "#Template.xlsx")), Is.True);
            Assert.That(File.ReadAllText(config), Is.EqualTo("existing configuration"));
            Assert.That(File.ReadAllText(other), Is.EqualTo("other tool"));
            CollectionAssert.AreEquivalent(new[] { "EasyFramework.Excel", "OtherTool" }, Directory.GetDirectories(_tools).Select(Path.GetFileName));
        }

        [Test]
        public void Import_InstallsExcelWhenAnotherToolIsAlreadyPresent()
        {
            var other = Path.Combine(_tools, "OtherTool", "keep.txt");
            Directory.CreateDirectory(Path.GetDirectoryName(other));
            File.WriteAllText(other, "other tool");

            ExcelImporterUtility.Import(ExcelImporterSettings.Instance);

            Assert.That(File.Exists(Path.Combine(_tools, "EasyFramework.Excel", "EasyFramework.Excel.exe")), Is.True);
            Assert.That(File.ReadAllText(other), Is.EqualTo("other tool"));
            Assert.That(File.Exists(Path.Combine(_code, "Table.Class.g.cs")), Is.True);
        }

        [Test]
        public void PanelChanges_UpdateTheSelectedJsonUsedByTheExporter()
        {
            var save = typeof(ExcelImporterProvider).GetMethod("SaveConfigValue", BindingFlags.NonPublic | BindingFlags.Static);
            var content = File.ReadAllText(_configPath).Replace("{", "{\n  \"Additional\": \"keep\",");
            File.WriteAllText(_configPath, content);
            save.Invoke(null, new object[] { _configPath, "Namespace", "Panel.Data" });
            save.Invoke(null, new object[] { _configPath, "OutputDataType", "binary" });
            File.WriteAllText(_configPath, File.ReadAllText(_configPath).Replace("Panel.Data", "External.Data"));
            save.Invoke(null, new object[] { _configPath, "ClassPrefix", "Cfg" });

            var saved = File.ReadAllText(_configPath);
            Assert.That(saved, Does.Contain("\"Additional\": \"keep\""));
            Assert.That(JsonUtility.FromJson<ExportConfig>(saved).Namespace, Is.EqualTo("External.Data"));
            ExcelImporterUtility.Import(ExcelImporterSettings.Instance);

            var code = File.ReadAllText(Path.Combine(_code, "Table.Class.g.cs"));
            Assert.That(code, Does.Contain("namespace External.Data"));
            Assert.That(code, Does.Contain("class CfgTemplate"));
            Assert.That(Encoding.ASCII.GetString(File.ReadAllBytes(Path.Combine(_data, "ConfigData.bytes")).Take(9).ToArray()), Is.EqualTo("EASYEXCEL"));
        }

        [Test]
        public void PanelChanges_DoNotOverwriteInvalidJson()
        {
            File.WriteAllText(_configPath, "{ invalid json");
            var before = File.ReadAllBytes(_configPath);
            var save = typeof(ExcelImporterProvider).GetMethod("SaveConfigValue", BindingFlags.NonPublic | BindingFlags.Static);

            Assert.Throws<TargetInvocationException>(() => save.Invoke(null, new object[] { _configPath, "Namespace", "Changed" }));
            CollectionAssert.AreEqual(before, File.ReadAllBytes(_configPath));
        }

        [UnityTest]
        public IEnumerator Panel_DrawsBeforeAndAfterInstallingExcel()
        {
            var settingsPath = UnityEditorHelper.GetProjectSettingsFilePath(typeof(ExcelImporterSettings));
            var existed = File.Exists(settingsPath);
            var previous = existed ? File.ReadAllBytes(settingsPath) : null;
            var window = ScriptableObject.CreateInstance<ExcelImporterPanelTestWindow>();
            try
            {
                window.ConfigPath = _configPath;
                window.Show();
                for (var i = 0; i < 30 && window.Repaints == 0 && window.Failure == null; i++)
                {
                    window.Repaint();
                    yield return null;
                }
                Assert.That(window.Failure, Is.Null);
                Assert.That(window.Repaints, Is.GreaterThan(0));
                Assert.That(File.Exists(Path.Combine(_tools, "EasyFramework.Excel", "EasyFramework.Excel.exe")), Is.False);
                var configBefore = File.ReadAllBytes(_configPath);
                typeof(ExcelImporterUtility).GetMethod("Install", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, null);
                var previousRepaints = window.Repaints;
                for (var i = 0; i < 30 && window.Repaints == previousRepaints && window.Failure == null; i++)
                {
                    window.Repaint();
                    yield return null;
                }
                Assert.That(window.Failure, Is.Null);
                Assert.That(window.Repaints, Is.GreaterThan(previousRepaints));
                CollectionAssert.AreEqual(configBefore, File.ReadAllBytes(_configPath));
            }
            finally
            {
                window.Close();
                if (existed) File.WriteAllBytes(settingsPath, previous);
                else if (File.Exists(settingsPath)) File.Delete(settingsPath);
                ExcelImporterSettings.ReloadEditorOnly();
            }
        }

        [Test]
        public void ConfigPath_IsSavedAndReloadedAtTheProjectSettingsPath()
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
                ExcelImporterSettings.Instance.configFilePath = _configPath;
                ExcelImporterSettings.Instance.SaveEx();

                var reloaded = ExcelImporterSettings.ReloadEditorOnly();
                Assert.That(reloaded.configFilePath, Is.EqualTo(_configPath));
            }
            finally
            {
                if (existed) File.WriteAllBytes(path, previous);
                else if (File.Exists(path)) File.Delete(path);
                ExcelImporterSettings.ReloadEditorOnly();
            }
        }
    }

    public class ExcelImporterPanelTestWindow : EditorWindow
    {
        public string ConfigPath;
        public int Repaints;
        public Exception Failure;
        private ExcelImporterProvider _provider;

        private void OnGUI()
        {
            if (Failure != null) return;
            try
            {
                if (_provider == null)
                {
                    _provider = new ExcelImporterProvider();
                    _provider.OnActivate("", new VisualElement());
                    ExcelImporterSettings.Instance.configFilePath = ConfigPath;
                }
                _provider.OnGUI(string.Empty);
                if (UnityEngine.Event.current.type == EventType.Repaint) Repaints++;
            }
            catch (Exception ex) { Failure = ex; }
        }

        private void OnDisable() => _provider?.OnDeactivate();
    }
}
