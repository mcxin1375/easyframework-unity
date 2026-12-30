using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;

namespace EasyFramework.Tests
{
    public class InputManagerTests
    {
        [Test]
        public void Subscriptions_StartOnceAndStopAtLastRemoval()
        {
            var manager = new InputManager();
            Action<EInputType, int, Vector2> listener = (_, _, _) => { };
            try
            {
                Assert.That(manager.Provider, Is.Null);
                manager.OnInputEvent += listener;
                var provider = manager.Provider;
                Assert.That(provider, Is.Not.Null);
#if ENABLE_LEGACY_INPUT_MANAGER
                Assert.That(provider, Is.TypeOf<LegacyInputProvider>());
#else
                Assert.That(provider.GetType().Name, Is.EqualTo("InputSystemProvider"));
#endif
                manager.OnInputEvent += listener;
                manager.OnInputEvent -= listener;
                Assert.That(manager.Provider, Is.SameAs(provider));
                manager.OnInputEvent -= listener;
                Assert.That(manager.Provider, Is.Null);
                manager.OnInputEvent += listener;
                Assert.That(manager.Provider, Is.Not.SameAs(provider));
            }
            finally { ((IFrameworkTick)manager).OnDestroy(); }
            Assert.That(manager.Provider, Is.Null);
        }

        [Test]
        public void DefaultUIRoot_UsesOnlyTheSelectedInputModule()
        {
            var system = F.WindowManager.EventSystem;
            var modules = system.GetComponents<BaseInputModule>().Where(x => x.enabled).ToArray();
            Assert.That(modules, Has.Length.EqualTo(1));
#if ENABLE_LEGACY_INPUT_MANAGER
            Assert.That(modules[0], Is.TypeOf<StandaloneInputModule>());
#else
            Assert.That(modules[0].GetType().Name, Is.EqualTo("InputSystemUIInputModule"));
            UIRootBehaviour.PrepareInputModule(system);
            Assert.That(system.GetComponents<BaseInputModule>().Single(x => x.enabled), Is.SameAs(modules[0]));
#endif
        }
    }
}
