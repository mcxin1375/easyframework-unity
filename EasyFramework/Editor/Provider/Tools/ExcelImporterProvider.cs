using System;
using System.IO;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace EasyFramework.Editor
{
    public class ExcelImporterProvider : ProjectSettingsProvider<ExcelImporterSettings>
    {
        private const string SettingsPath = ToolsProvider.SettingPath + "/" + nameof(ExcelImporter);
        private static readonly string[] OutputTypes = { "json", "binary" };
        private string _installError;

        [SettingsProvider]
        public static SettingsProvider Create() => Singleton<ExcelImporterProvider>.Instance;

        public ExcelImporterProvider() : base(SettingsPath) { }

        protected override void OnDrawSettingsBefore(string searchContext)
        {
            EditorGUILayout.HelpBox("配置文件路径相对于 Unity 工程根目录；Excel 和输出路径以配置文件为基准。导出仅更新生成文件，保留其他文件和 .meta。", MessageType.Info);
            if (!ExcelImporterUtility.IsInstalled)
            {
                EditorGUILayout.HelpBox("尚未安装 Excel 工具。", MessageType.Warning);
                var warning = GUILayoutUtility.GetLastRect();
                var buttonWidth = Mathf.Min(72f, Mathf.Max(0f, warning.width - 44f));
                var button = new Rect(warning.xMax - buttonWidth - 8f, warning.center.y - EditorGUIUtility.singleLineHeight / 2f, buttonWidth, EditorGUIUtility.singleLineHeight);
                if (GUI.Button(button, "Install"))
                {
                    try
                    {
                        ExcelImporterUtility.Install();
                        _installError = null;
                    }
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
                var path = ExcelImporterUtility.ResolveConfigPath(Settings.configFilePath);
                var config = JObject.Parse(File.ReadAllText(path));
                EditorGUILayout.Space();
                EditorGUILayout.LabelField("Excel JSON 配置", EditorStyles.boldLabel);
                foreach (var property in config.Properties())
                {
                    EditorGUI.BeginChangeCheck();
                    object value;
                    switch (property.Value.Type)
                    {
                        case JTokenType.String:
                            var text = property.Value.Value<string>();
                            if (property.Name == "OutputDataType" && Array.Exists(OutputTypes, option => option.Equals(text, StringComparison.OrdinalIgnoreCase)))
                            {
                                var index = text.Equals("binary", StringComparison.OrdinalIgnoreCase) ? 1 : 0;
                                value = OutputTypes[EditorGUILayout.Popup(property.Name, index, OutputTypes)];
                            }
                            else value = EditorGUILayout.TextField(property.Name, text);
                            break;
                        case JTokenType.Integer:
                            value = EditorGUILayout.IntField(property.Name, property.Value.Value<int>());
                            break;
                        case JTokenType.Boolean:
                            value = EditorGUILayout.Toggle(property.Name, property.Value.Value<bool>());
                            break;
                        default:
                            EditorGUILayout.LabelField(property.Name, property.Value.ToString(Formatting.None));
                            value = null;
                            break;
                    }
                    if (EditorGUI.EndChangeCheck()) SaveConfigValue(path, property.Name, value);
                }
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is JsonException || ex is ArgumentException)
            {
                EditorGUILayout.HelpBox("无法读取或保存 Excel 配置：" + ex.Message, MessageType.Error);
            }
        }

        private static void SaveConfigValue(string path, string name, object value)
        {
            var config = JObject.Parse(File.ReadAllText(path));
            config[name] = JToken.FromObject(value);
            File.WriteAllText(path, config.ToString(Formatting.Indented), new UTF8Encoding(false));
        }
    }
}
