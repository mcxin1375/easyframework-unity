using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace EasyFramework.Editor
{
    public class SSHUploaderProvider : ProjectSettingsProvider<SSHUploaderSettings>
    {
        private const string SettingsPath = ToolsProvider.SettingPath + "/" + nameof(SSHUploader);
        private static readonly string[] Protocols = { "SFTP", "FTP" };
        private static readonly string[] SyncModes = { "AddOnly", "AddAndOverwrite", "MirrorLocal" };
        private static readonly string[] SyncModeLabels = { "0 - 只添加", "1 - 添加并覆盖", "2 - 完全以本地为准" };
        private string _installError;
        private string _executeError;

        [SettingsProvider]
        public static SettingsProvider Create() => Singleton<SSHUploaderProvider>.Instance;

        public SSHUploaderProvider() : base(SettingsPath) { }

        protected override void OnDrawSettingsBefore(string searchContext)
        {
            EditorGUILayout.HelpBox("先填写 Host、Username、Password，再在 Directories 或 Files 中添加上传映射。配置文件路径相对于 Unity 工程根目录；LocalPath 相对于配置文件。密码保存在所选配置中。", MessageType.Info);
            if (!SSHUploaderUtility.IsInstalled)
            {
                EditorGUILayout.HelpBox("尚未安装 SSH 工具。", MessageType.Warning);
                var warning = GUILayoutUtility.GetLastRect();
                var width = Mathf.Min(72f, Mathf.Max(0f, warning.width - 44f));
                var button = new Rect(warning.xMax - width - 8f, warning.center.y - EditorGUIUtility.singleLineHeight / 2f, width, EditorGUIUtility.singleLineHeight);
                if (GUI.Button(button, "Install"))
                {
                    try { SSHUploaderUtility.Install(); _installError = null; }
                    catch (Exception ex) { _installError = ex.Message; }
                }
                if (!string.IsNullOrEmpty(_installError)) EditorGUILayout.HelpBox(_installError, MessageType.Error);
            }
        }

        protected override void OnDrawSettingsAfter(string searchContext)
        {
            if (Settings == null) return;
            try
            {
                var path = SSHUploaderUtility.ResolveConfigPath(Settings.configFilePath);
                var original = File.ReadAllText(path);
                var config = JObject.Parse(original);
                EditorGUILayout.Space();
                EditorGUILayout.LabelField("SSH JSON 配置", EditorStyles.boldLabel);
                EditorGUI.BeginChangeCheck();
                foreach (var property in config.Properties())
                {
                    if (property.Value is JArray array && (property.Name == "Directories" || property.Name == "Files"))
                    {
                        DrawMappings(property.Name, array);
                    }
                    else if (property.Value.Type == JTokenType.String)
                    {
                        var value = property.Value.Value<string>();
                        if (property.Name == "Password") value = EditorGUILayout.PasswordField(property.Name, value);
                        else if (property.Name == "Protocol" && Array.Exists(Protocols, item => item.Equals(value, StringComparison.OrdinalIgnoreCase)))
                            value = Protocols[EditorGUILayout.Popup(property.Name, value.Equals("FTP", StringComparison.OrdinalIgnoreCase) ? 1 : 0, Protocols)];
                        else if (property.Name == "SyncMode" && Array.Exists(SyncModes, item => item.Equals(value, StringComparison.OrdinalIgnoreCase)))
                            value = SyncModes[EditorGUILayout.Popup(property.Name, Array.FindIndex(SyncModes, item => item.Equals(value, StringComparison.OrdinalIgnoreCase)), SyncModes)];
                        else value = EditorGUILayout.TextField(property.Name, value);
                        property.Value = value;
                    }
                    else if (property.Value.Type == JTokenType.Integer && property.Name == "SyncMode")
                    {
                        var value = property.Value.Value<int>();
                        property.Value = EditorGUILayout.Popup(property.Name, value is >= 0 and <= 2 ? value : 1, SyncModeLabels);
                    }
                    else if (property.Value.Type == JTokenType.Integer)
                        property.Value = EditorGUILayout.IntField(property.Name, property.Value.Value<int>());
                    else if (property.Value.Type == JTokenType.Boolean)
                        property.Value = EditorGUILayout.Toggle(property.Name, property.Value.Value<bool>());
                    else EditorGUILayout.LabelField(property.Name, property.Value.ToString(Formatting.None));
                }
                if (EditorGUI.EndChangeCheck()) SaveConfig(path, original, config.ToString(Formatting.Indented));
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is JsonException || ex is ArgumentException || ex is OverflowException)
            {
                EditorGUILayout.HelpBox("无法读取或保存 SSH 配置：" + ex.Message, MessageType.Error);
            }

            if (GUILayout.Button("Execute"))
            {
                try { SSHUploader.Instance.Execute(); _executeError = null; }
                catch (Exception ex) { _executeError = ex.Message; }
            }
            if (!string.IsNullOrEmpty(_executeError)) EditorGUILayout.HelpBox(_executeError, MessageType.Error);
        }

        private static void SaveConfig(string path, string original, string config)
        {
            var prefix = Regex.Match(original, @"\A(?:\s+|//[^\r\n]*(?:\r\n|\r|\n|$)|/\*[\s\S]*?\*/)*").Value;
            File.WriteAllText(path, prefix + config, new UTF8Encoding(false));
        }

        private static void DrawMappings(string label, JArray mappings)
        {
            EditorGUILayout.LabelField(label, EditorStyles.boldLabel);
            var remove = -1;
            for (var i = 0; i < mappings.Count; i++)
            {
                EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                if (mappings[i] is JObject mapping)
                {
                    mapping["LocalPath"] = EditorGUILayout.TextField("LocalPath", (string)mapping["LocalPath"] ?? "");
                    mapping["RemotePath"] = EditorGUILayout.TextField("RemotePath", (string)mapping["RemotePath"] ?? "");
                }
                else EditorGUILayout.HelpBox("映射必须是包含 LocalPath 和 RemotePath 的对象。", MessageType.Error);
                if (GUILayout.Button("Remove")) remove = i;
                EditorGUILayout.EndVertical();
            }
            if (remove >= 0) { mappings.RemoveAt(remove); GUI.changed = true; }
            if (GUILayout.Button("Add " + label))
            {
                mappings.Add(new JObject { ["LocalPath"] = "", ["RemotePath"] = "" });
                GUI.changed = true;
            }
        }
    }
}
