using UnityEngine;

namespace EasyFramework.HybridCLR.Editor
{
    [ProjectSettings(ProjectSettingsAttribute.ETag.Editor)]
    public class HybridCLRBuilderSettings : ProjectSettings<HybridCLRBuilderSettings>
    {
        [Header("自定义启动加载程序集；为空时加载全部热更新程序集")]
        public string[] customLoadDlls;
        [Header("元数据补充程序集")]
        public string[] stripDlls;
        [Header("热更新入口类型")]
        public string enterType = "HotUpdate";
        [Header("热更新入口方法")]
        public string enterMethod = "Enter";
    }
}
