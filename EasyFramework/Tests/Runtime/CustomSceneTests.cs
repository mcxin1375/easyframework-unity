using System;
using System.Reflection;
using NUnit.Framework;

namespace EasyFramework.Tests
{
    public class CustomSceneTests
    {
        private SceneManager _manager;
        private FieldInfo _instanceField;
        private object _previousManager;

        [SetUp]
        public void Setup()
        {
            _instanceField = typeof(Singleton<SceneManager>).GetField("_instance", BindingFlags.NonPublic | BindingFlags.Static);
            _previousManager = _instanceField.GetValue(null);
            _manager = new SceneManager();
            _instanceField.SetValue(null, _manager);
        }

        [TearDown]
        public void Cleanup() => _instanceField.SetValue(null, _previousManager);

        [Test]
        public void DirectImplementation_UsesManagerCacheAndAllStronglyTypedParameterOverloads()
        {
            Assert.That(_manager.GetScene<CustomScene>(), Is.Null);
            var scene = _manager.EnterAsync<CustomScene, int>(7).GetAwaiter().GetResult();
            Assert.That(scene.Value, Is.EqualTo("7"));
            Assert.That(_manager.EnterAsync<CustomScene, int, string>(8, "room").GetAwaiter().GetResult(), Is.SameAs(scene));
            Assert.That(scene.Value, Is.EqualTo("8:room"));
            _manager.EnterAsync<CustomScene, int, string, bool>(9, "match", true).GetAwaiter().GetResult();
            Assert.That(scene.Value, Is.EqualTo("9:match:True"));
            _manager.EnterAsync<CustomScene>().GetAwaiter().GetResult();
            Assert.That(scene.Value, Is.EqualTo("default"));
            Assert.That(scene.Creates, Is.EqualTo(1));
            Assert.That(scene.Enters, Is.EqualTo(4));
            Assert.That(scene.IsActive, Is.True);
            _manager.ExitAsync<CustomScene>().GetAwaiter().GetResult();
            Assert.That(scene.Exits, Is.EqualTo(1));
            Assert.That(_manager.GetScene<CustomScene>(), Is.SameAs(scene));
        }

        [Test]
        public void DirectImplementation_ReceivesFrameCallbacksAndCanChooseItsOwnPolicy()
        {
            var first = _manager.EnterAsync<CustomScene>().GetAwaiter().GetResult();
            var second = _manager.EnterAsync<AnotherScene>().GetAwaiter().GetResult();
            var tick = (IFrameworkTick)_manager;
            tick.OnUpdate();
            tick.OnLateUpdate();
            Assert.That(first.IsActive, Is.False);
            Assert.That(first.Updates, Is.EqualTo(1));
            Assert.That(first.Lates, Is.EqualTo(1));
            Assert.That(second.Updates, Is.EqualTo(1));
            Assert.That(second.Lates, Is.EqualTo(1));
        }

        public class CustomScene : IScene, ITParams<int>, ITParams<int, string>, ITParams<int, string, bool>
        {
            private int _number;
            private string _text;
            private bool _enabled;
            public ref readonly int T1 => ref _number;
            public ref readonly string T2 => ref _text;
            public ref readonly bool T3 => ref _enabled;
            public string Value;
            public int Creates, Enters, Exits, Updates, Lates;
            public bool IsEnter => SceneManager.Instance.HasEnter(this);
            public bool IsActive => SceneManager.Instance.HasActive(this);
            public void SetParamsDefault() => Value = "default";
            public void SetParams(object[] values) => throw new NotSupportedException();
            public void SetParams(in int value) { _number = value; Value = value.ToString(); }
            public void SetParams(in int number, in string text) { _number = number; _text = text; Value = $"{number}:{text}"; }
            public void SetParams(in int number, in string text, in bool enabled)
            { _number = number; _text = text; _enabled = enabled; Value = $"{number}:{text}:{enabled}"; }
            public void OnCreate() => Creates++;
            public ETask OnEnterAsync() { Enters++; return ETask.CompletedTask; }
            public ETask OnExitAsync() { Exits++; return ETask.CompletedTask; }
            public void OnSetActive(bool active) { }
            public void OnUpdate() => Updates++;
            public void OnLateUpdate() => Lates++;
            public void OnDestroy() { }
        }

        public sealed class AnotherScene : CustomScene { }
    }
}
