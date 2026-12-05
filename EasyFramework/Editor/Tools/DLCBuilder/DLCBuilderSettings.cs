/*----------------------------------------------------------------
// author:Cookie(mcx)
// date:2023/6/23
// describe:
//----------------------------------------------------------------*/

using UnityEngine;

namespace EasyFramework.Editor
{
    public enum EDLCNameType
    {
        AppName,
        ToolVersion
    }

    [ProjectSettings(ProjectSettingsAttribute.ETag.Editor)]
    public class DLCBuilderSettings : ProjectSettings<DLCBuilderSettings>
    {
        /// <summary>
        /// 最大缓存版本数量，按照时间排序
        /// </summary>
        public int maxCacheNum = 10;

        public EDLCNameType dlcNameType = EDLCNameType.ToolVersion;
        /// <summary>
        /// DLC 打包模式，支持多选
        /// </summary>
        public EDLCModeOptions dlcModeOptions = EDLCModeOptions.ResList;

        public bool copyToStreamingAssets = true;
        
        [Header("指定DLC版本发布，为空自动选择最近一次打包")]
        public string releaseVersion;
    }
}
