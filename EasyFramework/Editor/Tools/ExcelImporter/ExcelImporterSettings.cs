using UnityEngine;

namespace EasyFramework.Editor
{
    public enum ExcelOutputFormat
    {
        Json,
        Binary
    }

    [ProjectSettings(ProjectSettingsAttribute.ETag.Editor)]
    public class ExcelImporterSettings : ProjectSettings<ExcelImporterSettings>
    {
        [Tooltip("相对于 Unity 工程根目录，或使用绝对路径。")]
        public string excelDirectory = "../Config/Excels";
        [Tooltip("生成的 C# 文件目录。")]
        public string codeOutputDirectory = "Assets/Scripts/Config";
        [Tooltip("生成的数据文件目录。")]
        public string dataOutputDirectory = "Assets/Res_DLC/Config";
        [Header("Excel 工作簿设置")]
        [Tooltip("启用时使用输入目录中的 #_Settings.xlsx，找不到时使用工具的默认设置。")]
        public bool useWorkbookSettings = true;
        [Tooltip("关闭 Use Workbook Settings 时，下列字段覆盖工作簿设置。")]
        public ExcelOutputFormat outputFormat = ExcelOutputFormat.Json;
        public string tableNamespace = "Game";
        public string classPrefix = "";
        public string classSuffix = "";
        public string outputDataFileName = "ConfigData.bytes";
        public int rowDesc = 1;
        public int rowKey = 2;
        public int rowType = 3;
        public int rowCS = 5;
        public int rowDataIndex = 6;
    }
}
