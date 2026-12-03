#if EF_HYBRIDCLR
using EasyFramework.Editor;
using NUnit.Framework;

#if EF_HYBRIDCLR_9_OR_NEWER
using HybridCLRSettingsUtil = HybridCLR.SettingsUtil;
#else
using HybridCLRSettingsUtil = HybridCLR.Editor.SettingsUtil;
#endif

namespace EasyFramework.Tests
{
    public class HybridCLRBuilderTests
    {
        [TestCase(true)]
        [TestCase(false)]
        public void CreateVersionInfo_UsesConfiguredAssemblies(bool loadAll)
        {
            var hybridSettings = HybridCLRSettingsUtil.HybridCLRSettings;
            var builderSettings = HybridCLRBuilderSettings.Instance;
            var oldAssemblies = hybridSettings.hotUpdateAssemblies;
            var oldDefinitions = hybridSettings.hotUpdateAssemblyDefinitions;
            var oldLoadAll = builderSettings.loadAll;
            var oldLoadDlls = builderSettings.customLoadDlls;
            var oldStripDlls = builderSettings.stripDlls;

            try
            {
                hybridSettings.hotUpdateAssemblies = new[] { "Fixture.Hotfix", "Fixture.Features" };
                hybridSettings.hotUpdateAssemblyDefinitions = null;
                builderSettings.loadAll = loadAll;
                builderSettings.customLoadDlls = new[] { "Fixture.Features" };
                builderSettings.stripDlls = new[] { "Fixture.AOT" };

                var info = HybridCLRBuilderUtility.CreateHybridCLRVersionInfo();

                CollectionAssert.AreEqual(new[] { "Fixture.Hotfix", "Fixture.Features" }, info.allDlls);
                CollectionAssert.AreEqual(loadAll ? info.allDlls : builderSettings.customLoadDlls, info.loadDlls);
                CollectionAssert.AreEqual(new[] { "Fixture.AOT" }, info.stripDlls);
            }
            finally
            {
                hybridSettings.hotUpdateAssemblies = oldAssemblies;
                hybridSettings.hotUpdateAssemblyDefinitions = oldDefinitions;
                builderSettings.loadAll = oldLoadAll;
                builderSettings.customLoadDlls = oldLoadDlls;
                builderSettings.stripDlls = oldStripDlls;
            }
        }
    }
}
#endif
