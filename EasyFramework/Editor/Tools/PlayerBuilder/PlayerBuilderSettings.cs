/*----------------------------------------------------------------
// author:Cookie(mcx)
// date:2023/6/23
// describe:
//----------------------------------------------------------------*/

using UnityEngine;
using UnityEngine.Serialization;

namespace EasyFramework.Editor
{
    [ProjectSettings(ProjectSettingsAttribute.ETag.Editor)]
    public class PlayerBuilderSettings : ProjectSettings<PlayerBuilderSettings>
    {
        [Header("应用AppSettings到PlayerSettings")]
        [FormerlySerializedAs("preSettingsEnabled")]
        public bool applyAppSettings = true;
        [Header("清理缓存目录: *_DoNotShip")]
        public bool cleanupTempDir = true;

        public bool developmentBuild;
    }
}
