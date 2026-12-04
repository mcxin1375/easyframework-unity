#if EF_HYBRIDCLR
using EasyFramework.Editor;
using EasyFramework.HybridCLR;
using NUnit.Framework;
using UnityEditor;

namespace EasyFramework.Tests
{
    public class HybridCLRBuilderTests
    {
        [Test]
        public void HybridCLRAssembly_UsesMatchingNamespace()
        {
            var assembly = typeof(HybridCLRManager).Assembly;
            foreach (var type in assembly.GetExportedTypes())
                Assert.That(type.Namespace, Is.EqualTo(assembly.GetName().Name), type.FullName);
        }

        [Test]
        public void HybridCLRSettings_HaveOwnProviderAndRuntimeResource()
        {
            var settings = UnityEngine.ScriptableObject.CreateInstance<HybridCLRSettings>();
            try
            {
                Assert.That(settings.enterType, Is.EqualTo("HotUpdate"));
                Assert.That(settings.enterMethod, Is.EqualTo("Enter"));
                Assert.That(typeof(EasyFrameworkSettings).GetField("enterType"), Is.Null);
                Assert.That(typeof(EasyFrameworkSettings).GetField("enterMethod"), Is.Null);
                Assert.That(UnityEditorHelper.GetProjectSettingsFilePath(typeof(HybridCLRSettings)),
                    Is.EqualTo($"{EasyFrameworkPreferences.AssetsDataResourcesPath}/HybridCLRSettings.asset"));

                var provider = System.Type.GetType("EasyFramework.HybridCLR.Editor.HybridCLRProvider, EasyFramework.HybridCLR.Editor");
                Assert.That(provider, Is.Not.Null);
                Assert.That(typeof(ProjectSettingsProvider<HybridCLRSettings>).IsAssignableFrom(provider), Is.True);
                Assert.That(provider.GetField("SettingPath").GetRawConstantValue(), Is.EqualTo("Project/EasyFramework/HybridCLR"));
                Assert.That(provider.GetMethod("Create").IsDefined(typeof(SettingsProviderAttribute), false), Is.True);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(settings);
            }
        }

        [TestCase("HybridCLRFixtureEntry")]
        [TestCase("EasyFramework.Tests.HybridCLRFixtureEntry")]
        public void HybridCLRHelper_Enter_ResolvesRelativeAndFullTypeNames(string entryType)
        {
            var settings = HybridCLRSettings.Instance;
            var oldType = settings.enterType;
            var oldMethod = settings.enterMethod;
            try
            {
                settings.enterType = entryType;
                settings.enterMethod = nameof(HybridCLRFixtureEntry.Enter);
                HybridCLRFixtureEntry.Calls = 0;

                HybridCLRHelper.Enter(typeof(HybridCLRFixtureEntry).Assembly);

                Assert.That(HybridCLRFixtureEntry.Calls, Is.EqualTo(1));
            }
            finally
            {
                settings.enterType = oldType;
                settings.enterMethod = oldMethod;
                HybridCLRFixtureEntry.Calls = 0;
            }
        }

        [Test]
        public void EnterEditor_UsesConfiguredAssembliesAndInvokesEntry()
        {
            var hybridSettings = global::HybridCLR.SettingsUtil.HybridCLRSettings;
            var builderSettings = HybridCLRBuilderSettings.Instance;
            var entrySettings = HybridCLRSettings.Instance;
            var oldAssemblies = hybridSettings.hotUpdateAssemblies;
            var oldDefinitions = hybridSettings.hotUpdateAssemblyDefinitions;
            var oldLoadAll = builderSettings.loadAll;
            var oldEntryType = entrySettings.enterType;
            var oldEntryMethod = entrySettings.enterMethod;

            try
            {
                hybridSettings.hotUpdateAssemblies = new[] { typeof(HybridCLRFixtureEntry).Assembly.GetName().Name };
                hybridSettings.hotUpdateAssemblyDefinitions = null;
                builderSettings.loadAll = true;
                entrySettings.enterType = typeof(HybridCLRFixtureEntry).FullName;
                entrySettings.enterMethod = nameof(HybridCLRFixtureEntry.Enter);
                HybridCLRFixtureEntry.Calls = 0;
                HybridCLRManager.EResult? result = null;
                var manager = new HybridCLRManager();

                manager.EnterEditor(value => result = value);

                Assert.That(typeof(HybridCLRManager).Assembly.GetName().Name, Is.EqualTo("EasyFramework.HybridCLR"));
                Assert.That(typeof(F).GetProperty("HybridCLRManager"), Is.Null);
                Assert.That(result, Is.EqualTo(HybridCLRManager.EResult.Success));
                Assert.That(manager.State, Is.EqualTo(HybridCLRManager.EState.Completed));
                Assert.That(HybridCLRFixtureEntry.Calls, Is.EqualTo(1));
            }
            finally
            {
                hybridSettings.hotUpdateAssemblies = oldAssemblies;
                hybridSettings.hotUpdateAssemblyDefinitions = oldDefinitions;
                builderSettings.loadAll = oldLoadAll;
                entrySettings.enterType = oldEntryType;
                entrySettings.enterMethod = oldEntryMethod;
                HybridCLRFixtureEntry.Calls = 0;
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void CreateVersionInfo_UsesConfiguredAssemblies(bool loadAll)
        {
            var hybridSettings = global::HybridCLR.SettingsUtil.HybridCLRSettings;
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

    public static class HybridCLRFixtureEntry
    {
        public static int Calls;
        public static void Enter() => Calls++;
    }
}
#endif
