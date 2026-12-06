using System;
using System.Collections;
using System.IO;
using System.Reflection;
using EasyFramework.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace EasyFramework.Tests
{
    public class SSHUploaderTests
    {
        private string _root;
        private string _tools;
        private string _config;
        private string _settingsJson;
        private FieldInfo _versionPathField;
        private object _previousVersionPath;
        private ToolVersion _previousVersion;
        private bool _canRemoveTools;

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
            _root = Path.Combine(project, "Library", "SSHUploaderTests", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_root);
            _config = Path.Combine(_root, "配置 文件.json");
            File.WriteAllText(_config, "{\"Protocol\":\"SFTP\",\"Host\":\"\",\"Port\":0,\"Username\":\"\",\"Password\":\"\",\"Directories\":[],\"Files\":[]}");
            _settingsJson = JsonUtility.ToJson(SSHUploaderSettings.Instance);
            SSHUploaderSettings.Instance.configFilePath = _config;
            _versionPathField = typeof(ToolBase<SSHUploader>).GetField("ToolsPlatformPath");
            _previousVersionPath = _versionPathField.GetValue(SSHUploader.Instance);
            _previousVersion = new ToolVersion();
            _previousVersion.SetToolVersion(SSHUploader.Instance.Version);
            _versionPathField.SetValue(SSHUploader.Instance, Path.Combine(_root, "Version"));
        }

        [TearDown]
        public void TearDown()
        {
            if (_settingsJson != null) JsonUtility.FromJsonOverwrite(_settingsJson, SSHUploaderSettings.Instance);
            if (_previousVersion != null)
            {
                _versionPathField.SetValue(SSHUploader.Instance, _previousVersionPath);
                SSHUploader.Instance.Version.SetToolVersion(_previousVersion);
            }
            if (_root != null && Directory.Exists(_root)) Directory.Delete(_root, true);
            if (_canRemoveTools && Directory.Exists(_tools)) Directory.Delete(_tools, true);
        }

        [Test]
        public void Execute_InstallsToolAndPropagatesFailureWithoutChangingConfigOrVersion()
        {
            var original = File.ReadAllBytes(_config);
            var version = SSHUploader.Instance.Version.buildIndex;
            var exception = Assert.Throws<InvalidOperationException>(() => SSHUploader.Instance.Execute());
            Assert.That(exception.Message, Does.Contain("退出码 1").And.Contain("Host and Username are required"));
            Assert.That(File.Exists(Path.Combine(_tools, "EasyFramework.SSH", "EasyFramework.SSH.exe")), Is.True);
            CollectionAssert.AreEqual(original, File.ReadAllBytes(_config));
            Assert.That(SSHUploader.Instance.Version.buildIndex, Is.EqualTo(version));
        }

        [Test]
        public void Provider_IsRegisteredAtProjectSettingsPath()
        {
            var factory = typeof(SSHUploaderProvider).GetMethod(nameof(SSHUploaderProvider.Create));
            Assert.That(factory.IsDefined(typeof(SettingsProviderAttribute), false), Is.True);
            Assert.That(typeof(ProjectSettingsProvider<SSHUploaderSettings>).IsAssignableFrom(typeof(SSHUploaderProvider)), Is.True);
            var path = typeof(SSHUploaderProvider).GetField("SettingsPath", BindingFlags.NonPublic | BindingFlags.Static).GetRawConstantValue();
            Assert.That(path, Is.EqualTo("Project/EasyFramework Tools/SSHUploader"));
        }

        [Test]
        public void SaveConfig_PreservesLeadingExampleCommentsWhileUpdatingMappings()
        {
            const string prefix = "/* 示例包含 { \"Host\": \"server\" } */\n// 上传映射说明\n";
            var original = prefix + "{\"Host\":\"old\",\"Directories\":[]}";
            const string updated = "{\"Host\":\"new.example\",\"Directories\":[{\"LocalPath\":\"../../Build/DLC\",\"RemotePath\":\"/uploads/DLC\"}]}";
            var save = typeof(SSHUploaderProvider).GetMethod("SaveConfig", BindingFlags.NonPublic | BindingFlags.Static);
            save.Invoke(null, new object[] { _config, original, updated });
            var saved = File.ReadAllText(_config);
            Assert.That(saved, Is.EqualTo(prefix + updated));

            save.Invoke(null, new object[] { _config, saved, updated });
            Assert.That(File.ReadAllText(_config), Is.EqualTo(prefix + updated));
        }

        [UnityTest]
        public IEnumerator Panel_DrawsMappingsAndPreservesConfigBeforeAndAfterInstall()
        {
            File.WriteAllText(_config, "/* 上传配置示例 */\n{\"Protocol\":\"SFTP\",\"Host\":\"example\",\"Port\":0,\"Username\":\"user\",\"Password\":\"secret\",\"Directories\":[{\"LocalPath\":\"a\",\"RemotePath\":\"/a\"}],\"Files\":[]}");
            var settingsPath = UnityEditorHelper.GetProjectSettingsFilePath(typeof(SSHUploaderSettings));
            var existed = File.Exists(settingsPath);
            var previous = existed ? File.ReadAllBytes(settingsPath) : null;
            var original = File.ReadAllBytes(_config);
            var window = ScriptableObject.CreateInstance<SSHUploaderPanelTestWindow>();
            try
            {
                window.ConfigPath = _config;
                window.Show();
                for (var i = 0; i < 30 && window.Repaints == 0 && window.Failure == null; i++) { window.Repaint(); yield return null; }
                Assert.That(window.Failure, Is.Null);
                Assert.That(window.Repaints, Is.GreaterThan(0));
                typeof(SSHUploaderUtility).GetMethod("Install", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, null);
                var count = window.Repaints;
                for (var i = 0; i < 30 && window.Repaints == count && window.Failure == null; i++) { window.Repaint(); yield return null; }
                Assert.That(window.Failure, Is.Null);
                Assert.That(window.Repaints, Is.GreaterThan(count));
                CollectionAssert.AreEqual(original, File.ReadAllBytes(_config));
            }
            finally
            {
                window.Close();
                if (existed) File.WriteAllBytes(settingsPath, previous);
                else if (File.Exists(settingsPath)) File.Delete(settingsPath);
                SSHUploaderSettings.ReloadEditorOnly();
            }
        }
    }

    public class SSHUploaderPanelTestWindow : EditorWindow
    {
        public string ConfigPath;
        public int Repaints;
        public Exception Failure;
        private SSHUploaderProvider _provider;

        private void OnGUI()
        {
            if (Failure != null) return;
            try
            {
                if (_provider == null)
                {
                    _provider = new SSHUploaderProvider();
                    _provider.OnActivate("", new VisualElement());
                    SSHUploaderSettings.Instance.configFilePath = ConfigPath;
                }
                _provider.OnGUI(string.Empty);
                if (UnityEngine.Event.current.type == EventType.Repaint) Repaints++;
            }
            catch (Exception ex) { Failure = ex; }
        }
        private void OnDisable() => _provider?.OnDeactivate();
    }
}
