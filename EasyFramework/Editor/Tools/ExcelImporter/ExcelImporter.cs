using UnityEditor;

namespace EasyFramework.Editor
{
    public class ExcelImporter : ToolBase<ExcelImporter>
    {
        public override int Order => ToolOrder.ExcelImporter;

        protected override void OnSelfExecute() => ExcelImporterUtility.Import(ExcelImporterSettings.Instance);

        [MenuItem("EasyFramework/Tools/ExcelImporter - Execute", priority = ToolOrder.ExcelImporter)]
        public static void MenuItem() => Instance.Execute();
    }
}
