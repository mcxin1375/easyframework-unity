namespace EasyFramework.HybridCLR
{
    public static class FHybridCLR
    {
#if UNITY_EDITOR
        public static IHybridCLRManager Manager { get; private set; }

        public static void SetEditorManager(IHybridCLRManager manager) => Manager = manager;
#else
        public static IHybridCLRManager Manager { get; } = new HybridCLRManager();
#endif
    }
}
