using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace EasyFramework.Tests
{
    public class WindowManagerParameterTests
    {
        private IWindowManager _manager;
        private IDebugger _previousDebugger;
        private RecordingDebugger _debugger;

        [SetUp]
        public void SetUp()
        {
            _previousDebugger = FDebug.Debugger;
            FDebug.Debugger = _debugger = new RecordingDebugger();
            _manager = F.WindowManager;
            var existing = _manager.GetWindow<ProbeWindow>();
            if (existing != null) _manager.Destroy(existing);
            ProbeWindow.WaitForGate = false;
            ProbeWindow.ConfiguredLayer = UILayer.HUD;
            ObjectPool<TParamsObject>.Shared.Clear();
            ObjectPool<TParamsObject<OpenArgs>>.Shared.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            var window = _manager.GetWindow<ProbeWindow>();
            if (window != null)
            {
                window.ThrowOnSet = false;
                if (window.IsLoading) window.Gate.TrySetResult();
                _manager.Destroy(window);
            }
            ProbeWindow.WaitForGate = false;
            ProbeWindow.ConfiguredLayer = UILayer.HUD;
            FDebug.Debugger = _previousDebugger;
        }

        [Test]
        public void OpenInterfaces_UseByValueArgumentsAndConsistentGenericNames()
        {
            int overloads = 0;
            foreach (var method in typeof(IWindowManager).GetMethods())
            {
                if (method.Name != nameof(IWindowManager.Open) && method.Name != nameof(IWindowManager.OpenAsync)) continue;
                if (!method.IsGenericMethodDefinition) continue;
                var types = method.GetGenericArguments();
                if (types.Length == 1) continue;
                overloads++;
                for (int i = 1; i < types.Length; i++) Assert.That(types[i].Name, Is.EqualTo($"T{i}"));
                foreach (var parameter in method.GetParameters()) Assert.That(parameter.ParameterType.IsByRef, Is.False);
            }
            Assert.That(overloads, Is.EqualTo(6));
        }

        [Test]
        public void AsyncOpenOverloads_LogOncePerCall()
        {
            _debugger.Messages.Clear();
            _manager.Open<ProbeWindow>();
            Assert.That(_debugger.Messages.FindAll(message => message.StartsWith("F.UISystem.OpenAsync(")), Is.Empty);

            var value = new OpenArgs { Number = 7 };
            _manager.OpenAsync<ProbeWindow>().GetAwaiter().GetResult();
            _manager.OpenAsync<ProbeWindow, OpenArgs>(value).GetAwaiter().GetResult();
            _manager.OpenAsync<ProbeWindow, OpenArgs, string>(value, "room").GetAwaiter().GetResult();
            _manager.OpenAsync<ProbeWindow, OpenArgs, string, bool>(value, "room", true).GetAwaiter().GetResult();
            _manager.OpenAsync(typeof(ProbeWindow), null).GetAwaiter().GetResult();

            var logs = _debugger.Messages.FindAll(message => message.StartsWith("F.UISystem.OpenAsync("));
            Assert.That(logs, Is.EqualTo(new[]
            {
                "F.UISystem.OpenAsync(type: ProbeWindow), uiLayer: HUD",
                "F.UISystem.OpenAsync(type: ProbeWindow), uiLayer: HUD",
                "F.UISystem.OpenAsync(type: ProbeWindow), uiLayer: HUD",
                "F.UISystem.OpenAsync(type: ProbeWindow), uiLayer: HUD",
                "F.UISystem.OpenAsync(type: ProbeWindow), uiLayer: HUD"
            }));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void TypedOpen_AppliesOneTwoAndThreeParametersAtOpen(bool asynchronous)
        {
            var first = new OpenArgs { Number = 1 };
            var second = new OpenArgs { Number = 2 };
            var third = new OpenArgs { Number = 3 };
            var window = asynchronous
                ? _manager.OpenAsync<ProbeWindow, OpenArgs>(first).GetAwaiter().GetResult()
                : _manager.Open<ProbeWindow, OpenArgs>(first);

            Assert.That(window.ValueAtLoad, Is.EqualTo(asynchronous ? 0 : 1));
            Assert.That(window.ValueAtOpen, Is.EqualTo(1));
            Assert.That(window.Events, Is.EqualTo(asynchronous
                ? new[] { "load", "set1", "open" }
                : new[] { "set1", "load", "open" }));

            var secondWindow = asynchronous
                ? _manager.OpenAsync<ProbeWindow, OpenArgs, string>(second, "second").GetAwaiter().GetResult()
                : _manager.Open<ProbeWindow, OpenArgs, string>(second, "second");
            Assert.That(secondWindow, Is.SameAs(window));
            Assert.That(window.ValueAtOpen, Is.EqualTo(2));
            Assert.That(window.TextAtOpen, Is.EqualTo("second"));

            var thirdWindow = asynchronous
                ? _manager.OpenAsync<ProbeWindow, OpenArgs, string, bool>(third, "third", true).GetAwaiter().GetResult()
                : _manager.Open<ProbeWindow, OpenArgs, string, bool>(third, "third", true);

            Assert.That(thirdWindow, Is.SameAs(window));
            Assert.That(window.ValueAtOpen, Is.EqualTo(3));
            Assert.That(window.TextAtOpen, Is.EqualTo("third"));
            Assert.That(window.EnabledAtOpen, Is.True);
            Assert.That(window.Events, Is.EqualTo(asynchronous
                ? new[] { "load", "set1", "open", "set2", "open", "set3", "open" }
                : new[] { "set1", "load", "open", "set2", "open", "set3", "open" }));
        }

        [Test]
        public void LoadingOpen_RejectsOtherRequestsWithoutApplyingTheirParameters()
        {
            ProbeWindow.WaitForGate = true;
            var reference = new MutableReference { Value = 1 };
            var original = new OpenArgs { Number = 11, Reference = reference };
            var opening = _manager.OpenAsync<ProbeWindow, OpenArgs>(original);
            var window = _manager.GetWindow<ProbeWindow>();
            var pool = ObjectPool<TParamsObject<OpenArgs>>.Shared;

            Assert.That(window.IsLoading, Is.True);
            Assert.That(window.ParameterSets, Is.Zero);
            Assert.That(pool.PooledCount, Is.Zero);
            original.Number = 99;
            reference.Value = 2;
            var rejected = new OpenArgs { Number = 23 };
            Assert.That(_manager.Open<ProbeWindow, OpenArgs>(rejected), Is.Null);
            Assert.That(_manager.OpenAsync<ProbeWindow, OpenArgs>(rejected).GetAwaiter().GetResult(), Is.Null);
            Assert.That(_manager.Open<ProbeWindow>(), Is.Null);
            Assert.That(_manager.Open(typeof(ProbeWindow), new object[] { rejected }), Is.Null);
            Assert.That(window.ParameterSets, Is.Zero);
            Assert.That(window.DefaultSets, Is.Zero);
            Assert.That(window.ArraySets, Is.Zero);
            Assert.That(pool.PooledCount, Is.EqualTo(1));
            Assert.That(ObjectPool<TParamsObject>.Shared.PooledCount, Is.EqualTo(1));

            window.Gate.SetResult();
            Assert.That(opening.GetAwaiter().GetResult(), Is.SameAs(window));
            Assert.That(window.ValueAtLoad, Is.Zero);
            Assert.That(window.ValueAtOpen, Is.EqualTo(11));
            Assert.That(window.ReferenceAtOpen, Is.SameAs(reference));
            Assert.That(window.ReferenceAtOpen.Value, Is.EqualTo(2));
            Assert.That(window.ParameterSets, Is.EqualTo(1));
            Assert.That(window.Events, Is.EqualTo(new[] { "load", "set1", "open" }));
            Assert.That(pool.PooledCount, Is.EqualTo(2));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void DefaultParameters_AreAppliedAtOpen(bool asynchronous)
        {
            ProbeWindow window;
            if (asynchronous)
            {
                ProbeWindow.WaitForGate = true;
                var opening = _manager.OpenAsync<ProbeWindow>();
                window = _manager.GetWindow<ProbeWindow>();
                Assert.That(window.DefaultSets, Is.Zero);
                Assert.That(ObjectPool<TParamsObject>.Shared.PooledCount, Is.Zero);
                window.Gate.SetResult();
                Assert.That(opening.GetAwaiter().GetResult(), Is.SameAs(window));
            }
            else window = _manager.Open<ProbeWindow>();

            Assert.That(window.ValueAtLoad, Is.EqualTo(asynchronous ? 0 : -1));
            Assert.That(window.ValueAtOpen, Is.EqualTo(-1));
            Assert.That(window.Events, Is.EqualTo(asynchronous
                ? new[] { "load", "default", "open" }
                : new[] { "default", "load", "open" }));
            Assert.That(ObjectPool<TParamsObject>.Shared.PooledCount, Is.EqualTo(1));
        }

        [Test]
        public void RuntimeTypeOpen_UsesArrayAtOpenAndKeepsNullDistinctFromDefault()
        {
            ProbeWindow.WaitForGate = true;
            var values = new object[] { new OpenArgs { Number = 5 } };
            var opening = _manager.OpenAsync(typeof(ProbeWindow), values);
            var window = _manager.GetWindow<ProbeWindow>();
            Assert.That(window.ArraySets, Is.Zero);
            Assert.That(ObjectPool<TParamsObject>.Shared.PooledCount, Is.Zero);
            values[0] = new OpenArgs { Number = 37 };

            window.Gate.SetResult();
            Assert.That(opening.GetAwaiter().GetResult(), Is.SameAs(window));
            Assert.That(window.ValueAtLoad, Is.Zero);
            Assert.That(window.ValueAtOpen, Is.EqualTo(37));
            Assert.That(window.Events, Is.EqualTo(new[] { "load", "array", "open" }));

            Assert.That(_manager.Open(typeof(ProbeWindow), null), Is.SameAs(window));
            Assert.That(window.ValueAtOpen, Is.EqualTo(-2));
            Assert.That(window.ArraySets, Is.EqualTo(2));
            Assert.That(window.DefaultSets, Is.Zero);
            Assert.That(ObjectPool<TParamsObject>.Shared.PooledCount, Is.EqualTo(1));
        }

        [Test]
        public void FailedLoad_ReturnsDefaultParametersWithoutApplyingThem()
        {
            ProbeWindow.WaitForGate = true;
            var opening = _manager.OpenAsync<ProbeWindow>();
            var window = _manager.GetWindow<ProbeWindow>();
            var failure = new InvalidOperationException("load failed");
            window.Gate.SetException(failure);

            Assert.That(opening.GetAwaiter().GetResult(), Is.Null);
            Assert.That(window.DefaultSets, Is.Zero);
            Assert.That(window.Opens, Is.Zero);
            Assert.That(_debugger.LastException, Is.SameAs(failure));
            Assert.That(ObjectPool<TParamsObject>.Shared.PooledCount, Is.EqualTo(1));
        }

        [Test]
        public void FailedLoad_ReturnsParametersWithoutApplyingThem()
        {
            ProbeWindow.WaitForGate = true;
            var value = new OpenArgs { Number = 7 };
            var opening = _manager.OpenAsync<ProbeWindow, OpenArgs>(value);
            var window = _manager.GetWindow<ProbeWindow>();
            var failure = new InvalidOperationException("load failed");
            window.Gate.SetException(failure);

            Assert.That(opening.GetAwaiter().GetResult(), Is.Null);
            Assert.That(window.ParameterSets, Is.Zero);
            Assert.That(window.Opens, Is.Zero);
            Assert.That(window.Destroys, Is.EqualTo(1));
            Assert.That(_manager.GetWindow<ProbeWindow>(), Is.Null);
            Assert.That(_debugger.LastException, Is.SameAs(failure));
            Assert.That(ObjectPool<TParamsObject<OpenArgs>>.Shared.PooledCount, Is.EqualTo(1));
        }

        [Test]
        public void SetterFailure_UsesOpenFailureCleanupAndReturnsParameters()
        {
            ProbeWindow.WaitForGate = true;
            var value = new OpenArgs { Number = 7 };
            var opening = _manager.OpenAsync<ProbeWindow, OpenArgs>(value);
            var window = _manager.GetWindow<ProbeWindow>();
            window.ThrowOnSet = true;
            window.Gate.SetResult();

            Assert.That(opening.GetAwaiter().GetResult(), Is.Null);
            Assert.That(window.ParameterSets, Is.EqualTo(1));
            Assert.That(window.Opens, Is.Zero);
            Assert.That(window.Destroys, Is.EqualTo(1));
            Assert.That(_manager.GetWindow<ProbeWindow>(), Is.Null);
            Assert.That(_debugger.LastException, Is.SameAs(window.ParameterFailure));
            Assert.That(ObjectPool<TParamsObject<OpenArgs>>.Shared.PooledCount, Is.EqualTo(1));
        }

        [Test]
        public void MissingLayer_ReturnsParametersWithoutApplyingThem()
        {
            ProbeWindow.ConfiguredLayer = (UILayer)(1 << 30);
            var value = new OpenArgs { Number = 7 };
            Assert.That(_manager.Open<ProbeWindow, OpenArgs>(value), Is.Null);
            var window = _manager.GetWindow<ProbeWindow>();
            Assert.That(window.ParameterSets, Is.Zero);
            Assert.That(window.Opens, Is.Zero);
            Assert.That(ObjectPool<TParamsObject<OpenArgs>>.Shared.PooledCount, Is.EqualTo(1));
        }

        public struct OpenArgs
        {
            public int Number;
            public MutableReference Reference;
        }

        public sealed class MutableReference { public int Value; }

        public sealed class ProbeWindow : IWindow, ITParams<OpenArgs>, ITParams<OpenArgs, string>, ITParams<OpenArgs, string, bool>
        {
            public static bool WaitForGate;
            public static UILayer ConfiguredLayer = UILayer.HUD;
            private OpenArgs _value;
            private string _text;
            private bool _enabled;
            private bool _loaded;
            public readonly List<string> Events = new();
            public readonly Exception ParameterFailure = new InvalidOperationException("parameter failed");
            public ETaskCompletionSource Gate;
            public int ParameterSets, DefaultSets, ArraySets, Opens, Destroys;
            public int ValueAtLoad, ValueAtOpen;
            public string TextAtOpen;
            public bool EnabledAtOpen, ThrowOnSet;
            public MutableReference ReferenceAtOpen;
            public bool Alive { get; private set; } = true;
            public bool KeepAlive => true;
            public bool IsLoading { get; private set; }
            public UILayer UILayer => ConfiguredLayer;
            public UILayerBehaviour LayerBehaviour { get; private set; }
            public GameObject WindowObject => null;
            public ref readonly OpenArgs T1 => ref _value;
            public ref readonly string T2 => ref _text;
            public ref readonly bool T3 => ref _enabled;

            public void SetParams(in OpenArgs value)
            {
                ParameterSets++;
                if (ThrowOnSet) throw ParameterFailure;
                _value = value;
                Events.Add("set1");
            }

            public void SetParams(in OpenArgs value, in string text)
            {
                ParameterSets++;
                if (ThrowOnSet) throw ParameterFailure;
                _value = value;
                _text = text;
                Events.Add("set2");
            }

            public void SetParams(in OpenArgs value, in string text, in bool enabled)
            {
                ParameterSets++;
                if (ThrowOnSet) throw ParameterFailure;
                _value = value;
                _text = text;
                _enabled = enabled;
                Events.Add("set3");
            }

            public void SetParamsDefault()
            {
                DefaultSets++;
                _value = new OpenArgs { Number = -1 };
                Events.Add("default");
            }

            public void SetParams(object[] values)
            {
                ArraySets++;
                _value = values == null ? new OpenArgs { Number = -2 } : (OpenArgs)values[0];
                Events.Add("array");
            }

            public void Create() { }
            public void Destroy() { Alive = false; Destroys++; }
            public void Open(UILayerBehaviour layer)
            {
                LayerBehaviour = layer;
                if (!_loaded) FinishLoad();
                Opens++;
                ValueAtOpen = _value.Number;
                TextAtOpen = _text;
                EnabledAtOpen = _enabled;
                ReferenceAtOpen = _value.Reference;
                Events.Add("open");
            }

            public ETask PreLoadAsync(UILayerBehaviour layer)
            {
                LayerBehaviour = layer;
                if (_loaded) return ETask.CompletedTask;
                if (!WaitForGate) { FinishLoad(); return ETask.CompletedTask; }
                Gate = new ETaskCompletionSource();
                IsLoading = true;
                return FinishLoadAsync();
            }

            private async ETask FinishLoadAsync()
            {
                try { await Gate.Task; FinishLoad(); }
                finally { IsLoading = false; }
            }

            private void FinishLoad() { _loaded = true; ValueAtLoad = _value.Number; Events.Add("load"); }
            public void Close() { }
            public void SetActive(bool enabled) { }
            public void Refresh() { }
            public void RefreshOrder(UILayerBehaviour layer, int orderInLayer, int orderIndex) { }
            public void Update() { }
        }

        private sealed class RecordingDebugger : IDebugger
        {
            public readonly List<string> Messages = new();
            public Exception LastException;
            public void Log(string message) => Messages.Add(message);
            public void LogWarning(string message) { }
            public void LogError(string message) { }
            public void LogException(Exception exception) => LastException = exception;
        }
    }
}
