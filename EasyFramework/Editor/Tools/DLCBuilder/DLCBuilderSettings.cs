/*----------------------------------------------------------------
// author:Cookie(mcx)
// date:2023/6/23
// describe:
//----------------------------------------------------------------*/

using UnityEngine;
using UnityEngine.Serialization;

namespace EasyFramework.Editor
{
    public enum EDLCNameOptions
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

        public EDLCNameOptions buildName = EDLCNameOptions.ToolVersion;
        /// <summary>
        /// DLC 打包模式，支持多选
        /// </summary>
        public EDLCModeOptions buildMode = EDLCModeOptions.ResList;

        [FormerlySerializedAs("copyVersionToStreamingAssets")]
        public bool copyToStreamingAssets = true;
        
        [Header("指定DLC版本发布，为空自动选择最近一次打包")]
        public string releaseVersion;
    }
}
