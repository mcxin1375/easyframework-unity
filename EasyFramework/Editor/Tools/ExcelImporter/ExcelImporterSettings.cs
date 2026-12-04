namespace EasyFramework.Editor
{
    [ProjectSettings(ProjectSettingsAttribute.ETag.Editor)]
    public class ExcelImporterSettings : ProjectSettings<ExcelImporterSettings>
    {
        [UnityEngine.Tooltip("配置文件路径，相对于 Unity 工程根目录，或使用绝对路径。")]
        public string configFilePath = "EasyFramework.Tools/EasyFramework.Excel/EasyFramework.Excel.Config.json";
    }
}
