using UnityEditor;

namespace EasyFramework.Editor
{
    public class CIBuilder : ToolBase<CIBuilder>
    {
        public override int Order => ToolOrder.CIBuilder;

        protected override void OnSelfExecute()
        {
            var settings = CIBuilderSettings.Instance;

            if (settings.assetImporter) AssetImporter.Instance.Execute();
            if (settings.excelImporter) ExcelImporter.Instance.Execute();
            if (settings.assetCreator) AssetCreator.Instance.Execute();

            if (settings.assetBuilder) AssetBuilder.Instance.Execute();
            if (settings.assetBundleBuilder) AssetBundleBuilder.Instance.Execute();
            if (settings.dlcBuilder) DLCBuilder.Instance.Execute();

            if (settings.playerBuilder) PlayerBuilder.Instance.Execute();

            if (settings.sshUploaderSync) SSHUploader.Instance.ExecuteSync();
            if (settings.sshUploaderWindow) SSHUploader.Instance.Execute();
        }

        [MenuItem("EasyFramework/Tools/CIBuilder - Execute", priority = ToolOrder.CIBuilder)]
        public static void MenuItem() => Instance.Execute();
    }
}
