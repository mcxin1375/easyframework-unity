using System;
using System.Collections.Generic;
using System.Threading;
using NUnit.Framework;

namespace EasyFramework.Tests
{
    public class FlowMachineTests
    {
        private static List<string> _calls;
        private static ETaskCompletionSource _preEnterGate;
        private static ETaskCompletionSource _exitGate;
        private static ETaskCompletionSource _enterGate;
        private static ETaskCompletionSource _thirdEnterGate;
        private static CancellationToken _firstEnterToken;
        private static CancellationToken _firstExitToken;
        private static CancellationToken _secondPreToken;
        private static CancellationToken _secondEnterToken;
        private static CancellationToken _thirdEnterToken;
        private static bool _checkPreCancellation;
        private static bool _failExit;
        private static bool _failEnter;
        private static bool _failPreEnter;
        private static bool _failDestroy;
        private static bool _failCreate;
        private static bool _failParameters;
        private IDebugger _previousDebugger;
        private RecordingDebugger _debugger;

        [SetUp]
        public void SetUp()
        {
            _calls = new List<string>();
            _preEnterGate = null;
            _exitGate = null;
            _enterGate = null;
            _thirdEnterGate = null;
            _firstEnterToken = default;
            _firstExitToken = default;
            _secondPreToken = default;
            _secondEnterToken = default;
            _thirdEnterToken = default;
            _checkPreCancellation = false;
            _failExit = false;
            _failEnter = false;
            _failPreEnter = false;
            _failDestroy = false;
            _failCreate = false;
            _failParameters = false;
            _previousDebugger = FDebug.Debugger;
            FDebug.Debugger = _debugger = new RecordingDebugger();
        }

        [TearDown]
        public void TearDown() => FDebug.Debugger = _previousDebugger;

        [Test]
        public void States_AreCreatedLazilyAndReusedPerMachine()
        {
            var first = new FlowMachine();
            var second = new FlowMachine();
            Assert.That(first.GetState<FirstState>(), Is.Null);

            Consume(first.EnterAsync<FirstState>());
            var instance = first.GetState<FirstState>();
            Assert.That(first.IsEnter<FirstState>(), Is.True);
            Assert.That(first.GetState<SecondState>(), Is.Null);
            Consume(first.EnterAsync<SecondState>());
            Consume(first.EnterAsync<FirstState>());
            Consume(second.EnterAsync<FirstState>());
            Assert.That(first.GetState<FirstState>(), Is.SameAs(instance));
            Assert.That(second.GetState<FirstState>(), Is.Not.SameAs(instance));
            CollectionAssert.AreEqual(new[]
            {
                "first.create", "first.enter", "second.create", "second.pre.start", "second.pre.end",
                "first.exit.start", "first.exit.end",
                "second.enter.start", "second.enter.end", "second.exit", "first.enter", "first.create", "first.enter"
            }, _calls);

            first.Destroy();
            Assert.That(_calls, Does.Contain("first.destroy"));
            Assert.That(_calls, Does.Contain("second.destroy"));
            Assert.That(first.CurrentState, Is.Null);
            Assert.That(first.GetState<FirstState>(), Is.Null);
            Assert.That(first.GetState<SecondState>(), Is.Null);
            second.Destroy();
        }

        [Test]
        public void Transition_AwaitsPreEntryBeforeExitAndEntry()
        {
            var flow = new FlowMachine();
            Assert.That(flow.Status, Is.EqualTo(FlowStatus.Idle));
            Consume(flow.EnterAsync<FirstState>());
            var previous = flow.CurrentState;
            _calls.Clear();
            _preEnterGate = new ETaskCompletionSource();
            _exitGate = new ETaskCompletionSource();
            _enterGate = new ETaskCompletionSource();
            var change = flow.EnterAsync<SecondState>();
            Assert.That(flow.Status, Is.EqualTo(FlowStatus.Entering));
            Assert.That(flow.CurrentState, Is.SameAs(previous));
            Assert.That(change.GetAwaiter().IsCompleted, Is.False);

            _preEnterGate.SetResult();
            Assert.That(flow.CurrentState, Is.Null);
            Assert.That(change.GetAwaiter().IsCompleted, Is.False);
            _exitGate.SetResult();
            Assert.That(flow.CurrentState, Is.Null);
            Assert.That(change.GetAwaiter().IsCompleted, Is.False);
            _enterGate.SetResult();
            Consume(change);
            Assert.That(flow.IsEnter<SecondState>(), Is.True);
            Assert.That(flow.Status, Is.EqualTo(FlowStatus.Idle));
            CollectionAssert.AreEqual(new[]
            {
                "second.create", "second.pre.start", "second.pre.end", "first.exit.start", "first.exit.end",
                "second.enter.start", "second.enter.end"
            }, _calls);
            flow.Destroy();
        }

        [Test]
        public void ParameterOverloads_SetValuesAndReenterSameState()
        {
            var flow = new FlowMachine();
            Consume(flow.EnterAsync<OneParameterState, int>(3));
            var one = flow.GetState<OneParameterState>();
            Assert.That(one.Value, Is.EqualTo(3));
            Assert.That(one.EnterCount, Is.EqualTo(1));
            Assert.That(one.PreEnterValue, Is.EqualTo(3));
            Assert.That(one.PreEnterCount, Is.EqualTo(1));
            Consume(flow.EnterAsync<OneParameterState, int>(4));
            Assert.That(one.Value, Is.EqualTo(4));
            Assert.That(one.EnterCount, Is.EqualTo(2));
            Assert.That(one.PreEnterValue, Is.EqualTo(4));
            Assert.That(one.PreEnterCount, Is.EqualTo(2));
            Assert.That(one.ExitCount, Is.EqualTo(1));

            Consume(flow.EnterAsync<TwoParameterState, int, string>(5, "two"));
            var two = flow.GetState<TwoParameterState>();
            Assert.That(two.First, Is.EqualTo(5));
            Assert.That(two.Second, Is.EqualTo("two"));
            Consume(flow.EnterAsync<ThreeParameterState, int, string, bool>(6, "three", true));
            var three = flow.GetState<ThreeParameterState>();
            Assert.That((three.First, three.Second, three.Third), Is.EqualTo((6, "three", true)));

            Consume(flow.EnterAsync<OneParameterState>());
            Assert.That(one.Value, Is.EqualTo(-1));
            Assert.That(one.EnterCount, Is.EqualTo(3));
            Assert.That(one.PreEnterValue, Is.EqualTo(-1));
            Assert.That(one.PreEnterCount, Is.EqualTo(3));
            flow.Destroy();
        }

        [Test]
        public void SequentialEntries_ReuseTokenUntilInterruptedOrDestroyed()
        {
            var flow = new FlowMachine();
            Consume(flow.EnterAsync<FirstState>());
            var previousToken = _firstEnterToken;
            Assert.That(previousToken.CanBeCanceled, Is.True);
            Assert.That(previousToken.IsCancellationRequested, Is.False);

            Consume(flow.EnterAsync<SecondState>());
            Assert.That(previousToken.IsCancellationRequested, Is.False);
            Assert.That(previousToken, Is.EqualTo(_secondPreToken));
            Assert.That(_secondPreToken, Is.EqualTo(_firstExitToken));
            Assert.That(_secondPreToken, Is.EqualTo(_secondEnterToken));
            Assert.That(_secondEnterToken.IsCancellationRequested, Is.False);
            flow.Destroy();
            Assert.That(_secondEnterToken.IsCancellationRequested, Is.True);
        }

        [Test]
        public void NewEntry_CancelsPreviousTransitionWithoutClearingLatestEnteringStatus()
        {
            var flow = new FlowMachine();
            Consume(flow.EnterAsync<FirstState>());
            var oldGate = _preEnterGate = new ETaskCompletionSource();
            _checkPreCancellation = true;
            var oldChange = flow.EnterAsync<SecondState>();
            var oldToken = _secondPreToken;
            Assert.That(flow.Status, Is.EqualTo(FlowStatus.Entering));

            _preEnterGate = null;
            var latestGate = _thirdEnterGate = new ETaskCompletionSource();
            var latestChange = flow.EnterAsync<ThirdState>();
            Assert.That(oldToken.IsCancellationRequested, Is.True);
            Assert.That(_thirdEnterToken.IsCancellationRequested, Is.False);
            Assert.That(_thirdEnterToken, Is.Not.EqualTo(oldToken));
            Assert.That(flow.Status, Is.EqualTo(FlowStatus.Entering));
            Assert.That(flow.CurrentState, Is.Null);

            oldGate.SetResult();
            Consume(oldChange);
            Assert.That(flow.Status, Is.EqualTo(FlowStatus.Entering));
            Assert.That(flow.CurrentState, Is.Null);
            Assert.That(_debugger.Exceptions, Is.Empty);
            latestGate.SetResult();
            Consume(latestChange);
            Assert.That(flow.Status, Is.EqualTo(FlowStatus.Idle));
            Assert.That(flow.IsEnter<ThirdState>(), Is.True);
            flow.Destroy();
        }

        [Test]
        public void NewEntry_DuringExitPreventsOlderTargetFromEntering()
        {
            var flow = new FlowMachine();
            Consume(flow.EnterAsync<FirstState>());
            _exitGate = new ETaskCompletionSource();
            var oldChange = flow.EnterAsync<SecondState>();
            var oldToken = _firstExitToken;
            Assert.That(oldChange.GetAwaiter().IsCompleted, Is.False);

            Consume(flow.EnterAsync<ThirdState>());
            Assert.That(oldToken.IsCancellationRequested, Is.True);
            Assert.That(flow.IsEnter<ThirdState>(), Is.True);
            _exitGate.SetResult();
            Consume(oldChange);
            Assert.That(_calls, Does.Not.Contain("second.enter.start"));
            Assert.That(flow.IsEnter<ThirdState>(), Is.True);
            Assert.That(flow.Status, Is.EqualTo(FlowStatus.Idle));
            flow.Destroy();
        }

        [Test]
        public void NewEntry_DuringEntryPreventsOlderStateFromBeingCommitted()
        {
            var flow = new FlowMachine();
            Consume(flow.EnterAsync<FirstState>());
            _enterGate = new ETaskCompletionSource();
            var oldChange = flow.EnterAsync<SecondState>();
            var oldToken = _secondEnterToken;
            Assert.That(oldChange.GetAwaiter().IsCompleted, Is.False);

            Consume(flow.EnterAsync<ThirdState>());
            Assert.That(oldToken.IsCancellationRequested, Is.True);
            Assert.That(flow.IsEnter<ThirdState>(), Is.True);
            _enterGate.SetResult();
            Consume(oldChange);
            Assert.That(_calls, Does.Contain("second.enter.end"));
            Assert.That(flow.IsEnter<ThirdState>(), Is.True);
            Assert.That(flow.Status, Is.EqualTo(FlowStatus.Idle));
            flow.Destroy();
        }

        [Test]
        public void PreparationFailure_LogsAndPreservesCurrentState()
        {
            var flow = new FlowMachine();
            Consume(flow.EnterAsync<FirstState>());
            _failCreate = true;
            Consume(flow.EnterAsync<PreparationState, int>(7));
            Assert.That(_debugger.Exceptions[0].Message, Is.EqualTo("create"));
            Assert.That(flow.IsEnter<FirstState>(), Is.True);
            Assert.That(flow.GetState<PreparationState>(), Is.Null);

            _failCreate = false;
            _failParameters = true;
            Consume(flow.EnterAsync<PreparationState, int>(7));
            var prepared = flow.GetState<PreparationState>();
            Assert.That(prepared, Is.Not.Null);
            Assert.That(_debugger.Exceptions[1].Message, Is.EqualTo("parameters"));
            Assert.That(flow.IsEnter<FirstState>(), Is.True);
            _failParameters = false;
            Consume(flow.EnterAsync<PreparationState, int>(9));
            Assert.That(flow.CurrentState, Is.SameAs(prepared));
            Assert.That(prepared.Value, Is.EqualTo(9));
            flow.Destroy();
        }

        [Test]
        public void FailedEntry_IsLoggedAndDoesNotBlockLaterAttempts()
        {
            var flow = new FlowMachine();
            Consume(flow.EnterAsync<FirstState>());
            _failEnter = true;
            Consume(flow.EnterAsync<SecondState>());
            Assert.That(_debugger.Exceptions[0].Message, Is.EqualTo("enter"));
            Assert.That(flow.CurrentState, Is.Null);
            Assert.That(flow.GetState<SecondState>(), Is.Not.Null);
            _failEnter = false;
            Consume(flow.EnterAsync<SecondState>());
            Assert.That(flow.IsEnter<SecondState>(), Is.True);
            flow.Destroy();
        }

        [Test]
        public void FailedPreEntry_IsLoggedAndKeepsPreviousState()
        {
            var flow = new FlowMachine();
            Consume(flow.EnterAsync<FirstState>());
            _failPreEnter = true;
            Consume(flow.EnterAsync<SecondState>());
            Assert.That(_debugger.Exceptions[0].Message, Is.EqualTo("pre-enter"));
            Assert.That(flow.IsEnter<FirstState>(), Is.True);
            Assert.That(_calls, Does.Not.Contain("first.exit.start"));
            Assert.That(_calls, Does.Not.Contain("second.enter.start"));

            _failPreEnter = false;
            Consume(flow.EnterAsync<SecondState>());
            Assert.That(flow.IsEnter<SecondState>(), Is.True);
            flow.Destroy();
        }

        [Test]
        public void FailedExit_IsLoggedAndDoesNotEnterTarget()
        {
            var flow = new FlowMachine();
            Consume(flow.EnterAsync<FirstState>());
            _failExit = true;
            Consume(flow.EnterAsync<SecondState>());
            Assert.That(_debugger.Exceptions[0].Message, Is.EqualTo("exit"));
            Assert.That(flow.CurrentState, Is.Null);
            Assert.That(_calls, Does.Not.Contain("second.enter.start"));
            _failExit = false;
            Consume(flow.EnterAsync<SecondState>());
            Assert.That(flow.IsEnter<SecondState>(), Is.True);
            flow.Destroy();
        }

        [Test]
        public void Destroy_DuringExitStopsTargetFromEntering()
        {
            var flow = new FlowMachine();
            Consume(flow.EnterAsync<FirstState>());
            _exitGate = new ETaskCompletionSource();
            var change = flow.EnterAsync<SecondState>();
            Assert.That(change.GetAwaiter().IsCompleted, Is.False);
            flow.Destroy();
            Assert.That(flow.Status, Is.EqualTo(FlowStatus.Destroyed));
            Assert.That(_calls, Does.Contain("first.destroy"));
            Assert.That(_calls, Does.Contain("second.destroy"));
            _exitGate.SetResult();
            Consume(change);
            Assert.That(_calls, Does.Not.Contain("second.enter.start"));
            Assert.That(flow.CurrentState, Is.Null);
            Assert.That(_debugger.Exceptions, Is.Empty);
        }

        [Test]
        public void Destroy_DuringPreEntryStopsPreviousExitAndTargetEntry()
        {
            var flow = new FlowMachine();
            Consume(flow.EnterAsync<FirstState>());
            _preEnterGate = new ETaskCompletionSource();
            var change = flow.EnterAsync<SecondState>();
            Assert.That(change.GetAwaiter().IsCompleted, Is.False);
            Assert.That(flow.IsEnter<FirstState>(), Is.True);

            flow.Destroy();
            Assert.That(_secondPreToken.IsCancellationRequested, Is.True);
            _preEnterGate.SetResult();
            Consume(change);
            Assert.That(_calls, Does.Not.Contain("first.exit.start"));
            Assert.That(_calls, Does.Not.Contain("second.enter.start"));
            Assert.That(flow.CurrentState, Is.Null);
            Assert.That(_debugger.Exceptions, Is.Empty);
        }

        [Test]
        public void Destroy_DuringEntryPreventsCurrentStateFromBeingPublished()
        {
            var flow = new FlowMachine();
            Consume(flow.EnterAsync<FirstState>());
            _enterGate = new ETaskCompletionSource();
            var change = flow.EnterAsync<SecondState>();
            Assert.That(change.GetAwaiter().IsCompleted, Is.False);
            flow.Destroy();
            Assert.That(_secondEnterToken.IsCancellationRequested, Is.True);
            Assert.That(_calls, Does.Contain("second.destroy"));
            _enterGate.SetResult();
            Consume(change);
            Assert.That(_calls, Does.Contain("second.enter.end"));
            Assert.That(flow.CurrentState, Is.Null);
            Assert.That(_debugger.Exceptions, Is.Empty);
        }

        [Test]
        public void Destroy_RejectsStateCreationForEveryEntryOverload()
        {
            var flow = new FlowMachine();
            Consume(flow.EnterAsync<FirstState>());
            _calls.Clear();
            flow.Destroy();
            flow.Destroy();
            Consume(flow.EnterAsync<SecondState>());
            Consume(flow.EnterAsync<OneParameterState, int>(1));
            Consume(flow.EnterAsync<TwoParameterState, int, string>(2, "two"));
            Consume(flow.EnterAsync<ThreeParameterState, int, string, bool>(3, "three", true));
            CollectionAssert.AreEqual(new[] { "first.destroy" }, _calls);
            Assert.That(flow.Status, Is.EqualTo(FlowStatus.Destroyed));
            Assert.That(flow.CurrentState, Is.Null);
            Assert.That(flow.GetState<FirstState>(), Is.Null);
            Assert.That(flow.GetState<SecondState>(), Is.Null);
            Assert.That(flow.GetState<OneParameterState>(), Is.Null);
            Assert.That(flow.GetState<TwoParameterState>(), Is.Null);
            Assert.That(flow.GetState<ThreeParameterState>(), Is.Null);
            Assert.That(_debugger.Exceptions, Is.Empty);
        }

        [Test]
        public void Destroy_CleansUpAfterCancellationCallbackThrows()
        {
            var flow = new FlowMachine();
            Consume(flow.EnterAsync<FirstState>());
            _firstEnterToken.Register(() => throw new InvalidOperationException("cancel callback"));

            flow.Destroy();

            Assert.That(_debugger.Exceptions, Has.Count.EqualTo(1));
            Assert.That(_debugger.Exceptions[0], Is.TypeOf<AggregateException>());
            Assert.That(flow.CurrentState, Is.Null);
            Assert.That(flow.GetState<FirstState>(), Is.Null);
            Assert.That(_calls, Does.Contain("first.destroy"));
        }

        [Test]
        public void Destroy_LogsFailureAndContinuesDestroyingOtherStates()
        {
            var flow = new FlowMachine();
            Consume(flow.EnterAsync<FirstState>());
            Consume(flow.EnterAsync<SecondState>());
            _failDestroy = true;
            flow.Destroy();
            Assert.That(_debugger.Exceptions[0].Message, Is.EqualTo("destroy"));
            Assert.That(flow.GetState<FirstState>(), Is.Null);
            Assert.That(flow.GetState<SecondState>(), Is.Null);
            Assert.That(_calls, Does.Contain("second.destroy"));
        }

        [Test]
        public void DirectInterfaceState_IsManagedWithoutInheritingFlowState()
        {
            var flow = new FlowMachine();
            Consume(flow.EnterAsync<InterfaceState>());
            Assert.That(flow.CurrentState, Is.InstanceOf<IFlowState>());
            flow.Destroy();
            CollectionAssert.AreEqual(new[] { "direct.create", "direct.pre", "direct.enter", "direct.destroy" }, _calls);
        }

        private static void Consume(ETask task)
        {
            Assert.That(task.GetAwaiter().IsCompleted, Is.True);
            task.GetAwaiter().GetResult();
        }

        private sealed class RecordingDebugger : IDebugger
        {
            public readonly List<Exception> Exceptions = new();
            public void Log(string message) { }
            public void LogWarning(string message) { }
            public void LogError(string message) { }
            public void LogException(Exception exception) => Exceptions.Add(exception);
        }

        public sealed class FirstState : FlowState
        {
            protected override void OnCreate() => _calls.Add("first.create");
            protected override ETask OnEnterAsync(CancellationToken token)
            {
                _firstEnterToken = token;
                _calls.Add("first.enter");
                return ETask.CompletedTask;
            }
            protected override async ETask OnExitAsync(CancellationToken token)
            {
                _firstExitToken = token;
                _calls.Add("first.exit.start");
                if (_failExit) throw new InvalidOperationException("exit");
                if (_exitGate != null) await _exitGate.Task;
                _calls.Add("first.exit.end");
            }
            protected override void OnDestroy()
            {
                _calls.Add("first.destroy");
                if (_failDestroy) throw new InvalidOperationException("destroy");
            }
        }

        public sealed class SecondState : FlowState
        {
            protected override void OnCreate() => _calls.Add("second.create");
            protected override async ETask OnPreEnterAsync(CancellationToken token)
            {
                _secondPreToken = token;
                _calls.Add("second.pre.start");
                if (_failPreEnter) throw new InvalidOperationException("pre-enter");
                if (_preEnterGate != null) await _preEnterGate.Task;
                if (_checkPreCancellation) token.ThrowIfCancellationRequested();
                _calls.Add("second.pre.end");
            }
            protected override async ETask OnEnterAsync(CancellationToken token)
            {
                _secondEnterToken = token;
                _calls.Add("second.enter.start");
                if (_failEnter) throw new InvalidOperationException("enter");
                if (_enterGate != null) await _enterGate.Task;
                _calls.Add("second.enter.end");
            }
            protected override ETask OnExitAsync(CancellationToken token) { _calls.Add("second.exit"); return ETask.CompletedTask; }
            protected override void OnDestroy() => _calls.Add("second.destroy");
        }

        public sealed class ThirdState : FlowState
        {
            protected override async ETask OnEnterAsync(CancellationToken token)
            {
                _thirdEnterToken = token;
                if (_thirdEnterGate != null) await _thirdEnterGate.Task;
            }
        }

        public sealed class InterfaceState : IFlowState
        {
            public void Create() => _calls.Add("direct.create");
            public ETask PreEnterAsync(CancellationToken token) { _calls.Add("direct.pre"); return ETask.CompletedTask; }
            public ETask EnterAsync(CancellationToken token) { _calls.Add("direct.enter"); return ETask.CompletedTask; }
            public ETask ExitAsync(CancellationToken token) { _calls.Add("direct.exit"); return ETask.CompletedTask; }
            public void Destroy() => _calls.Add("direct.destroy");
        }

        public sealed class OneParameterState : FlowState, ITParams<int>
        {
            private int _value;
            public int Value => _value;
            public int EnterCount;
            public int ExitCount;
            public int PreEnterCount;
            public int PreEnterValue;
            public ref readonly int T1 => ref _value;
            public void SetParams(in int value) => _value = value;
            public void SetParams(object[] values) => _value = (int)values[0];
            public void SetParamsDefault() => _value = -1;
            protected override ETask OnPreEnterAsync(CancellationToken token) { PreEnterCount++; PreEnterValue = _value; return ETask.CompletedTask; }
            protected override ETask OnEnterAsync(CancellationToken token) { EnterCount++; return ETask.CompletedTask; }
            protected override ETask OnExitAsync(CancellationToken token) { ExitCount++; return ETask.CompletedTask; }
        }

        public sealed class PreparationState : FlowState, ITParams<int>
        {
            private int _value;
            public int Value => _value;
            public ref readonly int T1 => ref _value;
            protected override void OnCreate()
            {
                if (_failCreate) throw new InvalidOperationException("create");
            }
            public void SetParams(in int value)
            {
                if (_failParameters) throw new InvalidOperationException("parameters");
                _value = value;
            }
            public void SetParams(object[] values) => _value = (int)values[0];
        }

        public sealed class TwoParameterState : FlowState, ITParams<int, string>
        {
            private int _first;
            private string _second;
            public int First => _first;
            public string Second => _second;
            public ref readonly int T1 => ref _first;
            public ref readonly string T2 => ref _second;
            public void SetParams(in int first, in string second) { _first = first; _second = second; }
            public void SetParams(object[] values) { _first = (int)values[0]; _second = (string)values[1]; }
        }

        public sealed class ThreeParameterState : FlowState, ITParams<int, string, bool>
        {
            private int _first;
            private string _second;
            private bool _third;
            public int First => _first;
            public string Second => _second;
            public bool Third => _third;
            public ref readonly int T1 => ref _first;
            public ref readonly string T2 => ref _second;
            public ref readonly bool T3 => ref _third;
            public void SetParams(in int first, in string second, in bool third) { _first = first; _second = second; _third = third; }
            public void SetParams(object[] values) { _first = (int)values[0]; _second = (string)values[1]; _third = (bool)values[2]; }
        }
    }
}
