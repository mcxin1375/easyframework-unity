#if HYBRIDCLR_PRESENT
using EasyFramework.Editor;
using EasyFramework.HybridCLR;
using EasyFramework.HybridCLR.Editor;
using NUnit.Framework;
using UnityEditor;

namespace EasyFramework.Tests
{
    public class HybridCLRManagerTests
    {
        [Test]
        public void HybridCLRAssembly_UsesMatchingNamespace()
        {
            var assembly = typeof(HybridCLRManager).Assembly;
            foreach (var type in assembly.GetExportedTypes())
                Assert.That(type.Namespace, Is.EqualTo(assembly.GetName().Name), type.FullName);
        }

        [Test]
        public void Manager_UsesEditorImplementation()
        {
            Assert.That(FHybridCLR.Manager, Is.TypeOf<HybridCLREditorManager>());
        }

        [Test]
        public void HybridCLRBuilderSettings_HaveProjectSettingsProvider()
        {
            var settings = UnityEngine.ScriptableObject.CreateInstance<HybridCLRBuilderSettings>();
            try
            {
                Assert.That(settings.enterType, Is.EqualTo("HotUpdate"));
                Assert.That(settings.enterMethod, Is.EqualTo("Enter"));

                var provider = typeof(HybridCLRBuilderProvider);
                Assert.That(typeof(ProjectSettingsProvider<HybridCLRBuilderSettings>).IsAssignableFrom(provider), Is.True);
                Assert.That(provider.GetField("SettingsPath", System.Reflection.BindingFlags.NonPublic |
                    System.Reflection.BindingFlags.Static).GetRawConstantValue(),
                    Is.EqualTo("Project/EasyFramework Tools/HybridCLRBuilder"));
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
            var config = new HybridCLRLoadConfig
            {
                enterType = entryType,
                enterMethod = nameof(HybridCLRFixtureEntry.Enter),
            };
            HybridCLRFixtureEntry.Calls = 0;

            Assert.That(HybridCLRHelper.Enter(typeof(HybridCLRFixtureEntry).Assembly,
                config.enterType, config.enterMethod), Is.True);
            Assert.That(HybridCLRFixtureEntry.Calls, Is.EqualTo(1));
        }

    }

    public static class HybridCLRFixtureEntry
    {
        public static int Calls;
        public static void Enter() => Calls++;
    }
}
#endif
