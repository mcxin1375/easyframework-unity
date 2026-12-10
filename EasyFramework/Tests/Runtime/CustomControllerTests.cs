using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace EasyFramework.Tests
{
    public class CustomControllerTests
    {
        private ControllerManager _manager;
        private object _previousManager;
        private FieldInfo _instanceField;
        private readonly List<CustomController> _controllers = new();

        [SetUp]
        public void Setup()
        {
            var type = typeof(F).Assembly.GetType("EasyFramework.ControllerManager");
            _instanceField = typeof(Singleton<>).MakeGenericType(type)
                .GetField("_instance", BindingFlags.NonPublic | BindingFlags.Static);
            _previousManager = _instanceField.GetValue(null);
            _manager = (ControllerManager)Activator.CreateInstance(type);
            _instanceField.SetValue(null, _manager);
        }

        [TearDown]
        public void Cleanup()
        {
            try
            {
                foreach (var controller in _controllers)
                {
                    controller.EnterAction = controller.ExitAction = controller.UpdateAction = controller.LateAction = controller.DestroyAction = null;
                    controller.ParametersAction = null;
                }
                for (int i = _controllers.Count - 1; i >= 0; i--)
                    _manager.Destroy(_controllers[i]);
            }
            finally
            {
                _controllers.Clear();
                _instanceField.SetValue(null, _previousManager);
            }
        }

        [Test]
        public void DirectInterfaceImplementation_SupportsParametersRefreshExitAndReplacement()
        {
            var first = Track(_manager.EnterAsync<CustomController, int>(7).GetAwaiter().GetResult());
            var refreshed = _manager.EnterAsync<CustomController, int>(19).GetAwaiter().GetResult();
            Assert.That(refreshed, Is.SameAs(first));
            Assert.That(first.ValueAtEnter, Is.EqualTo(19));
            Assert.That(first.Creates, Is.EqualTo(1));
            Assert.That(first.Enters, Is.EqualTo(2));
            Assert.That(first.Afters, Is.EqualTo(2));
            Assert.That(first.Adds, Is.EqualTo(1));
            Assert.That(first.EnteredBeforeAwait, Is.True);
            Assert.That(first.ActiveBeforeAwait, Is.True);

            _manager.EnterAsync<CustomController>().GetAwaiter().GetResult();
            Assert.That(first.ValueAtEnter, Is.EqualTo(-1));
            Assert.That(first.Defaults, Is.EqualTo(1));
            _manager.ExitAsync(first).GetAwaiter().GetResult();
            _manager.ExitAsync<CustomController>().GetAwaiter().GetResult();
            Assert.That(first.Removes, Is.EqualTo(1));
            Assert.That(first.Exits, Is.EqualTo(1));
            Assert.That(first.IsEnter, Is.False);
            Assert.That(_manager.GetController<CustomController>(), Is.SameAs(first));

            _manager.Destroy(first);
            _controllers.Remove(first);
            Assert.That(first.Destroys, Is.EqualTo(1));
            Assert.That(_manager.GetController<CustomController>(), Is.Null);
            var replacement = Track(_manager.EnterAsync<CustomController>().GetAwaiter().GetResult());
            Assert.That(replacement, Is.Not.SameAs(first));
        }

        [Test]
        public void InstanceExtensions_EnterAndExitAnExternalInterfaceImplementation()
        {
            var controller = Track(new MultiParameterCustomController());
            Assert.That(controller.EnterAsync().GetAwaiter().GetResult(), Is.SameAs(controller));
            Assert.That(controller.ValueAtEnter, Is.EqualTo(-1));
            Assert.That(controller.EnterAsync(7).GetAwaiter().GetResult(), Is.SameAs(controller));
            Assert.That(controller.ValueAtEnter, Is.EqualTo(7));
            Assert.That(controller.EnterAsync(8, "room").GetAwaiter().GetResult(), Is.SameAs(controller));
            Assert.That(controller.T1, Is.EqualTo(8));
            Assert.That(controller.T2, Is.EqualTo("room"));
            Assert.That(controller.EnterAsync(9, "match", true).GetAwaiter().GetResult(), Is.SameAs(controller));
            Assert.That(controller.ValueAtEnter, Is.EqualTo(9));
            Assert.That(controller.T2, Is.EqualTo("match"));
            Assert.That(controller.T3, Is.True);

            Assert.That(controller.Enters, Is.EqualTo(4));
            Assert.That(controller.Creates, Is.Zero);
            Assert.That(controller.IsEnter, Is.True);
            Assert.That(controller.IsActive, Is.True);
            Assert.That(_manager.GetController<MultiParameterCustomController>(), Is.Null);
            Assert.That(_manager.HasEnter<MultiParameterCustomController>(), Is.False);
            Assert.That(_manager.HasActive<MultiParameterCustomController>(), Is.False);

            controller.ExitAsync().GetAwaiter().GetResult();
            Assert.That(controller.IsEnter, Is.False);
            Assert.That(controller.Exits, Is.EqualTo(1));
            Assert.That(_manager.EnterList, Is.Empty);
        }

        [Test]
        public void InstanceParameterSetters_RunBeforeEnterForAllArities()
        {
            var controller = Track(new MultiParameterCustomController());
            AnotherController nested = null;
            int calls = 0;
            controller.ParametersAction = () =>
            {
                var result = _manager.EnterAsync<AnotherController>().GetAwaiter().GetResult();
                if (nested == null) nested = Track(result);
                calls++;
            };

            controller.EnterAsync().GetAwaiter().GetResult();
            controller.EnterAsync(1).GetAwaiter().GetResult();
            controller.EnterAsync(2, "room").GetAwaiter().GetResult();
            controller.EnterAsync(3, "match", true).GetAwaiter().GetResult();

            Assert.That(calls, Is.EqualTo(4));
            Assert.That(nested.Enters, Is.EqualTo(4));
            Assert.That(controller.Enters, Is.EqualTo(4));
            Assert.That(controller.ValueAtEnter, Is.EqualTo(3));
            Assert.That(controller.T2, Is.EqualTo("match"));
            Assert.That(controller.T3, Is.True);
        }

        [Test]
        public void ManagerInstanceOverloads_UseTheProvidedObjectWithoutReplacingTheGenericInstance()
        {
            Assert.That(Capture(() => _manager.EnterAsync<MultiParameterCustomController>(null)),
                Is.TypeOf<ArgumentNullException>());
            var external = Track(new MultiParameterCustomController());
            Assert.That(_manager.EnterAsync(external).GetAwaiter().GetResult(), Is.SameAs(external));
            Assert.That(_manager.EnterAsync<MultiParameterCustomController, int>(external, 7)
                .GetAwaiter().GetResult(), Is.SameAs(external));
            Assert.That(external.ValueAtEnter, Is.EqualTo(7));
            Assert.That(_manager.EnterAsync<MultiParameterCustomController, int, string>(external, 8, "room")
                .GetAwaiter().GetResult(), Is.SameAs(external));
            Assert.That(external.T2, Is.EqualTo("room"));
            Assert.That(_manager.EnterAsync<MultiParameterCustomController, int, string, bool>(external, 9, "match", true)
                .GetAwaiter().GetResult(), Is.SameAs(external));
            Assert.That(external.ValueAtEnter, Is.EqualTo(9));
            Assert.That(external.T2, Is.EqualTo("match"));
            Assert.That(external.T3, Is.True);
            Assert.That(_manager.GetController<MultiParameterCustomController>(), Is.Null);
            Assert.That(_manager.HasEnter<MultiParameterCustomController>(), Is.False);
            Assert.That(_manager.HasActive<MultiParameterCustomController>(), Is.False);
            Assert.That(external.Creates, Is.Zero);

            var cached = Track(_manager.EnterAsync<MultiParameterCustomController, int>(100).GetAwaiter().GetResult());
            Assert.That(cached, Is.Not.SameAs(external));
            Assert.That(cached.Creates, Is.EqualTo(1));
            Assert.That(_manager.GetController<MultiParameterCustomController>(), Is.SameAs(cached));
            Assert.That(_manager.HasEnter<MultiParameterCustomController>(), Is.True);
            Assert.That(_manager.HasActive<MultiParameterCustomController>(), Is.True);

            external.EnterAsync(99).GetAwaiter().GetResult();
            Assert.That(_manager.HasEnter<MultiParameterCustomController>(), Is.True);
            Assert.That(_manager.HasActive<MultiParameterCustomController>(), Is.False);
            Assert.That(external.IsActive, Is.True);
            _manager.ExitAsync<MultiParameterCustomController>().GetAwaiter().GetResult();
            Assert.That(_manager.HasEnter<MultiParameterCustomController>(), Is.False);
            Assert.That(_manager.HasActive<MultiParameterCustomController>(), Is.False);
            Assert.That(external.IsEnter, Is.True);
            Assert.That(cached.Exits, Is.EqualTo(1));
            external.ExitAsync().GetAwaiter().GetResult();
            Assert.That(external.Exits, Is.EqualTo(1));
        }

        [Test]
        public void InstanceEntry_SupportsInterfaceReferencesAndTypesWithoutDefaultConstructors()
        {
            var controller = Track(new ConstructorController(42));
            IController instance = controller;

            Assert.That(instance.EnterAsync().GetAwaiter().GetResult(), Is.SameAs(controller));
            Assert.That(controller.ValueAtEnter, Is.EqualTo(-1));
            Assert.That(controller.EnterAsync(17).GetAwaiter().GetResult(), Is.SameAs(controller));
            Assert.That(controller.ValueAtEnter, Is.EqualTo(17));
            Assert.That(controller.Creates, Is.Zero);
            Assert.That(_manager.GetController<ConstructorController>(), Is.Null);
            instance.ExitAsync().GetAwaiter().GetResult();
            Assert.That(controller.IsEnter, Is.False);
        }

        [Test]
        public void DestroyExternalInstance_DoesNotRemoveTheCachedInstanceOfTheSameType()
        {
            var cached = Track(_manager.EnterAsync<CustomController>().GetAwaiter().GetResult());
            var external = new CustomController();
            external.EnterAsync(7).GetAwaiter().GetResult();

            _manager.Destroy(external);

            Assert.That(external.Destroys, Is.EqualTo(1));
            Assert.That(external.IsEnter, Is.False);
            Assert.That(_manager.GetController<CustomController>(), Is.SameAs(cached));
            Assert.That(_manager.HasEnter<CustomController>(), Is.True);
        }

        [UnityTest]
        public IEnumerator PendingEnter_RejectsConflictingOperationsWithoutMutatingParameters()
        {
            var controller = Track(_manager.EnterAsync<CustomController, int>(3).GetAwaiter().GetResult());
            controller.EnterGate = new TaskCompletionSource<bool>();
            var pending = _manager.EnterAsync<CustomController, int>(8);
            var errors = new[]
            {
                Capture(() => _manager.EnterAsync<CustomController, int>(99).GetAwaiter().GetResult()),
                Capture(() => _manager.ExitAsync(controller).GetAwaiter().GetResult())
            };
            int valueWhilePending = controller.T1;
            controller.EnterGate.SetResult(true);
            for (int frame = 0; frame < 120 && !pending.GetAwaiter().IsCompleted; frame++) yield return null;
            Assert.That(pending.GetAwaiter().IsCompleted, Is.True);
            pending.GetAwaiter().GetResult();
            controller.EnterGate = null;

            foreach (var error in errors) Assert.That(error, Is.TypeOf<InvalidOperationException>());
            Assert.That(valueWhilePending, Is.EqualTo(8));
            Assert.That(controller.T1, Is.EqualTo(8));
            Assert.That(controller.Adds, Is.EqualTo(1));
        }

        [Test]
        public void CallbackFailures_PreserveManagerMembershipAndReleaseTheOperationGuard()
        {
            var controller = Track(_manager.EnterAsync<CustomController>().GetAwaiter().GetResult());
            var enterError = new InvalidOperationException("Custom enter failed.");
            controller.EnterAction = () => throw enterError;
            Assert.That(Capture(() => _manager.EnterAsync<CustomController>().GetAwaiter().GetResult()),
                Is.SameAs(enterError));
            Assert.That(controller.IsEnter, Is.True);
            Assert.That(controller.Exits, Is.Zero);
            controller.EnterAction = null;
            _manager.EnterAsync<CustomController>().GetAwaiter().GetResult();

            var exitError = new InvalidOperationException("Custom exit failed.");
            controller.ExitAction = () => throw exitError;
            Assert.That(Capture(() => _manager.ExitAsync(controller).GetAwaiter().GetResult()),
                Is.SameAs(exitError));
            Assert.That(controller.IsEnter, Is.False);
            controller.ExitAction = null;
            _manager.EnterAsync<CustomController, int>(42).GetAwaiter().GetResult();
            Assert.That(controller.ValueAtEnter, Is.EqualTo(42));
            Assert.That(controller.Adds, Is.EqualTo(2));
        }

        [Test]
        public void ExitAll_RejectsNestedOperationsOfADirectInterfaceImplementation()
        {
            var first = Track(_manager.EnterAsync<CustomController>().GetAwaiter().GetResult());
            var second = Track(_manager.EnterAsync<AnotherController>().GetAwaiter().GetResult());
            Exception exitError = null, enterError = null;
            second.ExitAction = () =>
            {
                exitError = Capture(() => _manager.ExitAsync(first).GetAwaiter().GetResult());
                enterError = Capture(() => _manager.EnterAsync<CustomController, int>(21).GetAwaiter().GetResult());
            };

            _manager.ExitAllAsync().GetAwaiter().GetResult();

            Assert.That(exitError, Is.TypeOf<InvalidOperationException>());
            Assert.That(enterError, Is.TypeOf<InvalidOperationException>());
            Assert.That(first.IsEnter, Is.False);
            Assert.That(first.ValueAtEnter, Is.EqualTo(-1));
            Assert.That(first.Exits, Is.EqualTo(1));
            Assert.That(_manager.EnterList, Is.Empty);
        }

        [Test]
        public void FrameSnapshot_DoesNotDispatchLateUpdateToARefreshedRegistration()
        {
            var controller = Track(_manager.EnterAsync<CustomController>().GetAwaiter().GetResult());
            controller.UpdateAction = () =>
            {
                controller.UpdateAction = null;
                _manager.EnterAsync<CustomController, int>(17).GetAwaiter().GetResult();
            };
            var tick = (IFrameworkTick)_manager;

            tick.OnUpdate();
            tick.OnLateUpdate();

            Assert.That(controller.Updates, Is.EqualTo(1));
            Assert.That(controller.Lates, Is.Zero);
            tick.OnUpdate();
            tick.OnLateUpdate();
            Assert.That(controller.Updates, Is.EqualTo(2));
            Assert.That(controller.Lates, Is.EqualTo(1));
        }

        [Test]
        [TestCase(false)]
        [TestCase(true)]
        public void FrameCallbackFailure_DoesNotSkipTheNextController(bool late)
        {
            var first = Track(_manager.EnterAsync<CustomController>().GetAwaiter().GetResult());
            var second = Track(_manager.EnterAsync<AnotherController>().GetAwaiter().GetResult());
            var tick = (IFrameworkTick)_manager;
            tick.OnUpdate();
            second.Updates = 0;
            var failure = new InvalidOperationException("Frame callback failed.");
            if (late) first.LateAction = () => throw failure;
            else first.UpdateAction = () => throw failure;
            var debugger = new RecordingDebugger();
            var previousDebugger = FDebug.Debugger;
            FDebug.Debugger = debugger;
            try
            {
                var escaped = Capture(() =>
                {
                    if (late) tick.OnLateUpdate();
                    else tick.OnUpdate();
                });

                Assert.That(late ? second.Lates : second.Updates, Is.EqualTo(1),
                    "A callback failure must not prevent a later Controller from receiving its frame callback.");
                Assert.That(escaped, Is.Null);
                Assert.That(debugger.LastException, Is.SameAs(failure));
            }
            finally
            {
                first.UpdateAction = first.LateAction = null;
                FDebug.Debugger = previousDebugger;
            }
        }

        [Test]
        public void FrameCallbacks_AreSentToAllEnteredCustomControllers()
        {
            var first = Track(_manager.EnterAsync<CustomController>().GetAwaiter().GetResult());
            var second = Track(_manager.EnterAsync<AnotherController>().GetAwaiter().GetResult());
            var tick = (IFrameworkTick)_manager;

            tick.OnUpdate();
            tick.OnLateUpdate();

            Assert.That(first.IsActive, Is.False);
            Assert.That(second.IsActive, Is.True);
            Assert.That(first.Updates, Is.EqualTo(1));
            Assert.That(first.Lates, Is.EqualTo(1));
            Assert.That(second.Updates, Is.EqualTo(1));
            Assert.That(second.Lates, Is.EqualTo(1));
        }

        [Test]
        public void DestroyCallback_CanStartOtherLifecycleOperations()
        {
            var controller = Track(_manager.EnterAsync<CustomController>().GetAwaiter().GetResult());
            Exception entering = null, exiting = null;
            controller.DestroyAction = () =>
            {
                entering = Capture(() => _manager.EnterAsync<AnotherController>().GetAwaiter().GetResult());
                exiting = Capture(() => _manager.ExitAsync<AnotherController>().GetAwaiter().GetResult());
            };

            _manager.Destroy(controller);
            _controllers.Remove(controller);

            Assert.That(entering, Is.Null);
            Assert.That(exiting, Is.Null);
            Assert.That(controller.Exits, Is.Zero);
            Assert.That(controller.Destroys, Is.EqualTo(1));
            Assert.That(_manager.GetController<CustomController>(), Is.Null);
            var other = _manager.GetController<AnotherController>();
            Assert.That(other, Is.Not.Null);
            Track(other);
            Assert.That(other.Enters, Is.EqualTo(1));
            Assert.That(other.Exits, Is.EqualTo(1));
        }

        private T Track<T>(T controller) where T : CustomController
        {
            _controllers.Add(controller);
            return controller;
        }

        private static Exception Capture(Action action)
        {
            try { action(); }
            catch (Exception error) { return error; }
            return null;
        }

        public class CustomController : IController, ITParams<int>
        {
            private int _value;
            private bool _listenersStarted;
            public ref readonly int T1 => ref _value;
            public bool IsEnter => ControllerManager.Instance.HasEnter(this);
            public bool IsActive => ControllerManager.Instance.HasActive(this);
            public int Creates, Defaults, Adds, Enters, Afters, Removes, Exits, Destroys, Updates, Lates;
            public int ValueAtEnter;
            public bool EnteredBeforeAwait, ActiveBeforeAwait;
            public Action EnterAction, ExitAction, UpdateAction, LateAction, DestroyAction, ParametersAction;
            public TaskCompletionSource<bool> EnterGate;

            public void SetParams(in int value) { _value = value; ParametersAction?.Invoke(); }
            public void SetParamsDefault() { Defaults++; _value = -1; ParametersAction?.Invoke(); }
            public void SetParams(object[] values) => throw new NotSupportedException();
            public void OnCreate() { Creates++; }
            public async ETask OnEnterAsync()
            {
                if (!_listenersStarted)
                {
                    _listenersStarted = true;
                    Adds++;
                }
                Enters++;
                ValueAtEnter = _value;
                EnteredBeforeAwait = IsEnter;
                ActiveBeforeAwait = IsActive;
                EnterAction?.Invoke();
                if (EnterGate != null) await EnterGate.Task;
                Afters++;
            }
            public ETask OnExitAsync()
            {
                if (_listenersStarted)
                {
                    _listenersStarted = false;
                    Removes++;
                }
                Exits++;
                ExitAction?.Invoke();
                return ETask.CompletedTask;
            }
            public void OnSetActive(bool active) { }
            public void OnUpdate() { Updates++; UpdateAction?.Invoke(); }
            public void OnLateUpdate() { Lates++; LateAction?.Invoke(); }
            public void OnDestroy() { Destroys++; DestroyAction?.Invoke(); }
        }

        public sealed class AnotherController : CustomController { }

        public sealed class ConstructorController : CustomController
        {
            public ConstructorController(int value) => SetParams(in value);
        }

        public sealed class MultiParameterCustomController : CustomController,
            ITParams<int, string>, ITParams<int, string, bool>
        {
            private string _text;
            private bool _enabled;
            public ref readonly string T2 => ref _text;
            public ref readonly bool T3 => ref _enabled;
            public void SetParams(in int value, in string text) { SetParams(in value); _text = text; }
            public void SetParams(in int value, in string text, in bool enabled)
            { SetParams(in value); _text = text; _enabled = enabled; }
        }

        private sealed class RecordingDebugger : IDebugger
        {
            public Exception LastException;
            public void Log(string message) { }
            public void LogWarning(string message) { }
            public void LogError(string message) { }
            public void LogException(Exception exception) { LastException = exception; }
        }
    }
}
