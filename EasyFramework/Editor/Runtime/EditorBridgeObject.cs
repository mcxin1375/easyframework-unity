
#if EF_HYBRIDCLR
using EasyFramework.HybridCLR;
#endif

namespace EasyFramework.Editor
{
    public class EditorBridgeObject : IEditorBridgeObject
#if EF_HYBRIDCLR
        , IHybridCLREditorBridge
#endif
    {
        public IResLoader ResLoader => AssetBundleLoaderEditor.Instance;
        
#if EF_HYBRIDCLR
        public HybridCLRBuilderVersion HybridCLRBuilderVersion => HybridCLRBuilderUtility.CreateHybridCLRVersionInfo();
#endif
        
        public T LoadProjectSetting<T>() where T : ProjectSettings<T> => UnityEditorHelper.LoadProjectSettings<T>();
    }
}