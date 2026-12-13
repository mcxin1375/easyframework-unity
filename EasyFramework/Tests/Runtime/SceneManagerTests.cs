using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;

namespace EasyFramework.Tests
{
    public class SceneManagerTests
    {
        private SceneManager _manager;
        private FieldInfo _instanceField;
        private object _previousManager;
        private IDebugger _previousDebugger;
        private RecordingDebugger _debugger;

        [SetUp]
        public void Setup()
        {
            _instanceField = typeof(Singleton<SceneManager>).GetField("_instance", BindingFlags.NonPublic | BindingFlags.Static);
            _previousManager = _instanceField.GetValue(null);
            _manager = new SceneManager();
            _instanceField.SetValue(null, _manager);
            _previousDebugger = FDebug.Debugger;
            _debugger = new RecordingDebugger();
            FDebug.Debugger = _debugger;
        }

        [TearDown]
        public void Cleanup()
        {
            _instanceField.SetValue(null, _previousManager);
            FDebug.Debugger = _previousDebugger;
        }

        [Test]
        public void Instance_AndQueriesReuseOneSceneAcrossExitAndReenter()
        {
            Assert.That(_manager.GetScene<First>(), Is.Null);
            Assert.That(_manager.HasEnter<First>(), Is.False);
            var scene = First.Instance;
            Assert.That(First.Instance, Is.SameAs(scene));
            Assert.That(_manager.GetScene<First>(), Is.SameAs(scene));
            Assert.That(scene.Creates, Is.EqualTo(1));
            Assert.That(_manager.EnterAsync<First>().GetAwaiter().GetResult(), Is.SameAs(scene));
            _manager.ExitAsync<First>().GetAwaiter().GetResult();
            Assert.That(_manager.EnterAsync<First>().GetAwaiter().GetResult(), Is.SameAs(scene));
            Assert.That(scene.Creates, Is.EqualTo(1));
            Assert.That(scene.Adds, Is.EqualTo(2));
            Assert.That(scene.Removes, Is.EqualTo(1));
            Assert.That(_manager.ActiveScene, Is.SameAs(scene));
        }

        [Test]
        public void Instance_DoesNotKeepASeparateStaticCache()
        {
            var original = First.Instance;
            _manager.Destroy<First>();
            var replacement = First.Instance;
            Assert.That(replacement, Is.Not.SameAs(original));
            Assert.That(_manager.GetScene<First>(), Is.SameAs(replacement));
        }

        [Test]
        public void DifferentScenes_EnterConcurrentlyAndUpdateWhileEntering()
        {
            var first = First.Instance;
            var second = Second.Instance;
            first.EnterGate = new ETaskCompletionSource();
            second.EnterGate = new ETaskCompletionSource();
            var firstEnter = _manager.EnterAsync<First>();
            var secondEnter = _manager.EnterAsync<Second>();
            Assert.That(firstEnter.Status, Is.EqualTo(ETaskStatus.Pending));
            Assert.That(secondEnter.Status, Is.EqualTo(ETaskStatus.Pending));
            Assert.That(_manager.EnterList, Is.EqualTo(new IScene[] { first, second }));
            Assert.That(_manager.ActiveScene, Is.SameAs(second));
            ((IFrameworkTick)_manager).OnUpdate();
            Assert.That(first.Updates, Is.Zero);
            Assert.That(second.Updates, Is.EqualTo(1));
            first.EnterGate.SetResult();
            second.EnterGate.SetResult();
            Assert.That(firstEnter.GetAwaiter().GetResult(), Is.SameAs(first));
            Assert.That(secondEnter.GetAwaiter().GetResult(), Is.SameAs(second));
        }

        [Test]
        public void EnterExitEnter_CancelsPendingExitAndFinishesBothEnterEvents()
        {
            var scene = First.Instance;
            scene.EnterGate = new ETaskCompletionSource();
            int entered = 0;
            scene.OnEnterEvent += () => entered++;
            var first = _manager.EnterAsync<First>();
            var skippedExit = _manager.ExitAsync<First>();
            var latestEnter = _manager.EnterAsync<First>();
            Assert.That(skippedExit.Status, Is.EqualTo(ETaskStatus.Canceled));
            Assert.Throws<OperationCanceledException>(() => skippedExit.GetAwaiter().GetResult());
            Assert.That(scene.Enters, Is.EqualTo(1));
            Assert.That(scene.Exits, Is.Zero);
            Assert.That(_debugger.Warnings, Has.Some.Contains("Exit").And.Contains("Enter"));
            Assert.That(_debugger.Warnings[0], Does.Contain(typeof(First).FullName));
            var gate = scene.EnterGate;
            scene.EnterGate = null;
            gate.SetResult();
            Assert.That(first.GetAwaiter().GetResult(), Is.SameAs(scene));
            Assert.That(latestEnter.GetAwaiter().GetResult(), Is.SameAs(scene));
            Assert.That(scene.Enters, Is.EqualTo(2));
            Assert.That(scene.Afters, Is.EqualTo(2));
            Assert.That(entered, Is.EqualTo(2));
            Assert.That(scene.Adds, Is.EqualTo(1));
            Assert.That(scene.IsActive, Is.True);
        }

        [Test]
        public void MultiplePendingRequests_OnlyTheLastOneRuns()
        {
            var scene = First.Instance;
            scene.EnterGate = new ETaskCompletionSource();
            var initial = _manager.EnterAsync<First>();
            var enter1 = _manager.EnterAsync<First>();
            var enter2 = _manager.EnterAsync<First>();
            var exit = _manager.ExitAsync<First>();
            Assert.That(enter1.Status, Is.EqualTo(ETaskStatus.Canceled));
            Assert.That(enter2.Status, Is.EqualTo(ETaskStatus.Canceled));
            Assert.Throws<OperationCanceledException>(() => enter1.GetAwaiter().GetResult());
            Assert.Throws<OperationCanceledException>(() => enter2.GetAwaiter().GetResult());
            scene.EnterGate.SetResult();
            initial.GetAwaiter().GetResult();
            exit.GetAwaiter().GetResult();
            Assert.That(scene.Enters, Is.EqualTo(1));
            Assert.That(scene.Afters, Is.EqualTo(1));
            Assert.That(scene.Exits, Is.EqualTo(1));
            Assert.That(_debugger.Warnings.Count, Is.EqualTo(2));
            Assert.That(_manager.EnterList, Is.Empty);
        }

        [Test]
        public void Reenter_DelaysParametersUntilStartAndPromotesWithoutRebinding()
        {
            var scene = ParameterScene.Instance;
            scene.EnterGate = new ETaskCompletionSource();
            var first = _manager.EnterAsync<ParameterScene, int>(11);
            var second = _manager.EnterAsync<Second>();
            var refresh = _manager.EnterAsync<ParameterScene, int>(23);
            Assert.That(scene.Value, Is.EqualTo(11));
            Assert.That(scene.ParameterSets, Is.EqualTo(1));
            Assert.That(_manager.ActiveScene, Is.SameAs(Second.Instance));
            var gate = scene.EnterGate;
            scene.EnterGate = null;
            gate.SetResult();
            first.GetAwaiter().GetResult();
            second.GetAwaiter().GetResult();
            refresh.GetAwaiter().GetResult();
            Assert.That(scene.Value, Is.EqualTo(23));
            Assert.That(scene.ValuesAtEnter, Is.EqualTo(new[] { 11, 23 }));
            Assert.That(scene.Adds, Is.EqualTo(1));
            Assert.That(scene.Exits, Is.Zero);
            Assert.That(_manager.EnterList, Is.EqualTo(new IScene[] { Second.Instance, scene }));
        }

        [Test]
        public void ParameterFailure_FaultsOnlyItsRequestWithoutMovingTheSceneOrRetrying()
        {
            var scene = ParameterScene.Instance;
            var failure = new InvalidOperationException("parameter failure");
            scene.ParameterError = failure;
            var failed = _manager.EnterAsync<ParameterScene, int>(7);
            Assert.That(failed.Status, Is.EqualTo(ETaskStatus.Faulted));
            Assert.That(Assert.Throws<InvalidOperationException>(() => failed.GetAwaiter().GetResult()), Is.SameAs(failure));
            Assert.That(scene.Value, Is.EqualTo(7));
            Assert.That(scene.Enters, Is.Zero);
            Assert.That(_manager.EnterList, Is.Empty);
            scene.ParameterError = null;
            _manager.EnterAsync<ParameterScene, int>(9).GetAwaiter().GetResult();
            Assert.That(scene.ValuesAtEnter, Is.EqualTo(new[] { 9 }));
        }

        [Test]
        public void DefaultParameters_AreDelayedAndTheirFailureIsReportedWithoutMovingTheScene()
        {
            var scene = ParameterScene.Instance;
            scene.EnterGate = new ETaskCompletionSource();
            var first = _manager.EnterAsync<ParameterScene, int>(4);
            var other = _manager.EnterAsync<Second>().GetAwaiter().GetResult();
            var failure = new InvalidOperationException("default failure");
            scene.DefaultError = failure;
            var refresh = _manager.EnterAsync<ParameterScene>();
            Assert.That(scene.Defaults, Is.Zero);
            scene.EnterGate.SetResult();
            first.GetAwaiter().GetResult();
            Assert.That(Assert.Throws<InvalidOperationException>(() => refresh.GetAwaiter().GetResult()), Is.SameAs(failure));
            Assert.That(scene.Defaults, Is.EqualTo(1));
            Assert.That(scene.Enters, Is.EqualTo(1));
            Assert.That(_manager.EnterList, Is.EqualTo(new IScene[] { scene, other }));
            Assert.That(_manager.ActiveScene, Is.SameAs(other));
        }

        [Test]
        public void PendingParameters_KeepTheSuppliedReferenceUntilTheEnterStarts()
        {
            var scene = ReferenceScene.Instance;
            scene.EnterGate = new ETaskCompletionSource();
            var initial = _manager.EnterAsync<ReferenceScene>();
            var value = new ReferenceValue { Number = 1 };
            var pending = _manager.EnterAsync<ReferenceScene, ReferenceValue>(value);
            value.Number = 2;
            Assert.That(scene.Value, Is.Null);
            var gate = scene.EnterGate;
            scene.EnterGate = null;
            gate.SetResult();
            initial.GetAwaiter().GetResult();
            pending.GetAwaiter().GetResult();
            Assert.That(scene.Value, Is.SameAs(value));
            Assert.That(scene.Value.Number, Is.EqualTo(2));
        }

        [Test]
        public void ParameterPools_ReturnObjectsOnApplyReplacementAndSetterFailure()
        {
            var typedPool = ObjectPool<TParamsObject<int>>.Shared;
            var defaultPool = ObjectPool<TParamsObject>.Shared;
            typedPool.Clear();
            defaultPool.Clear();
            var scene = ParameterScene.Instance;
            scene.EnterGate = new ETaskCompletionSource();
            var initial = _manager.EnterAsync<ParameterScene, int>(1);
            Assert.That(typedPool.PooledCount, Is.EqualTo(1));

            var replacedTyped = _manager.EnterAsync<ParameterScene, int>(2);
            Assert.That(typedPool.PooledCount, Is.Zero);
            var replacedDefault = _manager.EnterAsync<ParameterScene>();
            Assert.That(typedPool.PooledCount, Is.EqualTo(1));
            Assert.That(defaultPool.PooledCount, Is.Zero);
            var latest = _manager.EnterAsync<ParameterScene, int>(3);
            Assert.That(defaultPool.PooledCount, Is.EqualTo(1));
            Assert.That(typedPool.PooledCount, Is.Zero);
            Assert.That(replacedTyped.Status, Is.EqualTo(ETaskStatus.Canceled));
            Assert.That(replacedDefault.Status, Is.EqualTo(ETaskStatus.Canceled));

            var gate = scene.EnterGate;
            scene.EnterGate = null;
            gate.SetResult();
            initial.GetAwaiter().GetResult();
            latest.GetAwaiter().GetResult();
            Assert.Throws<OperationCanceledException>(() => replacedTyped.GetAwaiter().GetResult());
            Assert.Throws<OperationCanceledException>(() => replacedDefault.GetAwaiter().GetResult());
            Assert.That(scene.ValuesAtEnter, Is.EqualTo(new[] { 1, 3 }));
            Assert.That(typedPool.PooledCount, Is.EqualTo(1));

            scene.ParameterError = new InvalidOperationException("typed failure");
            var failedTyped = _manager.EnterAsync<ParameterScene, int>(4);
            Assert.That(typedPool.PooledCount, Is.EqualTo(1));
            Assert.That(Assert.Throws<InvalidOperationException>(() => failedTyped.GetAwaiter().GetResult()), Is.SameAs(scene.ParameterError));
            scene.DefaultError = new InvalidOperationException("default failure");
            var failedDefault = _manager.EnterAsync<ParameterScene>();
            Assert.That(defaultPool.PooledCount, Is.EqualTo(1));
            Assert.That(Assert.Throws<InvalidOperationException>(() => failedDefault.GetAwaiter().GetResult()), Is.SameAs(scene.DefaultError));
        }

        [Test]
        public void AllParameterOverloads_UseTheirPools()
        {
            ObjectPool<TParamsObject>.Shared.Clear();
            ObjectPool<TParamsObject<int>>.Shared.Clear();
            ObjectPool<TParamsObject<int, string>>.Shared.Clear();
            ObjectPool<TParamsObject<int, string, bool>>.Shared.Clear();
            _manager.EnterAsync<CustomSceneTests.CustomScene>().GetAwaiter().GetResult();
            _manager.EnterAsync<CustomSceneTests.CustomScene, int>(1).GetAwaiter().GetResult();
            _manager.EnterAsync<CustomSceneTests.CustomScene, int, string>(2, "room").GetAwaiter().GetResult();
            _manager.EnterAsync<CustomSceneTests.CustomScene, int, string, bool>(3, "game", true).GetAwaiter().GetResult();
            Assert.That(ObjectPool<TParamsObject>.Shared.PooledCount, Is.EqualTo(1));
            Assert.That(ObjectPool<TParamsObject<int>>.Shared.PooledCount, Is.EqualTo(1));
            Assert.That(ObjectPool<TParamsObject<int, string>>.Shared.PooledCount, Is.EqualTo(1));
            Assert.That(ObjectPool<TParamsObject<int, string, bool>>.Shared.PooledCount, Is.EqualTo(1));
        }

        [Test]
        public void PendingStructParameters_CopyTheValueButKeepNestedReferences()
        {
            var scene = StructScene.Instance;
            scene.EnterGate = new ETaskCompletionSource();
            var initial = _manager.EnterAsync<StructScene>();
            var reference = new ReferenceValue { Number = 1 };
            var value = new StructValue { Number = 7, Reference = reference };
            var pending = _manager.EnterAsync<StructScene, StructValue>(in value);
            value.Number = 8;
            reference.Number = 2;
            var gate = scene.EnterGate;
            scene.EnterGate = null;
            gate.SetResult();
            initial.GetAwaiter().GetResult();
            pending.GetAwaiter().GetResult();
            Assert.That(scene.Value.Number, Is.EqualTo(7));
            Assert.That(scene.Value.Reference, Is.SameAs(reference));
            Assert.That(scene.Value.Reference.Number, Is.EqualTo(2));
        }

        [Test]
        public void EnterRequest_ReusesAwaiterOnlyAfterItsResultIsConsumed()
        {
            TickTasks();
            var first = _manager.EnterAsync<ParameterScene>();
            var source = GetSource(first);
            Assert.That(source, Is.InstanceOf<ETask.TaskAwaiter<ParameterScene>>());
            ClearPool(source);
            TickTasks();
            Assert.That(GetPoolCount(source), Is.Zero);
            first.GetAwaiter().GetResult();
            TickTasks();
            Assert.That(GetPoolCount(source), Is.EqualTo(1));

            var scene = ParameterScene.Instance;
            scene.ParameterError = new InvalidOperationException("parameter failure");
            var failed = _manager.EnterAsync<ParameterScene, int>(5);
            Assert.That(GetSource(failed), Is.SameAs(source));
            Assert.Throws<InvalidOperationException>(() => first.GetAwaiter().GetResult());
            Assert.That(Assert.Throws<InvalidOperationException>(() => failed.GetAwaiter().GetResult()), Is.SameAs(scene.ParameterError));
            TickTasks();
            Assert.That(GetPoolCount(source), Is.EqualTo(1));

            scene.ParameterError = null;
            scene.EnterGate = new ETaskCompletionSource();
            var running = _manager.EnterAsync<ParameterScene>();
            var canceled = _manager.EnterAsync<ParameterScene, int>(6);
            var canceledSource = GetSource(canceled);
            var exit = _manager.ExitAsync<ParameterScene>();
            Assert.Throws<OperationCanceledException>(() => canceled.GetAwaiter().GetResult());
            TickTasks();
            var replacement = _manager.EnterAsync<ParameterScene, int>(7);
            Assert.That(GetSource(replacement), Is.SameAs(canceledSource));
            Assert.Throws<OperationCanceledException>(() => exit.GetAwaiter().GetResult());
            var gate = scene.EnterGate;
            scene.EnterGate = null;
            gate.SetResult();
            running.GetAwaiter().GetResult();
            replacement.GetAwaiter().GetResult();
            Assert.That(scene.Value, Is.EqualTo(7));
        }

        [Test]
        public void RepeatedExit_UsesPooledIndependentAwaitersAndPreservesCallbackOrder()
        {
            TickTasks();
            var scene = _manager.EnterAsync<First>().GetAwaiter().GetResult();
            scene.ExitGate = new ETaskCompletionSource();
            var first = _manager.ExitAsync<First>();
            var second = _manager.ExitAsync<First>();
            var third = _manager.ExitAsync<First>();
            var firstSource = GetSource(first);
            var secondSource = GetSource(second);
            var thirdSource = GetSource(third);
            Assert.That(firstSource, Is.InstanceOf<ETask.TaskAwaiter>());
            Assert.That(secondSource, Is.Not.SameAs(firstSource));
            Assert.That(thirdSource, Is.Not.SameAs(secondSource));
            ClearPool(firstSource);
            var order = new List<int>();
            ETask<First> reenter = default;
            first.GetAwaiter().OnCompleted(() =>
            {
                first.GetAwaiter().GetResult();
                TickTasks();
                order.Add(1);
                reenter = _manager.EnterAsync<First>();
            });
            second.GetAwaiter().OnCompleted(() => { second.GetAwaiter().GetResult(); order.Add(2); });
            third.GetAwaiter().OnCompleted(() => { third.GetAwaiter().GetResult(); order.Add(3); });
            scene.ExitGate.SetResult();
            Assert.That(order, Is.EqualTo(new[] { 1, 2, 3 }));
            Assert.That(reenter.GetAwaiter().GetResult(), Is.SameAs(scene));
            Assert.That(scene.Exits, Is.EqualTo(1));
            TickTasks();
            Assert.That(GetPoolCount(firstSource), Is.EqualTo(3));
            scene.ExitGate = null;
            var reused = _manager.ExitAsync<First>();
            Assert.That(GetSource(reused), Is.SameAs(firstSource).Or.SameAs(secondSource).Or.SameAs(thirdSource));
            reused.GetAwaiter().GetResult();
        }

        private static object GetSource<T>(ETask<T> task) =>
            typeof(ETask<T>).GetField("_source", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(task);

        private static object GetSource(ETask task) =>
            typeof(ETask).GetField("_source", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(task);

        private static object GetPool(object source) =>
            typeof(ObjectPool<>).MakeGenericType(source.GetType()).GetProperty("Shared").GetValue(null);

        private static void ClearPool(object source) => GetPool(source).GetType().GetMethod("Clear").Invoke(GetPool(source), null);

        private static int GetPoolCount(object source) => (int)GetPool(source).GetType().GetProperty("PooledCount").GetValue(GetPool(source));

        private static void TickTasks() => typeof(ETask).GetMethod("Tick", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null);

        [Test]
        public void PendingExit_WaitsForComponentAfterEnterAndBothCompletionEvents()
        {
            var scene = First.Instance;
            scene.Component.AfterGate = new ETaskCompletionSource();
            var events = new List<string>();
            scene.OnEnterEvent += () => events.Add("enter");
            scene.OnExitEvent += () => events.Add("exit");
            var entering = _manager.EnterAsync<First>();
            var exiting = _manager.ExitAsync<First>();
            Assert.That(scene.Exits, Is.Zero);
            Assert.That(events, Is.Empty);
            scene.Component.AfterGate.SetResult();
            entering.GetAwaiter().GetResult();
            exiting.GetAwaiter().GetResult();
            Assert.That(events, Is.EqualTo(new[] { "enter", "exit" }));
            Assert.That(scene.Component.Enters, Is.EqualTo(1));
            Assert.That(scene.Component.Exits, Is.EqualTo(1));
        }

        [Test]
        public void RepeatedExit_JoinsRunningExitAndCancelsAnOlderPendingEnter()
        {
            var scene = _manager.EnterAsync<First>().GetAwaiter().GetResult();
            scene.ExitGate = new ETaskCompletionSource();
            int exited = 0;
            scene.OnExitEvent += () => exited++;
            var firstExit = _manager.ExitAsync<First>();
            var skippedEnter = _manager.EnterAsync<First>();
            var secondExit = _manager.ExitAsync<First>();
            Assert.That(scene.Exits, Is.EqualTo(1));
            Assert.That(skippedEnter.Status, Is.EqualTo(ETaskStatus.Canceled));
            Assert.Throws<OperationCanceledException>(() => skippedEnter.GetAwaiter().GetResult());
            Assert.That(firstExit.Status, Is.EqualTo(ETaskStatus.Pending));
            Assert.That(secondExit.Status, Is.EqualTo(ETaskStatus.Pending));
            ((IFrameworkTick)_manager).OnUpdate();
            Assert.That(scene.Updates, Is.Zero);
            scene.ExitGate.SetResult();
            firstExit.GetAwaiter().GetResult();
            secondExit.GetAwaiter().GetResult();
            _manager.ExitAsync<First>().GetAwaiter().GetResult();
            Assert.That(scene.Exits, Is.EqualTo(1));
            Assert.That(exited, Is.EqualTo(1));
            Assert.That(_manager.ActiveScene, Is.Null);
        }

        [Test]
        public void ActivationCallbacks_CompleteOldAndNewNotificationsBeforeReentrantRequests()
        {
            var first = _manager.EnterAsync<First>().GetAwaiter().GetResult();
            var second = Second.Instance;
            var third = Third.Instance;
            var notifications = new List<string>();
            ETask<Third> nested = default;
            first.ActiveAction = active =>
            {
                notifications.Add("first:" + active);
                if (!active) nested = _manager.EnterAsync<Third>();
            };
            second.ActiveAction = active => notifications.Add("second:" + active);
            third.ActiveAction = active => notifications.Add("third:" + active);
            _manager.EnterAsync<Second>().GetAwaiter().GetResult();
            nested.GetAwaiter().GetResult();
            Assert.That(notifications, Is.EqualTo(new[] { "first:False", "second:True", "second:False", "third:True" }));
            Assert.That(_manager.ActiveScene, Is.SameAs(third));
            Assert.That(_manager.EnterList, Is.EqualTo(new IScene[] { first, second, third }));
        }

        [Test]
        public void ActivationFailure_IsLoggedAndDoesNotSuppressNextNotificationOrEnter()
        {
            var first = _manager.EnterAsync<First>().GetAwaiter().GetResult();
            var second = Second.Instance;
            var failure = new InvalidOperationException("inactive failure");
            first.ActiveAction = active => { if (!active) throw failure; };
            _manager.EnterAsync<Second>().GetAwaiter().GetResult();
            Assert.That(_debugger.Exceptions, Does.Contain(failure));
            Assert.That(second.Activations, Is.EqualTo(new[] { true }));
            Assert.That(second.Enters, Is.EqualTo(1));
            Assert.That(_manager.ActiveScene, Is.SameAs(second));
        }

        [TestCase("scene listeners")]
        [TestCase("component listeners")]
        [TestCase("scene enter")]
        [TestCase("component enter")]
        [TestCase("scene after enter")]
        [TestCase("component after enter")]
        [TestCase("enter event")]
        public void EnterFailure_PropagatesOriginalExceptionAndPreservesMembership(string stage)
        {
            var scene = First.Instance;
            var failure = new InvalidOperationException(stage);
            Action fail = () => throw failure;
            switch (stage)
            {
                case "scene listeners": scene.AddAction = fail; break;
                case "component listeners": scene.Component.AddAction = fail; break;
                case "scene enter": scene.EnterAction = fail; break;
                case "component enter": scene.Component.EnterAction = fail; break;
                case "scene after enter": scene.AfterAction = fail; break;
                case "component after enter": scene.Component.AfterAction = fail; break;
                case "enter event": scene.OnEnterEvent += fail; break;
            }

            var entering = _manager.EnterAsync<First>();
            Assert.That(entering.Status, Is.EqualTo(ETaskStatus.Faulted));
            Assert.That(Assert.Throws<InvalidOperationException>(() => entering.GetAwaiter().GetResult()), Is.SameAs(failure));
            Assert.That(_debugger.Exceptions, Is.Empty);
            Assert.That(scene.IsEnter, Is.True);
            Assert.That(_manager.ActiveScene, Is.SameAs(scene));

            _manager.ExitAsync<First>().GetAwaiter().GetResult();
            Assert.That(scene.IsEnter, Is.False);
        }

        [Test]
        public void AsyncEnterFailure_PropagatesAndDoesNotBlockPendingEnter()
        {
            var scene = First.Instance;
            var gate = new ETaskCompletionSource();
            scene.EnterGate = gate;
            var entering = _manager.EnterAsync<First>();
            var pending = _manager.EnterAsync<First>();
            var failure = new InvalidOperationException("async enter failure");
            scene.EnterGate = null;
            gate.SetException(failure);

            Assert.That(entering.Status, Is.EqualTo(ETaskStatus.Faulted));
            Assert.That(Assert.Throws<InvalidOperationException>(() => entering.GetAwaiter().GetResult()), Is.SameAs(failure));
            Assert.That(pending.GetAwaiter().GetResult(), Is.SameAs(scene));
            Assert.That(scene.Enters, Is.EqualTo(2));
            Assert.That(scene.Afters, Is.EqualTo(1));
            Assert.That(_manager.ActiveScene, Is.SameAs(scene));
        }

        [Test]
        public void EnterCancellation_IsPropagatedToTheCaller()
        {
            var scene = First.Instance;
            var cancellation = new OperationCanceledException("enter canceled");
            scene.EnterAction = () => throw cancellation;

            var entering = _manager.EnterAsync<First>();
            Assert.That(entering.Status, Is.EqualTo(ETaskStatus.Canceled));
            Assert.That(Assert.Throws<OperationCanceledException>(() => entering.GetAwaiter().GetResult()), Is.SameAs(cancellation));
        }

        [Test]
        public void ForgottenEnterFailure_IsReportedToTheUnobservedExceptionHandler()
        {
            var scene = First.Instance;
            var failure = new InvalidOperationException("enter failure");
            scene.EnterAction = () => throw failure;
            Exception observed = null;
            Action<Exception> handler = error => observed = error;
            EVoidScheduler.UnobservedTaskException += handler;
            try
            {
                _manager.EnterAsync<First>().Forget();
                Assert.That(observed, Is.SameAs(failure));
                Assert.That(_debugger.Exceptions, Is.Empty);
            }
            finally { EVoidScheduler.UnobservedTaskException -= handler; }
        }

        [Test]
        public void ExitFailure_IsLoggedAndCommittedMembershipIsPreserved()
        {
            var scene = _manager.EnterAsync<First>().GetAwaiter().GetResult();
            var failure = new InvalidOperationException("exit failure");
            scene.ExitAction = () => throw failure;
            _manager.ExitAsync<First>().GetAwaiter().GetResult();
            Assert.That(scene.IsEnter, Is.False);
            Assert.That(_debugger.Exceptions, Is.EqualTo(new[] { failure }));
        }

        [Test]
        public void CreationFailure_DoesNotCacheAnIncompleteSceneAndAllowsRetry()
        {
            CreationScene.Fail = true;
            try
            {
                Assert.Throws<InvalidOperationException>(() => _manager.EnterAsync<CreationScene>());
                Assert.That(_manager.GetScene<CreationScene>(), Is.Null);
                CreationScene.Fail = false;
                var scene = _manager.EnterAsync<CreationScene>().GetAwaiter().GetResult();
                Assert.That(_manager.GetScene<CreationScene>(), Is.SameAs(scene));
                Assert.That(scene.IsEnter, Is.True);
            }
            finally { CreationScene.Fail = false; }
        }

        [Test]
        public void ExitAll_StartsFromFirstAndWaitsForConcurrentExits()
        {
            var first = _manager.EnterAsync<First>().GetAwaiter().GetResult();
            var second = _manager.EnterAsync<Second>().GetAwaiter().GetResult();
            first.ExitGate = new ETaskCompletionSource();
            second.ExitGate = new ETaskCompletionSource();
            var order = new List<string>();
            first.ExitAction = () => order.Add("first");
            second.ExitAction = () => order.Add("second");
            var all = _manager.ExitAllAsync();
            Assert.That(order, Is.EqualTo(new[] { "first", "second" }));
            Assert.That(first.Activations, Is.EqualTo(new[] { true, false }));
            Assert.That(second.Activations, Is.EqualTo(new[] { true, false }));
            Assert.That(_manager.EnterList, Is.Empty);
            first.ExitGate.SetResult();
            Assert.That(all.Status, Is.EqualTo(ETaskStatus.Pending));
            second.ExitGate.SetResult();
            all.GetAwaiter().GetResult();
        }

        [Test]
        public void ExitAll_DuringEnterKeepsItRunningAndFollowsNormalActivation()
        {
            var first = First.Instance;
            first.EnterGate = new ETaskCompletionSource();
            var entering = _manager.EnterAsync<First>();
            var second = _manager.EnterAsync<Second>().GetAwaiter().GetResult();
            var all = _manager.ExitAllAsync();
            Assert.That(first.Exits, Is.Zero);
            Assert.That(second.Exits, Is.EqualTo(1));
            Assert.That(_manager.ActiveScene, Is.SameAs(first));
            Assert.That(first.Activations, Is.EqualTo(new[] { true, false, true }));
            first.EnterGate.SetResult();
            entering.GetAwaiter().GetResult();
            all.GetAwaiter().GetResult();
            Assert.That(first.Afters, Is.EqualTo(1));
            Assert.That(first.Exits, Is.EqualTo(1));
            Assert.That(_manager.EnterList, Is.Empty);
        }

        [Test]
        public void ExitAll_ReentrantEnterBeforeLaterBatchExitUsesActualRequestOrder()
        {
            var first = _manager.EnterAsync<First>().GetAwaiter().GetResult();
            var second = _manager.EnterAsync<Second>().GetAwaiter().GetResult();
            first.ExitAction = () => _manager.EnterAsync<Second>().GetAwaiter().GetResult();
            _manager.ExitAllAsync().GetAwaiter().GetResult();
            Assert.That(second.Enters, Is.EqualTo(2));
            Assert.That(second.Exits, Is.EqualTo(1));
            Assert.That(_manager.EnterList, Is.Empty);
        }

        [Test]
        public void ExitAll_LaterBatchExitSupersedesReentrantPendingEnter()
        {
            var first = _manager.EnterAsync<First>().GetAwaiter().GetResult();
            var second = Second.Instance;
            second.EnterGate = new ETaskCompletionSource();
            var original = _manager.EnterAsync<Second>();
            ETask<Second> refresh = default;
            first.ExitAction = () => refresh = _manager.EnterAsync<Second>();
            var all = _manager.ExitAllAsync();
            Assert.That(refresh.Status, Is.EqualTo(ETaskStatus.Canceled));
            Assert.Throws<OperationCanceledException>(() => refresh.GetAwaiter().GetResult());
            Assert.That(all.Status, Is.EqualTo(ETaskStatus.Pending));
            second.EnterGate.SetResult();
            original.GetAwaiter().GetResult();
            all.GetAwaiter().GetResult();
            Assert.That(second.Enters, Is.EqualTo(1));
            Assert.That(second.Exits, Is.EqualTo(1));
            Assert.That(_manager.EnterList, Is.Empty);
        }

        [Test]
        public void ExitAll_WhenOnePendingExitIsSupersededWaitsForOtherExitThenCancels()
        {
            var first = First.Instance;
            first.EnterGate = new ETaskCompletionSource();
            var entering = _manager.EnterAsync<First>();
            var second = _manager.EnterAsync<Second>().GetAwaiter().GetResult();
            second.ExitGate = new ETaskCompletionSource();
            var all = _manager.ExitAllAsync();
            var latest = _manager.EnterAsync<First>();
            Assert.That(all.Status, Is.EqualTo(ETaskStatus.Pending));
            Assert.That(first.Exits, Is.Zero);
            second.ExitGate.SetResult();
            Assert.That(all.Status, Is.EqualTo(ETaskStatus.Canceled));
            Assert.Throws<OperationCanceledException>(() => all.GetAwaiter().GetResult());
            var gate = first.EnterGate;
            first.EnterGate = null;
            gate.SetResult();
            entering.GetAwaiter().GetResult();
            latest.GetAwaiter().GetResult();
            Assert.That(_manager.ActiveScene, Is.SameAs(first));
        }

        [Test]
        public void ExitAll_LogsEachExitFailureAndContinuesTheBatch()
        {
            var first = _manager.EnterAsync<First>().GetAwaiter().GetResult();
            var second = _manager.EnterAsync<Second>().GetAwaiter().GetResult();
            var firstError = new InvalidOperationException("first exit");
            var secondError = new InvalidOperationException("second exit");
            first.ExitAction = () => throw firstError;
            second.ExitAction = () => throw secondError;
            _manager.ExitAllAsync().GetAwaiter().GetResult();
            Assert.That(_debugger.Exceptions, Is.EqualTo(new[] { firstError, secondError }));
            Assert.That(first.Exits, Is.EqualTo(1));
            Assert.That(second.Exits, Is.EqualTo(1));
            Assert.That(_manager.EnterList, Is.Empty);
        }

        [Test]
        public void ExitAll_LogsExitEventFailureAndContinuesTheBatch()
        {
            var first = _manager.EnterAsync<First>().GetAwaiter().GetResult();
            var second = _manager.EnterAsync<Second>().GetAwaiter().GetResult();
            var failure = new InvalidOperationException("exit event");
            first.OnExitEvent += () => throw failure;
            _manager.ExitAllAsync().GetAwaiter().GetResult();
            Assert.That(_debugger.Exceptions, Is.EqualTo(new[] { failure }));
            Assert.That(first.Exits, Is.EqualTo(1));
            Assert.That(second.Exits, Is.EqualTo(1));
            Assert.That(_manager.EnterList, Is.Empty);
        }

        [Test]
        public void ExitAll_WaitsForAnAlreadyExitingSceneEvenWhenListIsEmpty()
        {
            var scene = _manager.EnterAsync<First>().GetAwaiter().GetResult();
            scene.ExitGate = new ETaskCompletionSource();
            var exiting = _manager.ExitAsync<First>();
            Assert.That(_manager.EnterList, Is.Empty);
            var all = _manager.ExitAllAsync();
            Assert.That(all.Status, Is.EqualTo(ETaskStatus.Pending));
            Assert.That(scene.Exits, Is.EqualTo(1));
            scene.ExitGate.SetResult();
            exiting.GetAwaiter().GetResult();
            all.GetAwaiter().GetResult();
            Assert.That(scene.Exits, Is.EqualTo(1));
        }

        [Test]
        public void CompletionEvent_CanSubmitAnotherOperationForTheSameScene()
        {
            var scene = First.Instance;
            ETask exit = default;
            scene.OnEnterEvent += () => exit = _manager.ExitAsync<First>();
            _manager.EnterAsync<First>().GetAwaiter().GetResult();
            exit.GetAwaiter().GetResult();
            Assert.That(scene.Enters, Is.EqualTo(1));
            Assert.That(scene.Exits, Is.EqualTo(1));
            Assert.That(_manager.EnterList, Is.Empty);
        }

        [Test]
        public void FrameSnapshot_RefreshSkipsLateUpdateAndInactiveSceneCanOptIn()
        {
            var first = _manager.EnterAsync<First>().GetAwaiter().GetResult();
            var second = _manager.EnterAsync<Second>().GetAwaiter().GetResult();
            first.UpdateWhenInactive = true;
            second.UpdateAction = () => { second.UpdateAction = null; _manager.EnterAsync<Second>().GetAwaiter().GetResult(); };
            var tick = (IFrameworkTick)_manager;
            tick.OnUpdate();
            tick.OnLateUpdate();
            Assert.That(first.Updates, Is.EqualTo(1));
            Assert.That(second.Updates, Is.EqualTo(1));
            Assert.That(second.Lates, Is.Zero);
            tick.OnUpdate();
            tick.OnLateUpdate();
            Assert.That(second.Lates, Is.EqualTo(1));
        }

        public abstract class Probe<T> : Scene<T> where T : Probe<T>, new()
        {
            public readonly List<bool> Activations = new();
            public readonly ProbeComponent Component = new();
            public ETaskCompletionSource EnterGate, ExitGate;
            public Action AddAction, EnterAction, AfterAction, ExitAction, UpdateAction;
            public Action<bool> ActiveAction;
            public int Creates, Adds, Enters, Afters, Removes, Exits, Updates, Lates;
            public bool UpdateWhenInactive;
            protected override bool UpdateEnabled => UpdateWhenInactive ? IsEnter : base.UpdateEnabled;
            protected override void OnCreate() { Creates++; Assert.That(Component.Scene, Is.SameAs(this)); }
            protected override void OnAddListeners() { Adds++; AddAction?.Invoke(); }
            protected override async ETask OnEnterAsync() { Enters++; EnterAction?.Invoke(); if (EnterGate != null) await EnterGate.Task; }
            protected override ETask OnAfterEnterAsync() { Afters++; AfterAction?.Invoke(); return ETask.CompletedTask; }
            protected override void OnRemoveListeners() => Removes++;
            protected override async ETask OnExitAsync() { Exits++; ExitAction?.Invoke(); if (ExitGate != null) await ExitGate.Task; }
            protected override void OnSetActive(bool active) { Activations.Add(active); ActiveAction?.Invoke(active); }
            protected override void OnUpdate() { Updates++; UpdateAction?.Invoke(); }
            protected override void OnLateUpdate() => Lates++;
        }

        public sealed class ProbeComponent : SceneComponent
        {
            public int Enters, Exits;
            public Action AddAction, EnterAction, AfterAction;
            public ETaskCompletionSource AfterGate;
            protected override void OnAddListeners() => AddAction?.Invoke();
            protected override ETask OnEnterAsync() { Enters++; EnterAction?.Invoke(); return ETask.CompletedTask; }
            protected override async ETask OnAfterEnterAsync() { AfterAction?.Invoke(); if (AfterGate != null) await AfterGate.Task; }
            protected override ETask OnExitAsync() { Exits++; return ETask.CompletedTask; }
        }
        public sealed class First : Probe<First> { }
        public sealed class Second : Probe<Second> { }
        public sealed class Third : Probe<Third> { }
        public sealed class CreationScene : Scene<CreationScene>
        {
            public static bool Fail;
            protected override void OnCreate() { if (Fail) throw new InvalidOperationException("create failure"); }
        }
        public sealed class ParameterScene : Probe<ParameterScene>, ITParams<int>
        {
            private int _value;
            public int Value => _value;
            public ref readonly int T1 => ref _value;
            public int ParameterSets;
            public int Defaults;
            public Exception ParameterError;
            public Exception DefaultError;
            public readonly List<int> ValuesAtEnter = new();
            public void SetParams(in int value) { _value = value; ParameterSets++; if (ParameterError != null) throw ParameterError; }
            public void SetParamsDefault() { Defaults++; if (DefaultError != null) throw DefaultError; _value = -1; }
            public void SetParams(object[] values) => throw new NotSupportedException();
            protected override ETask OnEnterAsync() { ValuesAtEnter.Add(_value); return base.OnEnterAsync(); }
        }

        public sealed class ReferenceValue { public int Number; }
        public struct StructValue { public int Number; public ReferenceValue Reference; }

        public sealed class StructScene : Probe<StructScene>, ITParams<StructValue>
        {
            private StructValue _value;
            public StructValue Value => _value;
            public ref readonly StructValue T1 => ref _value;
            public void SetParams(in StructValue value) => _value = value;
            public void SetParams(object[] values) => throw new NotSupportedException();
        }

        public sealed class ReferenceScene : Probe<ReferenceScene>, ITParams<ReferenceValue>
        {
            private ReferenceValue _value;
            public ReferenceValue Value => _value;
            public ref readonly ReferenceValue T1 => ref _value;
            public void SetParams(in ReferenceValue value) => _value = value;
            public void SetParams(object[] values) => throw new NotSupportedException();
        }

        private sealed class RecordingDebugger : IDebugger
        {
            public readonly List<Exception> Exceptions = new();
            public readonly List<string> Warnings = new();
            public void Log(string message) { }
            public void LogWarning(string message) => Warnings.Add(message);
            public void LogError(string message) { }
            public void LogException(Exception exception) => Exceptions.Add(exception);
        }
    }
}
