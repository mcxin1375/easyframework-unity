using UnityEditor;
using UnityEngine;

namespace EasyFramework.Editor
{
    public class ExcelImporterProvider : ProjectSettingsProvider<ExcelImporterSettings>
    {
        private const string SettingsPath = ToolsProvider.SettingPath + "/" + nameof(ExcelImporter);

        [SettingsProvider]
        public static SettingsProvider Create() => Singleton<ExcelImporterProvider>.Instance;

        public ExcelImporterProvider() : base(SettingsPath) { }

        protected override void OnDrawSettingsBefore(string searchContext)
        {
            EditorGUILayout.HelpBox("路径相对于 Unity 工程根目录。导出仅更新生成文件，不清空输出目录或删除 .meta。工具缺失时会自动安装。", MessageType.Info);
        }

        protected override void DrawSettingsProperty(SerializedProperty property)
        {
            var workbookField = property.name == nameof(ExcelImporterSettings.outputFormat)
                || property.name == nameof(ExcelImporterSettings.tableNamespace)
                || property.name == nameof(ExcelImporterSettings.classPrefix)
                || property.name == nameof(ExcelImporterSettings.classSuffix)
                || property.name == nameof(ExcelImporterSettings.outputDataFileName)
                || property.name == nameof(ExcelImporterSettings.rowDesc)
                || property.name == nameof(ExcelImporterSettings.rowKey)
                || property.name == nameof(ExcelImporterSettings.rowType)
                || property.name == nameof(ExcelImporterSettings.rowCS)
                || property.name == nameof(ExcelImporterSettings.rowDataIndex);
            using (new EditorGUI.DisabledScope(workbookField && Settings.useWorkbookSettings))
                base.DrawSettingsProperty(property);
        }
    }
}
