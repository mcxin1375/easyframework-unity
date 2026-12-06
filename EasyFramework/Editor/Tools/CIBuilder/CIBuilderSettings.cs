using UnityEngine;

namespace EasyFramework.Editor
{
    [ProjectSettings(ProjectSettingsAttribute.ETag.Editor)]
    public class CIBuilderSettings : ProjectSettings<CIBuilderSettings>
    {
        [Header("AssetImporter")]
        public bool assetImporter;
        public bool excelImporter;
        public bool assetCreator;

        [Header("AssetBuilder")]
        public bool assetBuilder;
        public bool assetBundleBuilder;
        public bool dlcBuilder;

        [Header("PlayerBuilder")]
        public bool playerBuilder;

        [Header("SSHUploader")]
        [Tooltip("等待上传完成，失败时中断后续步骤。")]
        public bool sshUploaderSync;
        [Tooltip("启动独立命令行窗口，不等待上传完成。")]
        public bool sshUploaderWindow;
    }
}
