using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace EasyFramework.Tests
{
    public class ControllerManagerTests
    {
        private ControllerManager _manager;
        private object _previousManager;
        private FieldInfo _instanceField;
        private IDebugger _previousDebugger;
        private readonly List<IController> _controllers = new();
        private readonly Dictionary<IController, Func<IController>> _queries = new();
        private readonly List<Action> _removeEventHandlers = new();
        private readonly Dictionary<FieldInfo, object> _previousControllerInstances = new();

        [SetUp]
        public void Setup()
        {
            _previousDebugger = FDebug.Debugger;
            FDebug.Debugger = new QuietDebugger();
            var type = typeof(F).Assembly.GetType("EasyFramework.ControllerManager");
            _instanceField = typeof(Singleton<>).MakeGenericType(type)
                .GetField("_instance", BindingFlags.NonPublic | BindingFlags.Static);
            _previousManager = _instanceField.GetValue(null);
            _manager = (ControllerManager)Activator.CreateInstance(type);
            _instanceField.SetValue(null, _manager);
            foreach (var controllerType in new[]
                { typeof(First), typeof(Second), typeof(ParameterController), typeof(TwoParameters),
                    typeof(ThreeParameters), typeof(ExplicitParameterController), typeof(CreationController) })
            {
                var cache = typeof(Controller<>).MakeGenericType(controllerType)
                    .GetField("_instance", BindingFlags.NonPublic | BindingFlags.Static);
                _previousControllerInstances.Add(cache, cache.GetValue(null));
                cache.SetValue(null, null);
            }
            CreationController.FailCreate = false;
            CreationController.Creations = 0;
            CreationController.CreateAction = null;
        }

        [TearDown]
        public void Cleanup()
        {
            foreach (var removeHandler in _removeEventHandlers) removeHandler();
            _removeEventHandlers.Clear();
            foreach (var controller in _controllers)
                if (controller is IProbe probe) probe.Reset();
            for (int i = _controllers.Count - 1; i >= 0; i--)
            {
                var controller = _controllers[i];
                if (!ReferenceEquals(_queries[controller](), controller)) continue;
                _manager.Destroy(controller);
            }
            _controllers.Clear();
            _queries.Clear();
            _instanceField.SetValue(null, _previousManager);
            foreach (var pair in _previousControllerInstances) pair.Key.SetValue(null, pair.Value);
            _previousControllerInstances.Clear();
            FDebug.Debugger = _previousDebugger;
        }

        [Test]
        public void FirstEnter_ControllerOwnsComponentsWhileManagerOrdersLifecycle()
        {
            var controller = Enter<First>();

            Assert.That(First.Instance, Is.SameAs(controller));
            Assert.That(_manager.GetController<First>(), Is.SameAs(controller));
            Assert.That(controller.Component.Controller, Is.SameAs(controller));
            Assert.That(controller.OwnerRegisteredAtCreate, Is.True);
            Assert.That(controller.EnteredAtEnter, Is.True);
            Assert.That(controller.ActiveAtEnter, Is.True);
            Assert.That(controller.Creates, Is.EqualTo(1));
            Assert.That(controller.Component.Creates, Is.EqualTo(1));
            Assert.That(controller.Adds, Is.EqualTo(1));
            Assert.That(controller.Component.Adds, Is.EqualTo(1));
            Before(controller, "controller.create", "component.create");
            Before(controller, "component.create", "controller.add");
            Before(controller, "controller.add", "component.add");
            Before(controller, "component.add", "controller.enter");
            Before(controller, "controller.enter", "component.enter");
            Before(controller, "component.enter", "controller.after");
            Before(controller, "controller.after", "component.after");
        }

        [Test]
        public void GenericStateQueries_TrackEnteredAndActiveTypesWithoutCreatingInstances()
        {
            Assert.That(_manager.GetController<First>(), Is.Null);
            Assert.That(_manager.HasEnter<First>(), Is.False);
            Assert.That(_manager.HasActive<First>(), Is.False);
            Assert.That(_manager.HasEnter(null), Is.False);
            Assert.That(_manager.HasActive(null), Is.False);
            Assert.That(_manager.GetController<First>(), Is.Null);

            var first = Track(First.Instance);
            Assert.That(_manager.HasEnter<First>(), Is.False);
            Assert.That(_manager.HasActive<First>(), Is.False);

            _manager.EnterAsync<First>(first).GetAwaiter().GetResult();
            var second = Enter<Second>();
            Assert.That(_manager.HasEnter<First>(), Is.True);
            Assert.That(_manager.HasActive<First>(), Is.False);
            Assert.That(_manager.HasEnter<Second>(), Is.True);
            Assert.That(_manager.HasActive<Second>(), Is.True);
            Assert.That(_manager.HasEnter(first), Is.True);
            Assert.That(_manager.HasActive(first), Is.False);
            Assert.That(_manager.HasEnter(second), Is.True);
            Assert.That(_manager.HasActive(second), Is.True);

            _manager.ExitAsync(second).GetAwaiter().GetResult();
            Assert.That(_manager.HasEnter<Second>(), Is.False);
            Assert.That(_manager.HasActive<Second>(), Is.False);
            Assert.That(_manager.HasActive<First>(), Is.True);

            _manager.ExitAsync(first).GetAwaiter().GetResult();
            Assert.That(_manager.HasEnter<First>(), Is.False);
            Assert.That(_manager.HasActive<First>(), Is.False);
            Assert.That(_manager.HasEnter(first), Is.False);
            Assert.That(_manager.HasActive(first), Is.False);
        }

        [Test]
        public void Reenter_UsesLatestParametersPromotesInstanceAndDoesNotRebindListeners()
        {
            var controller = Track(_manager.EnterAsync<ParameterController, int>(11).GetAwaiter().GetResult());
            var other = Enter<Second>();

            var reentered = _manager.EnterAsync<ParameterController, int>(23).GetAwaiter().GetResult();

            Assert.That(reentered, Is.SameAs(controller));
            Assert.That(controller.T1, Is.EqualTo(23));
            Assert.That(controller.ValueAtEnter, Is.EqualTo(23));
            Assert.That(controller.Enters, Is.EqualTo(2));
            Assert.That(controller.Afters, Is.EqualTo(2));
            Assert.That(controller.Component.Enters, Is.EqualTo(2));
            Assert.That(controller.Adds, Is.EqualTo(1));
            Assert.That(controller.Component.Adds, Is.EqualTo(1));
            Assert.That(controller.Exits, Is.Zero);
            Assert.That(_manager.EnterList, Is.EqualTo(new IController[] { other, controller }));
            Assert.That(_manager.TopController, Is.SameAs(controller));
            Assert.That(controller.Activations, Is.EqualTo(new[] { true, false, true }));
            Assert.That(other.Activations, Is.EqualTo(new[] { true, false }));
        }

        [Test]
        public void NoArgumentReenter_AppliesParameterDefaultsWithoutAnotherListenerBinding()
        {
            var controller = Track(_manager.EnterAsync<ParameterController, int>(41).GetAwaiter().GetResult());

            _manager.EnterAsync<ParameterController>().GetAwaiter().GetResult();

            Assert.That(controller.T1, Is.EqualTo(-1));
            Assert.That(controller.ValueAtEnter, Is.EqualTo(-1));
            Assert.That(controller.Defaults, Is.EqualTo(1));
            Assert.That(controller.Enters, Is.EqualTo(2));
            Assert.That(controller.Adds, Is.EqualTo(1));
        }

        [Test]
        public void GenericParameters_TwoAndThreeArgumentsReachEnterWithTheirTypesIntact()
        {
            var two = Track(_manager.EnterAsync<TwoParameters, int, string>(5, "room").GetAwaiter().GetResult());
            var three = Track(_manager.EnterAsync<ThreeParameters, int, string, bool>(8, "match", true)
                .GetAwaiter().GetResult());

            Assert.That(two.ValuesAtEnter, Is.EqualTo("5:room"));
            Assert.That(three.ValuesAtEnter, Is.EqualTo("8:match:True"));
            Assert.That(two.Enters, Is.EqualTo(1));
            Assert.That(three.Enters, Is.EqualTo(1));
        }

        [Test]
        public void InstanceEnter_ForwardsZeroToThreeParametersToTheSameManagedInstances()
        {
            var one = Track(ParameterController.Instance);
            var firstEntry = one.EnterAsync(13).GetAwaiter().GetResult();
            var refreshed = one.EnterAsync(29).GetAwaiter().GetResult();
            var two = Track(TwoParameters.Instance);
            var twoEntry = two.EnterAsync(5, "room").GetAwaiter().GetResult();
            var three = Track(ThreeParameters.Instance);
            var threeEntry = three.EnterAsync(8, "match", true).GetAwaiter().GetResult();

            Assert.That(firstEntry, Is.SameAs(one));
            Assert.That(refreshed, Is.SameAs(one));
            Assert.That(_manager.GetController<ParameterController>(), Is.SameAs(one));
            Assert.That(one.ValueAtEnter, Is.EqualTo(29));
            Assert.That(one.Enters, Is.EqualTo(2));
            Assert.That(one.Adds, Is.EqualTo(1));
            Assert.That(one.Component.Adds, Is.EqualTo(1));
            Assert.That(twoEntry, Is.SameAs(two));
            Assert.That(two.ValuesAtEnter, Is.EqualTo("5:room"));
            Assert.That(threeEntry, Is.SameAs(three));
            Assert.That(three.ValuesAtEnter, Is.EqualTo("8:match:True"));

            Assert.That(one.EnterAsync().GetAwaiter().GetResult(), Is.SameAs(one));
            Assert.That(one.ValueAtEnter, Is.EqualTo(-1));
            Assert.That(one.Defaults, Is.EqualTo(1));
            Assert.That(one.Adds, Is.EqualTo(1));
            one.ExitAsync().GetAwaiter().GetResult();
            Assert.That(one.Removes, Is.EqualTo(1));
            Assert.That(one.Component.Removes, Is.EqualTo(1));
        }

        [Test]
        public void InstanceEnter_RequiresMatchingParameterInterfaces()
        {
            var signatures = new[]
            {
                (valid: new[] { typeof(ParameterController), typeof(int) },
                    invalid: new[] { typeof(ParameterController), typeof(string) }),
                (valid: new[] { typeof(TwoParameters), typeof(int), typeof(string) },
                    invalid: new[] { typeof(TwoParameters), typeof(int), typeof(bool) }),
                (valid: new[] { typeof(ThreeParameters), typeof(int), typeof(string), typeof(bool) },
                    invalid: new[] { typeof(ThreeParameters), typeof(int), typeof(string), typeof(int) })
            };

            var methods = typeof(IControllerExtensions).GetMethods(BindingFlags.Public | BindingFlags.Static);
            foreach (var signature in signatures)
            {
                var method = Array.Find(methods, candidate => candidate.Name == "EnterAsync"
                    && candidate.GetGenericArguments().Length == signature.valid.Length);
                Assert.That(method, Is.Not.Null);
                Assert.DoesNotThrow(() => method.MakeGenericMethod(signature.valid));
                Assert.Throws<ArgumentException>(() => method.MakeGenericMethod(signature.invalid));
            }
        }

        [Test]
        public void InstanceEnter_SupportsExplicitParameterImplementations()
        {
            var controller = Track(ExplicitParameterController.Instance);
            int events = 0;
            Action entered = () => events++;
            controller.OnEnterEvent += entered;
            _removeEventHandlers.Add(() => controller.OnEnterEvent -= entered);

            Assert.That(controller.EnterAsync(11).GetAwaiter().GetResult(), Is.SameAs(controller));
            Assert.That(controller.ValueAtEnter, Is.EqualTo(11));
            Assert.That(controller.EnterAsync<ExplicitParameterController, int>(23).GetAwaiter().GetResult(),
                Is.SameAs(controller));
            Assert.That(controller.ValueAtEnter, Is.EqualTo(23));
            Assert.That(events, Is.EqualTo(2));
        }

        [Test]
        public void InstanceEnter_ParameterSetterFailureSkipsTheEnterEvent()
        {
            var controller = Track(ParameterController.Instance);
            var failure = new InvalidOperationException("parameters failed");
            int events = 0;
            Action entered = () => events++;
            controller.OnEnterEvent += entered;
            _removeEventHandlers.Add(() => controller.OnEnterEvent -= entered);
            controller.ParametersAction = () => throw failure;

            Assert.That(Capture(() => controller.EnterAsync(4).GetAwaiter().GetResult()), Is.SameAs(failure));
            Assert.That(controller.IsEnter, Is.False);
            Assert.That(events, Is.Zero);

            controller.ParametersAction = null;
            controller.EnterAsync(6).GetAwaiter().GetResult();
            Assert.That(controller.ValueAtEnter, Is.EqualTo(6));
            Assert.That(events, Is.EqualTo(1));
        }

        [Test]
        public void InstanceEnter_EventRunsBeforeTheManagerReleasesItsOperation()
        {
            var controller = Track(ParameterController.Instance);
            int events = 0;
            Exception reenterError = null;
            Action entered = () =>
            {
                events++;
                reenterError = Capture(() => controller.EnterAsync(19).GetAwaiter().GetResult());
            };
            controller.OnEnterEvent += entered;
            _removeEventHandlers.Add(() => controller.OnEnterEvent -= entered);

            Assert.That(controller.EnterAsync(7).GetAwaiter().GetResult(), Is.SameAs(controller));
            Assert.That(reenterError, Is.TypeOf<InvalidOperationException>());
            Assert.That(controller.ValueAtEnter, Is.EqualTo(7));
            Assert.That(controller.Enters, Is.EqualTo(1));
            Assert.That(events, Is.EqualTo(1));

            controller.OnEnterEvent -= entered;
            controller.EnterAsync(19).GetAwaiter().GetResult();
            Assert.That(controller.ValueAtEnter, Is.EqualTo(19));
            Assert.That(controller.Enters, Is.EqualTo(2));
        }

        [UnityTest]
        public IEnumerator InstanceEnter_RejectsPendingRefreshWithoutOverwritingParametersOrDefaults()
        {
            var controller = Track(ParameterController.Instance);
            controller.EnterGate = new TaskCompletionSource<bool>();
            var entering = controller.EnterAsync(17);
            var suppliedError = Capture(() => controller.EnterAsync(99).GetAwaiter().GetResult());
            var defaultError = Capture(() => controller.EnterAsync().GetAwaiter().GetResult());
            var directError = Capture(() => _manager.EnterAsync<ParameterController, int>(controller, 100)
                .GetAwaiter().GetResult());
            int valueWhileEntering = controller.T1;
            int defaultsWhileEntering = controller.Defaults;
            controller.EnterGate.SetResult(true);
            yield return Wait(() => entering.GetAwaiter().IsCompleted);
            Assert.That(entering.GetAwaiter().GetResult(), Is.SameAs(controller));

            Assert.That(suppliedError, Is.TypeOf<InvalidOperationException>());
            Assert.That(defaultError, Is.TypeOf<InvalidOperationException>());
            Assert.That(directError, Is.TypeOf<InvalidOperationException>());
            Assert.That(valueWhileEntering, Is.EqualTo(17));
            Assert.That(defaultsWhileEntering, Is.Zero);
            Assert.That(controller.T1, Is.EqualTo(17));
            Assert.That(controller.ParameterSets, Is.EqualTo(1));
            Assert.That(controller.Enters, Is.EqualTo(1));
        }

        [Test]
        public void PublicControllerContract_DoesNotExposeDestroyOrListenerDispatch()
        {
            foreach (var method in typeof(IControllerManager).GetMethods())
            {
                Assert.That(method.Name, Is.Not.EqualTo("DestroyAsync").And.Not.EqualTo("Destroy"));
                if (method.Name == "HasEnter" || method.Name == "HasActive" || method.Name == "ExitAsync")
                    Assert.That(method.GetParameters(), Is.Empty);
                if (method.Name == "EnterAsync")
                    Assert.That(method.GetParameters().Length, Is.EqualTo(method.GetGenericArguments().Length - 1));
            }
            foreach (var method in _manager.GetType().GetMethods(BindingFlags.Public | BindingFlags.Instance))
                Assert.That(method.Name, Is.Not.EqualTo("DestroyAsync").And.Not.EqualTo("Destroy"));
            Assert.That(typeof(Controller<First>).GetMethod("DestroyAsync",
                BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static), Is.Null);
            Assert.That(typeof(Controller<First>).GetMethod("Destroy", BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static), Is.Null);
            Assert.That(typeof(Controller<First>).GetMethod("ExitAsync", BindingFlags.Public | BindingFlags.Instance), Is.Null);
            Assert.That(typeof(IController).GetMethod("OnAddListeners"), Is.Null);
            Assert.That(typeof(IController).GetMethod("OnRemoveListeners"), Is.Null);
            Assert.That(typeof(IController).GetProperty("UpdateEnabled"), Is.Null);
            Assert.That(typeof(IController).GetMethod("OnPreEnterAsync"), Is.Null);
            Assert.That(typeof(IControllerComponent).GetMethod("OnPreEnterAsync"), Is.Null);
            foreach (var method in new[] { "OnEnter", "OnAfterEnter", "OnExit" })
            {
                Assert.That(typeof(Controller<First>).GetMethod(method, BindingFlags.NonPublic | BindingFlags.Instance), Is.Null);
                Assert.That(typeof(ControllerComponent).GetMethod(method, BindingFlags.NonPublic | BindingFlags.Instance), Is.Null);
            }
            Assert.That(typeof(IController).GetMethod("OnAfterEnterAsync"), Is.Null);
            Assert.That(typeof(IController).GetMethod("OnEntered"), Is.Null);
            Assert.That(typeof(IController).GetMethod("OnExited"), Is.Null);
        }

        [Test]
        public void ExitOfUncreatedType_DoesNotCreateAnInstance()
        {
            _manager.ExitAsync<CreationController>().GetAwaiter().GetResult();
            _manager.ExitAsync<CreationController>().GetAwaiter().GetResult();

            Assert.That(CreationController.Creations, Is.Zero);
            Assert.That(_manager.GetController<CreationController>(), Is.Null);
        }

        [Test]
        public void RepeatedSettledExit_UnbindsAndRunsExitOnce()
        {
            var controller = Enter<First>();

            _manager.ExitAsync<First>().GetAwaiter().GetResult();
            _manager.ExitAsync(controller).GetAwaiter().GetResult();

            Assert.That(controller.IsEnter, Is.False);
            Assert.That(controller.Removes, Is.EqualTo(1));
            Assert.That(controller.Component.Removes, Is.EqualTo(1));
            Assert.That(controller.Exits, Is.EqualTo(1));
            Assert.That(controller.Component.Exits, Is.EqualTo(1));
            Assert.That(_manager.GetController<First>(), Is.SameAs(controller));
        }

        [UnityTest]
        public IEnumerator Entering_RejectsSameInstanceOperationsWithoutChangingParameters()
        {
            var controller = Track(ParameterController.Instance);
            controller.EnterGate = new TaskCompletionSource<bool>();
            var entering = _manager.EnterAsync<ParameterController, int>(17);
            bool enteredBeforeCompletion = controller.IsEnter;
            var errors = new[]
            {
                Capture(() => _manager.EnterAsync<ParameterController, int>(99).GetAwaiter().GetResult()),
                Capture(() => _manager.EnterAsync<ParameterController>().GetAwaiter().GetResult()),
                Capture(() => _manager.ExitAsync<ParameterController>().GetAwaiter().GetResult())
            };
            int valueWhileEntering = controller.T1;
            controller.EnterGate.SetResult(true);
            yield return Wait(() => entering.GetAwaiter().IsCompleted);
            entering.GetAwaiter().GetResult();

            Assert.That(enteredBeforeCompletion, Is.True, "The controller enters the stack before its Enter callback awaits.");
            foreach (var error in errors) Assert.That(error, Is.TypeOf<InvalidOperationException>());
            Assert.That(valueWhileEntering, Is.EqualTo(17));
            Assert.That(controller.T1, Is.EqualTo(17));
            Assert.That(controller.ParameterSets, Is.EqualTo(1));
            Assert.That(controller.Enters, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator PendingEnter_RejectsOperationsAcrossTheManagerBeforeTheyChangeState()
        {
            var first = Track(First.Instance);
            var other = Track(ParameterController.Instance);
            var external = new ParameterController();
            first.EnterGate = new TaskCompletionSource<bool>();
            var entering = _manager.EnterAsync<First>();
            var created = Track(CreationController.Instance);

            var errors = new[]
            {
                Capture(() => _manager.EnterAsync<ParameterController, int>(7)),
                Capture(() => other.EnterAsync(9)),
                Capture(() => external.EnterAsync(10)),
                Capture(() => _manager.EnterAsync<CreationController>()),
                Capture(() => _manager.EnterAsync<Second>()),
                Capture(() => _manager.ExitAsync<Second>().GetAwaiter().GetResult()),
                Capture(() => _manager.ExitAsync(other).GetAwaiter().GetResult()),
                Capture(() => other.ExitAsync().GetAwaiter().GetResult()),
                Capture(() => external.ExitAsync().GetAwaiter().GetResult()),
                Capture(() => _manager.ExitAllAsync().GetAwaiter().GetResult())
            };

            foreach (var error in errors) Assert.That(error, Is.TypeOf<InvalidOperationException>());
            Assert.That(_manager.GetController<CreationController>(), Is.SameAs(created));
            Assert.That(CreationController.Creations, Is.EqualTo(1));
            Assert.That(created.IsEnter, Is.False);
            var second = _manager.GetController<Second>();
            Assert.That(second, Is.Not.Null);
            Track(second);
            Assert.That(second.Creates, Is.EqualTo(1));
            Assert.That(second.IsEnter, Is.False);
            Assert.That(other.ParameterSets, Is.Zero);
            Assert.That(external.ParameterSets, Is.Zero);
            Assert.That(other.IsEnter, Is.False);
            Assert.That(first.IsEnter, Is.True);

            first.EnterGate.SetResult(true);
            yield return Wait(() => entering.GetAwaiter().IsCompleted);
            entering.GetAwaiter().GetResult();
            Assert.That(_manager.EnterAsync<ParameterController, int>(11).GetAwaiter().GetResult(), Is.SameAs(other));
            Assert.That(other.ValueAtEnter, Is.EqualTo(11));
        }

        [UnityTest]
        public IEnumerator PendingExitAll_RejectsOtherOperationsUntilTheWholeBatchCompletes()
        {
            var first = Enter<First>();
            var second = Enter<Second>();
            second.ExitGate = new TaskCompletionSource<bool>();
            var exiting = _manager.ExitAllAsync();

            Assert.That(Capture(() => _manager.EnterAsync<First>()), Is.TypeOf<InvalidOperationException>());
            Assert.That(Capture(() => _manager.ExitAsync<First>().GetAwaiter().GetResult()), Is.TypeOf<InvalidOperationException>());
            Assert.That(Capture(() => _manager.ExitAllAsync().GetAwaiter().GetResult()), Is.TypeOf<InvalidOperationException>());
            Assert.That(first.IsEnter, Is.True);
            Assert.That(second.IsEnter, Is.False);

            second.ExitGate.SetResult(true);
            yield return Wait(() => exiting.GetAwaiter().IsCompleted);
            exiting.GetAwaiter().GetResult();
            Assert.That(_manager.EnterList, Is.Empty);
            Assert.That(first.Exits, Is.EqualTo(1));
            Assert.That(second.Exits, Is.EqualTo(1));
            Assert.That(_manager.EnterAsync<First>().GetAwaiter().GetResult(), Is.SameAs(first));
        }

        [UnityTest]
        public IEnumerator ExitConflicts_AreReportedWhenTheReturnedTasksAreConsumed()
        {
            var controller = Track(First.Instance);
            controller.EnterGate = new TaskCompletionSource<bool>();
            var entering = _manager.EnterAsync<First>();

            var exit = _manager.ExitAsync<First>();
            var exitAll = _manager.ExitAllAsync();
            Assert.That(exit.GetAwaiter().IsCompleted, Is.True);
            Assert.That(exitAll.GetAwaiter().IsCompleted, Is.True);
            Assert.That(Capture(() => exit.GetAwaiter().GetResult()), Is.TypeOf<InvalidOperationException>());
            Assert.That(Capture(() => exitAll.GetAwaiter().GetResult()), Is.TypeOf<InvalidOperationException>());
            Assert.That(controller.IsEnter, Is.True);

            controller.EnterGate.SetResult(true);
            yield return Wait(() => entering.GetAwaiter().IsCompleted);
            entering.GetAwaiter().GetResult();
        }

        [UnityTest]
        public IEnumerator Destroy_DoesNotChangeThePendingOperationGuard()
        {
            var first = Track(First.Instance);
            var second = Enter<Second>();
            first.EnterGate = new TaskCompletionSource<bool>();
            var entering = _manager.EnterAsync<First>();

            _manager.Destroy(second);

            Assert.That(second.IsEnter, Is.False);
            Assert.That(second.Exits, Is.Zero);
            Assert.That(second.Destroys, Is.EqualTo(1));
            Assert.That(_manager.GetController<Second>(), Is.Null);
            Assert.That(Capture(() => _manager.ExitAllAsync().GetAwaiter().GetResult()), Is.TypeOf<InvalidOperationException>());

            first.EnterGate.SetResult(true);
            yield return Wait(() => entering.GetAwaiter().IsCompleted);
            entering.GetAwaiter().GetResult();
            Assert.That(first.IsEnter, Is.True);
        }

        [UnityTest]
        public IEnumerator CreationFailure_DoesNotReleaseAnExistingEnterOperation()
        {
            var first = Track(First.Instance);
            first.EnterGate = new TaskCompletionSource<bool>();
            var entering = _manager.EnterAsync<First>();
            CreationController.FailCreate = true;

            var creationError = Capture(() => _manager.GetOrCreateController<CreationController>());
            Assert.That(creationError, Is.TypeOf<InvalidOperationException>());
            Assert.That(creationError.Message, Is.EqualTo("creation failed"));
            Assert.That(_manager.GetController<CreationController>(), Is.Null);
            Assert.That(Capture(() => _manager.ExitAllAsync().GetAwaiter().GetResult()), Is.TypeOf<InvalidOperationException>());

            CreationController.FailCreate = false;
            first.EnterGate.SetResult(true);
            yield return Wait(() => entering.GetAwaiter().IsCompleted);
            entering.GetAwaiter().GetResult();
            Assert.That(first.IsEnter, Is.True);
        }

        [UnityTest]
        public IEnumerator PendingEnterFailure_ReleasesTheManagerForAnotherController()
        {
            var first = Track(First.Instance);
            var failure = new InvalidOperationException("async enter failed");
            first.EnterGate = new TaskCompletionSource<bool>();
            var entering = _manager.EnterAsync<First>();

            first.EnterGate.SetException(failure);
            yield return Wait(() => entering.GetAwaiter().IsCompleted);
            Assert.That(Capture(() => entering.GetAwaiter().GetResult()), Is.SameAs(failure));
            Assert.That(first.IsEnter, Is.True);
            Assert.That(Enter<Second>().IsEnter, Is.True);
        }

        [Test]
        public void CreatingController_DoesNotBlockOtherLifecycleOperations()
        {
            var first = Enter<First>();
            Exception exitError = null, enterError = null, batchError = null;
            CreationController.CreateAction = () =>
            {
                exitError = Capture(() => _manager.ExitAsync<First>().GetAwaiter().GetResult());
                enterError = Capture(() => _manager.EnterAsync<Second>().GetAwaiter().GetResult());
                batchError = Capture(() => _manager.ExitAllAsync().GetAwaiter().GetResult());
            };

            var created = Enter<CreationController>();
            CreationController.CreateAction = null;

            Assert.That(exitError, Is.Null);
            Assert.That(enterError, Is.Null);
            Assert.That(batchError, Is.Null);
            Assert.That(first.IsEnter, Is.False);
            Assert.That(created.IsEnter, Is.True);
            var second = _manager.GetController<Second>();
            Assert.That(second, Is.Not.Null);
            Track(second);
            Assert.That(second.IsEnter, Is.False);
        }

        [UnityTest]
        public IEnumerator Exiting_RejectsEnterAndExitUntilCleanupCompletes()
        {
            var controller = Enter<First>();
            controller.ExitGate = new TaskCompletionSource<bool>();
            var exiting = _manager.ExitAsync<First>();
            bool enteredDuringCleanup = controller.IsEnter;
            var errors = new[]
            {
                Capture(() => _manager.EnterAsync<First>().GetAwaiter().GetResult()),
                Capture(() => _manager.EnterAsync<Second>().GetAwaiter().GetResult()),
                Capture(() => _manager.ExitAsync<First>().GetAwaiter().GetResult()),
                Capture(() => _manager.ExitAsync<Second>().GetAwaiter().GetResult()),
                Capture(() => _manager.ExitAllAsync().GetAwaiter().GetResult())
            };
            controller.ExitGate.SetResult(true);
            yield return Wait(() => exiting.GetAwaiter().IsCompleted);
            exiting.GetAwaiter().GetResult();

            Assert.That(enteredDuringCleanup, Is.False);
            foreach (var error in errors) Assert.That(error, Is.TypeOf<InvalidOperationException>());
            Assert.That(controller.Removes, Is.EqualTo(1));
            Assert.That(controller.Exits, Is.EqualTo(1));
            _manager.EnterAsync<First>().GetAwaiter().GetResult();
            Assert.That(controller.IsEnter, Is.True);
            Assert.That(controller.Adds, Is.EqualTo(2));
        }

        [Test]
        public void ParameterSetter_CanCompleteAnotherEnterBeforeTheOuterEnter()
        {
            var controller = Track(ParameterController.Instance);
            var other = Track(Second.Instance);
            controller.ParametersAction = () =>
                _manager.EnterAsync<Second>().GetAwaiter().GetResult();

            _manager.EnterAsync<ParameterController, int>(7).GetAwaiter().GetResult();

            Assert.That(other.Enters, Is.EqualTo(1));
            Assert.That(controller.Enters, Is.EqualTo(1));
            Assert.That(_manager.EnterList, Is.EqualTo(new IController[] { other, controller }));
            Assert.That(controller.ParameterSets, Is.EqualTo(1));
            Assert.That(controller.T1, Is.EqualTo(7));
        }

        [UnityTest]
        public IEnumerator ParameterSetter_StartingPendingEnterDoesNotOverwriteTheActiveOperation()
        {
            var controller = Track(ParameterController.Instance);
            var other = Track(Second.Instance);
            other.EnterGate = new TaskCompletionSource<bool>();
            ETask<Second> nested = default;
            controller.ParametersAction = () => nested = _manager.EnterAsync<Second>();

            var outer = _manager.EnterAsync<ParameterController, int>(7);

            Assert.That(Capture(() => outer.GetAwaiter().GetResult()), Is.TypeOf<InvalidOperationException>());
            Assert.That(Capture(() => _manager.ExitAsync<Second>().GetAwaiter().GetResult()), Is.TypeOf<InvalidOperationException>());
            Assert.That(controller.T1, Is.EqualTo(7));
            Assert.That(controller.IsEnter, Is.False);
            Assert.That(other.IsEnter, Is.True);

            other.EnterGate.SetResult(true);
            yield return Wait(() => nested.GetAwaiter().IsCompleted);
            Assert.That(nested.GetAwaiter().GetResult(), Is.SameAs(other));
            Assert.That(_manager.TopController, Is.SameAs(other));
        }

        [Test]
        public void ParameterSetterFailure_PropagatesWithoutStartingEnter()
        {
            var controller = Track(ParameterController.Instance);
            var failure = new InvalidOperationException("parameters failed");
            controller.ParametersAction = () => throw failure;

            Assert.That(Capture(() => _manager.EnterAsync<ParameterController, int>(4).GetAwaiter().GetResult()),
                Is.SameAs(failure));
            Assert.That(controller.IsEnter, Is.False);
            controller.ParametersAction = null;
            _manager.EnterAsync<ParameterController, int>(6).GetAwaiter().GetResult();
            Assert.That(controller.ValueAtEnter, Is.EqualTo(6));
        }

        [Test]
        public void ReenterFailure_PromotesTheControllerAndKeepsNewParameters()
        {
            var controller = Track(_manager.EnterAsync<ParameterController, int>(1).GetAwaiter().GetResult());
            var other = Enter<Second>();
            var failure = new InvalidOperationException("refresh enter failed");
            controller.EnterAction = () => throw failure;

            Assert.That(Capture(() => _manager.EnterAsync<ParameterController, int>(2).GetAwaiter().GetResult()),
                Is.SameAs(failure));
            Assert.That(_manager.EnterList, Is.EqualTo(new IController[] { other, controller }));
            Assert.That(controller.T1, Is.EqualTo(2));
            Assert.That(controller.Enters, Is.EqualTo(2));
            Assert.That(controller.Adds, Is.EqualTo(1));
        }

        [Test]
        public void EnterFailureAfterCommit_PreservesMembershipAndDoesNotCompensateWithExit()
        {
            var controller = Track(First.Instance);
            var failure = new InvalidOperationException("enter failed");
            controller.EnterAction = () => throw failure;

            Assert.That(Capture(() => _manager.EnterAsync<First>().GetAwaiter().GetResult()), Is.SameAs(failure));
            Assert.That(controller.IsEnter, Is.True);
            Assert.That(controller.IsActive, Is.True);
            Assert.That(controller.Removes, Is.Zero);
            Assert.That(controller.Exits, Is.Zero);
            Assert.That(controller.Afters, Is.Zero);
            controller.EnterAction = null;
            _manager.EnterAsync<First>().GetAwaiter().GetResult();
            Assert.That(controller.Enters, Is.EqualTo(2));
            Assert.That(controller.Adds, Is.EqualTo(1));
        }

        [Test]
        public void ExitFailure_LeavesMembershipRemovedStopsLaterCallbacksAndAllowsAnotherEnter()
        {
            var controller = Enter<First>();
            var failure = new InvalidOperationException("exit failed");
            controller.ExitAction = () => throw failure;
            int completions = 0;
            controller.OnExitEvent += () => completions++;

            Assert.That(Capture(() => controller.ExitAsync().GetAwaiter().GetResult()), Is.SameAs(failure));
            Assert.That(controller.IsEnter, Is.False);
            Assert.That(controller.Exits, Is.EqualTo(1));
            Assert.That(controller.Component.Exits, Is.Zero);
            Assert.That(completions, Is.Zero);
            controller.ExitAction = null;
            _manager.EnterAsync<First>().GetAwaiter().GetResult();
            controller.ExitAsync().GetAwaiter().GetResult();
            Assert.That(controller.Adds, Is.EqualTo(2));
            Assert.That(completions, Is.EqualTo(1));
        }

        [Test]
        public void ManagerEnter_EventRunsAfterComponentsAndBeforeTheGuardIsReleased()
        {
            var controller = Track(First.Instance);
            Exception exitError = null;
            Action exit = () =>
            {
                controller.Events.Add("controller.enterEvent");
                exitError = Capture(() => controller.ExitAsync().GetAwaiter().GetResult());
            };
            controller.OnEnterEvent += exit;
            _removeEventHandlers.Add(() => controller.OnEnterEvent -= exit);

            var result = _manager.EnterAsync<First>().GetAwaiter().GetResult();

            Assert.That(result, Is.SameAs(controller));
            Assert.That(controller.Afters, Is.EqualTo(1));
            Before(controller, "component.after", "controller.enterEvent");
            Assert.That(exitError, Is.TypeOf<InvalidOperationException>());
            Assert.That(controller.IsEnter, Is.True);
            Assert.That(controller.Exits, Is.Zero);
            controller.ExitAsync().GetAwaiter().GetResult();
            Assert.That(controller.IsEnter, Is.False);
            Assert.That(controller.Exits, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator ManagerEnter_EventWaitsForTheComponentAfterEnterAsync()
        {
            var controller = Track(First.Instance);
            controller.Component.AfterGate = new TaskCompletionSource<bool>();
            Action entered = () => controller.Events.Add("controller.enterEvent");
            controller.OnEnterEvent += entered;
            _removeEventHandlers.Add(() => controller.OnEnterEvent -= entered);

            var entering = _manager.EnterAsync<First>();
            Assert.That(entering.GetAwaiter().IsCompleted, Is.False);
            Assert.That(controller.Events, Has.No.Member("controller.enterEvent"));

            controller.Component.AfterGate.SetResult(true);
            yield return Wait(() => entering.GetAwaiter().IsCompleted);
            Assert.That(entering.GetAwaiter().GetResult(), Is.SameAs(controller));
            Before(controller, "component.after", "controller.enterEvent");
        }

        [Test]
        public void ExitEvent_RunsAfterComponentsAndRejectsReentryUntilExitCompletes()
        {
            var controller = Track(_manager.EnterAsync<ParameterController, int>(3).GetAwaiter().GetResult());
            Exception observed = null;
            Action reenter = () =>
            {
                controller.Events.Add("controller.exitEvent");
                observed = Capture(() => controller.EnterAsync(9).GetAwaiter().GetResult());
            };
            controller.OnExitEvent += reenter;
            _removeEventHandlers.Add(() => controller.OnExitEvent -= reenter);

            controller.ExitAsync().GetAwaiter().GetResult();

            Before(controller, "component.exit", "controller.exitEvent");
            Assert.That(observed, Is.TypeOf<InvalidOperationException>());
            Assert.That(controller.IsEnter, Is.False);
            Assert.That(controller.T1, Is.EqualTo(3));
            controller.EnterAsync(9).GetAwaiter().GetResult();
            Assert.That(controller.IsEnter, Is.True);
            Assert.That(controller.T1, Is.EqualTo(9));
            Assert.That(controller.Enters, Is.EqualTo(2));
            Assert.That(controller.Adds, Is.EqualTo(2));
        }

        [UnityTest]
        public IEnumerator ExitEvent_WaitsForComponentAsyncCleanup()
        {
            var controller = Enter<First>();
            controller.Component.ExitGate = new TaskCompletionSource<bool>();
            Action exited = () => controller.Events.Add("controller.exitEvent");
            controller.OnExitEvent += exited;
            _removeEventHandlers.Add(() => controller.OnExitEvent -= exited);

            var exiting = _manager.ExitAsync<First>();
            Assert.That(exiting.GetAwaiter().IsCompleted, Is.False);
            Assert.That(controller.Events, Has.No.Member("controller.exitEvent"));

            controller.Component.ExitGate.SetResult(true);
            yield return Wait(() => exiting.GetAwaiter().IsCompleted);
            exiting.GetAwaiter().GetResult();
            Before(controller, "component.exit", "controller.exitEvent");
        }

        [Test]
        public void ExitEvent_IsNotSentWhenComponentAsyncCleanupFails()
        {
            var controller = Enter<First>();
            var failure = new InvalidOperationException("component exit failed");
            controller.Component.ExitGate = new TaskCompletionSource<bool>();
            controller.Component.ExitGate.SetException(failure);
            int events = 0;
            Action exited = () => events++;
            controller.OnExitEvent += exited;
            _removeEventHandlers.Add(() => controller.OnExitEvent -= exited);

            Assert.That(Capture(() => controller.ExitAsync().GetAwaiter().GetResult()), Is.SameAs(failure));
            Assert.That(controller.IsEnter, Is.False);
            Assert.That(events, Is.Zero);
            Assert.That(_manager.EnterAsync<First>().GetAwaiter().GetResult(), Is.SameAs(controller));
        }

        [Test]
        public void AfterEnterFailure_StopsTheInternalChainAndReleasesTheManagerGuard()
        {
            var controller = Track(First.Instance);
            var failure = new InvalidOperationException("after enter failed");
            int completed = 0;
            Action handler = () => completed++;
            controller.OnEnterEvent += handler;
            _removeEventHandlers.Add(() => controller.OnEnterEvent -= handler);
            controller.AfterAction = () => throw failure;

            Assert.That(Capture(() => controller.EnterAsync().GetAwaiter().GetResult()), Is.SameAs(failure));
            Assert.That(controller.IsEnter, Is.True);
            Assert.That(controller.Events, Has.No.Member("component.after"));
            Assert.That(completed, Is.Zero);
            controller.AfterAction = null;

            controller.EnterAsync().GetAwaiter().GetResult();

            Assert.That(completed, Is.EqualTo(1));
            Assert.That(controller.Adds, Is.EqualTo(1));
        }

        [Test]
        public void EnterAndExitEventErrors_PropagateWithoutRollingBackCommittedState()
        {
            var controller = Track(First.Instance);
            var enterError = new InvalidOperationException("enter event failed");
            var exitError = new InvalidOperationException("exit event failed");
            Action entered = () => throw enterError;
            Action exited = () => throw exitError;
            controller.OnEnterEvent += entered;
            _removeEventHandlers.Add(() => controller.OnEnterEvent -= entered);

            Assert.That(Capture(() => _manager.EnterAsync<First>().GetAwaiter().GetResult()), Is.SameAs(enterError));
            Assert.That(controller.IsEnter, Is.True);
            controller.OnEnterEvent -= entered;
            controller.OnExitEvent += exited;
            _removeEventHandlers.Add(() => controller.OnExitEvent -= exited);

            Assert.That(Capture(() => controller.ExitAsync().GetAwaiter().GetResult()), Is.SameAs(exitError));
            Assert.That(controller.IsEnter, Is.False);
            controller.OnExitEvent -= exited;

            controller.EnterAsync().GetAwaiter().GetResult();
            controller.ExitAsync().GetAwaiter().GetResult();

            Assert.That(controller.Enters, Is.EqualTo(2));
            Assert.That(controller.Exits, Is.EqualTo(2));
        }

        [Test]
        public void ManagerAndInstanceEntriesAndExitsSendTheirLifecycleEvents()
        {
            var controller = Track(ParameterController.Instance);
            int enters = 0, exits = 0;
            Action entered = () => enters++;
            Action exited = () => exits++;
            controller.OnEnterEvent += entered;
            controller.OnExitEvent += exited;
            _removeEventHandlers.Add(() => controller.OnEnterEvent -= entered);
            _removeEventHandlers.Add(() => controller.OnExitEvent -= exited);

            _manager.EnterAsync<ParameterController, int>(3).GetAwaiter().GetResult();
            _manager.ExitAsync<ParameterController>().GetAwaiter().GetResult();
            Assert.That(enters, Is.EqualTo(1));
            Assert.That(exits, Is.EqualTo(1));

            controller.EnterAsync(9).GetAwaiter().GetResult();
            Assert.That(enters, Is.EqualTo(2));
            _manager.ExitAllAsync().GetAwaiter().GetResult();
            Assert.That(exits, Is.EqualTo(2));

            controller.EnterAsync().GetAwaiter().GetResult();
            controller.ExitAsync().GetAwaiter().GetResult();
            controller.ExitAsync().GetAwaiter().GetResult();
            Assert.That(enters, Is.EqualTo(3));
            Assert.That(exits, Is.EqualTo(3), "A settled duplicate exit does not send another completion event.");

            controller.EnterAsync().GetAwaiter().GetResult();
            ((IController)controller).ExitAsync().GetAwaiter().GetResult();
            Assert.That(enters, Is.EqualTo(4));
            Assert.That(exits, Is.EqualTo(4));
        }

        [Test]
        public void MultiParameterInstanceEntries_SendOneEventAfterTheirOwnAfterEnterStages()
        {
            var two = Track(TwoParameters.Instance);
            var three = Track(ThreeParameters.Instance);
            int twoEvents = 0, threeEvents = 0;
            Action twoEntered = () => { twoEvents++; two.Events.Add("instance.event"); };
            Action threeEntered = () => { threeEvents++; three.Events.Add("instance.event"); };
            two.OnEnterEvent += twoEntered;
            three.OnEnterEvent += threeEntered;
            _removeEventHandlers.Add(() => two.OnEnterEvent -= twoEntered);
            _removeEventHandlers.Add(() => three.OnEnterEvent -= threeEntered);

            two.EnterAsync(5, "room").GetAwaiter().GetResult();
            three.EnterAsync(8, "match", true).GetAwaiter().GetResult();

            Assert.That(twoEvents, Is.EqualTo(1));
            Assert.That(threeEvents, Is.EqualTo(1));
            Before(two, "component.after", "instance.event");
            Before(three, "component.after", "instance.event");
        }

        [Test]
        public void ExternalInstanceEntry_UsesTheGivenObjectWithoutTouchingTheGenericInstance()
        {
            var managed = Track(ParameterController.Instance);
            var external = new ParameterController();
            int events = 0, exits = 0;
            external.OnEnterEvent += () => events++;
            external.OnExitEvent += () => exits++;

            Assert.That(external.EnterAsync(9).GetAwaiter().GetResult(), Is.SameAs(external));
            Assert.That(external.ValueAtEnter, Is.EqualTo(9));
            Assert.That(external.Creates, Is.Zero);
            Assert.That(external.Component.Creates, Is.Zero);
            Assert.That(_manager.GetController<ParameterController>(), Is.SameAs(managed));
            Assert.That(_manager.HasEnter<ParameterController>(), Is.False);
            Assert.That(_manager.HasActive<ParameterController>(), Is.False);
            Assert.That(managed.Enters, Is.Zero);
            Assert.That(events, Is.EqualTo(1));
            Assert.That(external.IsEnter, Is.True);

            external.ExitAsync().GetAwaiter().GetResult();
            Assert.That(external.IsEnter, Is.False);
            Assert.That(external.Exits, Is.EqualTo(1));
            Assert.That(exits, Is.EqualTo(1));
            Assert.That(_manager.EnterList, Is.Empty);
        }

        [Test]
        public void ExitAll_RejectsNestedExitAndContinuesTheBatch()
        {
            var first = Enter<First>();
            var second = Enter<Second>();
            Exception observed = null;
            second.ExitAction = () =>
                observed = Capture(() => _manager.ExitAsync<First>().GetAwaiter().GetResult());

            _manager.ExitAllAsync().GetAwaiter().GetResult();

            Assert.That(observed, Is.TypeOf<InvalidOperationException>());
            Assert.That(_manager.EnterList, Is.Empty);
            Assert.That(first.Exits, Is.EqualTo(1));
            Assert.That(second.Exits, Is.EqualTo(1));
        }

        [Test]
        public void ExitAll_RejectsNestedEnterAndContinuesTheBatch()
        {
            var first = Enter<First>();
            var second = Enter<Second>();
            Exception observed = null;
            second.ExitAction = () => observed = Capture(() => _manager.EnterAsync<First>().GetAwaiter().GetResult());

            _manager.ExitAllAsync().GetAwaiter().GetResult();

            Assert.That(observed, Is.TypeOf<InvalidOperationException>());
            Assert.That(first.IsEnter, Is.False);
            Assert.That(first.Exits, Is.EqualTo(1));
            Assert.That(first.Enters, Is.EqualTo(1));
            Assert.That(first.Adds, Is.EqualTo(1));
        }

        [Test]
        public void ExitAll_StopsAtTheFirstExitFailureAndCanRetry()
        {
            var first = Enter<First>();
            var second = Enter<Second>();
            var failure = new InvalidOperationException("second exit failed");
            second.ExitAction = () => throw failure;

            Assert.That(Capture(() => _manager.ExitAllAsync().GetAwaiter().GetResult()), Is.SameAs(failure));
            Assert.That(_manager.EnterList, Is.EqualTo(new IController[] { first }));
            Assert.That(first.Exits, Is.Zero);
            Assert.That(second.Exits, Is.EqualTo(1));

            _manager.ExitAllAsync().GetAwaiter().GetResult();
            Assert.That(first.Exits, Is.EqualTo(1));
            Assert.That(_manager.EnterList, Is.Empty);
        }

        [Test]
        public void ExitAll_StopsWhenAnExitEventThrows()
        {
            var first = Enter<First>();
            var second = Enter<Second>();
            var failure = new InvalidOperationException("exit event failed");
            Action exited = () => throw failure;
            second.OnExitEvent += exited;
            _removeEventHandlers.Add(() => second.OnExitEvent -= exited);

            Assert.That(Capture(() => _manager.ExitAllAsync().GetAwaiter().GetResult()), Is.SameAs(failure));
            Assert.That(_manager.EnterList, Is.EqualTo(new IController[] { first }));
            Assert.That(first.Exits, Is.Zero);
            Assert.That(second.Exits, Is.EqualTo(1));
            _manager.ExitAllAsync().GetAwaiter().GetResult();
            Assert.That(first.Exits, Is.EqualTo(1));
            Assert.That(_manager.EnterList, Is.Empty);
        }

        [Test]
        public void ExitAll_ReportsEachFailureWhenRetried()
        {
            var first = Enter<First>();
            var second = Enter<Second>();
            var firstFailure = new InvalidOperationException("first exit failed");
            var secondFailure = new InvalidOperationException("second exit failed");
            first.ExitAction = () => throw firstFailure;
            second.ExitAction = () => throw secondFailure;

            var observed = Capture(() => _manager.ExitAllAsync().GetAwaiter().GetResult());

            Assert.That(observed, Is.SameAs(secondFailure));
            Assert.That(first.Exits, Is.Zero);
            Assert.That(_manager.EnterList, Is.EqualTo(new IController[] { first }));
            Assert.That(Capture(() => _manager.ExitAllAsync().GetAwaiter().GetResult()), Is.SameAs(firstFailure));
            Assert.That(_manager.EnterList, Is.Empty);
        }

        [Test]
        public void FrameSnapshot_RefreshSkipsLateUpdateUntilTheNextFrame()
        {
            var controller = Enter<First>();
            var tick = (IFrameworkTick)_manager;
            controller.UpdateAction = () =>
            {
                controller.UpdateAction = null;
                _manager.EnterAsync<First>().GetAwaiter().GetResult();
            };

            tick.OnUpdate();
            tick.OnLateUpdate();

            Assert.That(controller.Updates, Is.EqualTo(1));
            Assert.That(controller.Component.Updates, Is.EqualTo(1));
            Assert.That(controller.Lates, Is.Zero);
            tick.OnUpdate();
            tick.OnLateUpdate();
            Assert.That(controller.Updates, Is.EqualTo(2));
            Assert.That(controller.Component.Updates, Is.EqualTo(2));
            Assert.That(controller.Lates, Is.EqualTo(1));
        }

        [Test]
        public void ControllerBase_UpdatesOnlyTheActiveControllerByDefault()
        {
            var first = Enter<First>();
            var second = Enter<Second>();
            var tick = (IFrameworkTick)_manager;

            tick.OnUpdate();
            tick.OnLateUpdate();
            Assert.That(first.Updates, Is.Zero);
            Assert.That(first.Lates, Is.Zero);
            Assert.That(first.Component.Updates, Is.Zero);
            Assert.That(second.Updates, Is.EqualTo(1));
            Assert.That(second.Lates, Is.EqualTo(1));
            Assert.That(second.Component.Updates, Is.EqualTo(1));

            first.UpdateWhenInactive = true;
            tick.OnUpdate();
            tick.OnLateUpdate();
            Assert.That(first.Updates, Is.EqualTo(1));
            Assert.That(first.Lates, Is.EqualTo(1));
            Assert.That(first.Component.Updates, Is.EqualTo(1));

            second.ExitAsync().GetAwaiter().GetResult();
            tick.OnUpdate();
            tick.OnLateUpdate();
            Assert.That(first.Updates, Is.EqualTo(2));
            Assert.That(first.Lates, Is.EqualTo(2));
            Assert.That(first.Component.Updates, Is.EqualTo(2));
        }

        [Test]
        public void FrameSnapshot_RefreshWithAnActivationFailureSkipsLateUpdate()
        {
            var controller = Enter<First>();
            var failure = new InvalidOperationException("activation failed");
            Exception observed = null;
            controller.UpdateAction = () =>
            {
                controller.UpdateAction = null;
                var other = Enter<Second>();
                other.ActiveAction = active => { if (!active) throw failure; };
                observed = Capture(() => _manager.EnterAsync<First>().GetAwaiter().GetResult());
            };
            var tick = (IFrameworkTick)_manager;

            tick.OnUpdate();
            tick.OnLateUpdate();

            Assert.That(observed, Is.SameAs(failure));
            Assert.That(_manager.TopController, Is.SameAs(controller));
            Assert.That(controller.Component.Updates, Is.EqualTo(1));
            Assert.That(controller.Lates, Is.Zero);
        }

        [Test]
        public void Destroy_RemovesAndDestroysWithoutCallingExit()
        {
            var controller = Enter<First>();
            int exitEvents = 0;
            Action exited = () => exitEvents++;
            controller.OnExitEvent += exited;
            _removeEventHandlers.Add(() => controller.OnExitEvent -= exited);

            _manager.Destroy<First>();

            Assert.That(controller.IsEnter, Is.False);
            Assert.That(controller.Removes, Is.Zero);
            Assert.That(controller.Exits, Is.Zero);
            Assert.That(controller.Component.Exits, Is.Zero);
            Assert.That(exitEvents, Is.Zero);
            Assert.That(controller.Destroys, Is.EqualTo(1));
            Assert.That(controller.Component.Destroys, Is.EqualTo(1));
            Assert.That(_manager.GetController<First>(), Is.Null);
            var replacement = Enter<First>();
            Assert.That(replacement, Is.Not.SameAs(controller));
            Assert.That(First.Instance, Is.SameAs(replacement));
        }

        [Test]
        public void DestroyActive_ActivatesThePreviousControllerWithoutExitCallbacks()
        {
            var first = Enter<First>();
            var second = Enter<Second>();

            _manager.Destroy(second);

            Assert.That(_manager.TopController, Is.SameAs(first));
            Assert.That(first.IsActive, Is.True);
            Assert.That(second.IsEnter, Is.False);
            Assert.That(second.Exits, Is.Zero);
            Assert.That(second.Component.Exits, Is.Zero);
            Assert.That(second.Destroys, Is.EqualTo(1));
            Assert.That(first.Activations, Is.EqualTo(new[] { true, false, true }));
        }

        [Test]
        public void ActivationCallback_RejectsAnotherControllerOperation()
        {
            var first = Enter<First>();
            Exception observed = null;
            first.ActiveAction = active =>
            {
                if (active) return;
                first.ActiveAction = null;
                observed = Capture(() => _manager.EnterAsync<CreationController>().GetAwaiter().GetResult());
            };

            var second = Enter<Second>();

            Assert.That(observed, Is.TypeOf<InvalidOperationException>());
            var created = _manager.GetController<CreationController>();
            Assert.That(created, Is.Not.Null);
            Track(created);
            Assert.That(created.IsEnter, Is.False);
            Assert.That(second.Activations, Is.EqualTo(new[] { true }));
            Assert.That(second.Component.Activations, Is.EqualTo(new[] { true }));
            Assert.That(first.Component.Activations, Is.EqualTo(new[] { true, false }));
            Assert.That(_manager.TopController, Is.SameAs(second));
        }

        [Test]
        public void ActivationCallback_RejectsReentryWithoutDroppingComponentNotification()
        {
            var first = Enter<First>();
            Exception observed = null;
            first.ActiveAction = active =>
            {
                if (active) return;
                first.ActiveAction = null;
                observed = Capture(() => _manager.EnterAsync<First>().GetAwaiter().GetResult());
            };

            var second = Enter<Second>();

            Assert.That(observed, Is.TypeOf<InvalidOperationException>());
            Assert.That(first.Component.Activations, Is.EqualTo(new[] { true, false }));
            Assert.That(_manager.HasActive(second), Is.True);
            Assert.That(first.IsEnter, Is.True);
        }

        [Test]
        public void CreationFailure_DoesNotPublishAnUninitializedCachedInstance()
        {
            CreationController.FailCreate = true;
            Assert.That(Capture(() => _manager.EnterAsync<CreationController>().GetAwaiter().GetResult()),
                Is.TypeOf<InvalidOperationException>());
            Assert.That(_manager.GetController<CreationController>(), Is.Null);
            CreationController.FailCreate = false;

            var controller = Enter<CreationController>();

            Assert.That(controller.IsEnter, Is.True);
            Assert.That(CreationController.Creations, Is.EqualTo(2));
        }

        private T Enter<T>() where T : class, IController, new() =>
            Track(_manager.EnterAsync<T>().GetAwaiter().GetResult());

        private T Track<T>(T controller) where T : class, IController
        {
            if (!_controllers.Contains(controller)) _controllers.Add(controller);
            _queries[controller] = () => _manager.GetController<T>();
            return controller;
        }

        private static Exception Capture(Action action)
        {
            try { action(); }
            catch (Exception exception) { return exception; }
            return null;
        }

        private static IEnumerator Wait(Func<bool> predicate)
        {
            for (int frame = 0; frame < 120 && !predicate(); frame++) yield return null;
            Assert.That(predicate(), Is.True, "The lifecycle operation did not complete within 120 frames.");
        }

        private static void Before<T>(ProbeController<T> controller, string earlier, string later)
            where T : ProbeController<T>, new()
        {
            int first = controller.Events.IndexOf(earlier);
            int second = controller.Events.IndexOf(later);
            Assert.That(first, Is.GreaterThanOrEqualTo(0), earlier + " was not dispatched.");
            Assert.That(second, Is.GreaterThan(first), earlier + " must precede " + later);
        }

        public interface IProbe { void Reset(); }

        public abstract class ProbeController<T> : Controller<T>, IProbe where T : ProbeController<T>, new()
        {
            public readonly List<string> Events = new();
            public readonly List<bool> Activations = new();
            public readonly ProbeComponent Component = new();
            public Action EnterAction, AfterAction, ExitAction, UpdateAction;
            public Action<bool> ActiveAction;
            public TaskCompletionSource<bool> EnterGate, ExitGate;
            public int Creates, Adds, Enters, Afters, Removes, Exits, Updates, Lates, Destroys;
            public bool OwnerRegisteredAtCreate, EnteredAtEnter, ActiveAtEnter;
            public bool UpdateWhenInactive;
            protected override bool UpdateEnabled => UpdateWhenInactive ? IsEnter : base.UpdateEnabled;

            protected override void OnCreate()
            {
                Creates++;
                OwnerRegisteredAtCreate = ReferenceEquals(Component.Controller, this);
                Events.Add("controller.create");
            }
            protected override void OnAddListeners() { Adds++; Events.Add("controller.add"); }
            protected override async ETask OnEnterAsync()
            {
                Enters++;
                EnteredAtEnter = IsEnter;
                ActiveAtEnter = IsActive;
                Events.Add("controller.enter");
                EnterAction?.Invoke();
                if (EnterGate != null) await EnterGate.Task;
            }
            protected override ETask OnAfterEnterAsync()
            {
                Afters++;
                Events.Add("controller.after");
                AfterAction?.Invoke();
                return ETask.CompletedTask;
            }
            protected override void OnRemoveListeners() { Removes++; Events.Add("controller.remove"); }
            protected override async ETask OnExitAsync() { Exits++; Events.Add("controller.exit"); ExitAction?.Invoke(); if (ExitGate != null) await ExitGate.Task; }
            protected override void OnSetActive(bool active) { Activations.Add(active); ActiveAction?.Invoke(active); }
            protected override void OnUpdate() { Updates++; UpdateAction?.Invoke(); }
            protected override void OnLateUpdate() { Lates++; }
            protected override void OnDestroy() { Destroys++; Events.Add("controller.destroy"); }

            void IProbe.Reset()
            {
                EnterAction = AfterAction = ExitAction = UpdateAction = null;
                ActiveAction = null;
                EnterGate?.TrySetResult(true);
                ExitGate?.TrySetResult(true);
                Component.AfterGate?.TrySetResult(true);
                Component.ExitGate?.TrySetResult(true);
                EnterGate = ExitGate = null;
                Component.AfterGate = null;
                Component.ExitGate = null;
                if (this is ParameterController parameters) parameters.ParametersAction = null;
            }
        }

        public sealed class First : ProbeController<First> { }
        public sealed class Second : ProbeController<Second> { }

        public sealed class ExplicitParameterController : Controller<ExplicitParameterController>, ITParams<int>
        {
            private int _value;
            ref readonly int ITParams<int>.T1 => ref _value;
            public int ValueAtEnter;
            void ITParams<int>.SetParams(in int value) => _value = value;
            void ITParams.SetParams(object[] values) => throw new NotSupportedException();
            protected override ETask OnEnterAsync() { ValueAtEnter = _value; return ETask.CompletedTask; }
        }

        public sealed class ParameterController : ProbeController<ParameterController>, ITParams<int>
        {
            private int _value;
            public ref readonly int T1 => ref _value;
            public int ParameterSets, Defaults, ValueAtEnter;
            public Action ParametersAction;
            public void SetParams(in int value) { ParameterSets++; _value = value; ParametersAction?.Invoke(); }
            public void SetParamsDefault() { Defaults++; _value = -1; }
            public void SetParams(object[] values) => throw new NotSupportedException();
            protected override ETask OnEnterAsync() { ValueAtEnter = _value; return base.OnEnterAsync(); }
        }

        public sealed class TwoParameters : ProbeController<TwoParameters>, ITParams<int, string>
        {
            private int _number;
            private string _text;
            public ref readonly int T1 => ref _number;
            public ref readonly string T2 => ref _text;
            public string ValuesAtEnter;
            public void SetParams(in int number, in string text) { _number = number; _text = text; }
            public void SetParams(object[] values) => throw new NotSupportedException();
            protected override ETask OnEnterAsync() { ValuesAtEnter = _number + ":" + _text; return base.OnEnterAsync(); }
        }

        public sealed class ThreeParameters : ProbeController<ThreeParameters>, ITParams<int, string, bool>
        {
            private int _number;
            private string _text;
            private bool _enabled;
            public ref readonly int T1 => ref _number;
            public ref readonly string T2 => ref _text;
            public ref readonly bool T3 => ref _enabled;
            public string ValuesAtEnter;
            public void SetParams(in int number, in string text, in bool enabled)
            { _number = number; _text = text; _enabled = enabled; }
            public void SetParams(object[] values) => throw new NotSupportedException();
            protected override ETask OnEnterAsync() { ValuesAtEnter = _number + ":" + _text + ":" + _enabled; return base.OnEnterAsync(); }
        }

        public sealed class CreationController : ProbeController<CreationController>
        {
            public static int Creations;
            public static bool FailCreate;
            public static Action CreateAction;
            protected override void OnCreate()
            {
                Creations++;
                CreateAction?.Invoke();
                if (FailCreate) throw new InvalidOperationException("creation failed");
                base.OnCreate();
            }
        }

        public sealed class ProbeComponent : ControllerComponent
        {
            public readonly List<bool> Activations = new();
            public int Creates, Adds, Enters, Removes, Exits, Updates, Destroys;
            public TaskCompletionSource<bool> AfterGate, ExitGate;
            private List<string> Events
            {
                get
                {
                    if (Controller is First first) return first.Events;
                    if (Controller is Second second) return second.Events;
                    if (Controller is ParameterController parameters) return parameters.Events;
                    if (Controller is TwoParameters two) return two.Events;
                    if (Controller is ThreeParameters three) return three.Events;
                    return ((CreationController)Controller).Events;
                }
            }
            protected override void OnCreate() { Creates++; Events.Add("component.create"); }
            protected override void OnAddListeners() { Adds++; Events.Add("component.add"); }
            protected override ETask OnEnterAsync() { Enters++; Events.Add("component.enter"); return ETask.CompletedTask; }
            protected override async ETask OnAfterEnterAsync() { Events.Add("component.after"); if (AfterGate != null) await AfterGate.Task; }
            protected override void OnRemoveListeners() { Removes++; Events.Add("component.remove"); }
            protected override async ETask OnExitAsync() { Exits++; Events.Add("component.exit"); if (ExitGate != null) await ExitGate.Task; }
            protected override void OnUpdate() { Updates++; }
            protected override void OnSetActive(bool active) { Activations.Add(active); }
            protected override void OnDestroy() { Destroys++; Events.Add("component.destroy"); }
        }

        private sealed class QuietDebugger : IDebugger
        {
            public void Log(string message) { }
            public void LogWarning(string message) { }
            public void LogError(string message) { }
            public void LogException(Exception exception) { }
        }
    }
}
