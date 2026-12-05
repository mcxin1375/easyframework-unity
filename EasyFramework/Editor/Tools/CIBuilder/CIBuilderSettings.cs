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
    }
}
