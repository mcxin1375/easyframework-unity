/*----------------------------------------------------------------
// author:Cookie(mcx)
// date:2024/5/8
// describe:
//----------------------------------------------------------------*/

using System;
using UnityEditor;

namespace EasyFramework.Editor
{
    public enum EAssetBundleBuildResType
    {
        All = 0,
        Shader = 1,
    }
    
    [Serializable]
    public class AssetBundleBuildInfo
    {
        public string abName;
        public EAssetBundleBuildResType abResType;
        public string[] directories;
    }

    public interface IAssetBundleBuilderSettings : IToolExtension
    {
        string[] BuildDirectories { get; }
        AssetBundleBuildInfo[] BuildInfos => null;
    }
    
    public class AssetBundleBuilder : ToolBase<AssetBundleBuilder>, IToolEvent<AssetBuilder>, IDLCBuilderExtension
    {
        public override int Order => ToolOrder.AssetBundleBuilder;
        
        public string DataPath => ProjectPlatformPath;

        public IAssetBundleBuilderSettings[] ToolSettings => ToolExtension<IAssetBundleBuilderSettings>.Instances;

        protected override void OnSelfExecute() => AssetBundleBuilderUtility.BuildBySettings(ProjectPlatformPath);

        
        [MenuItem("EasyFramework/Tools/AssetBundleBuilder - Execute", priority = ToolOrder.AssetBundleBuilder)]
        public static void MenuItem1() => Instance.Execute();
        [MenuItem("EasyFramework/Tools/AssetBundleBuilder - BuildManifestOnly", priority = ToolOrder.AssetBundleBuilder + 1)]
        public static void MenuItem2() => AssetBundleBuilderUtility.BuildManifestOnly();
        [MenuItem("EasyFramework/Tools/AssetBundleBuilder - CheckVerifyValidity", priority = ToolOrder.AssetBundleBuilder + 1)]
        public static void MenuItem3() => AssetBundleBuilderUtility.CheckVerifyValidity();
    }
}
