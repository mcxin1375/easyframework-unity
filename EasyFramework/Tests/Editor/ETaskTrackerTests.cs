using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using NUnit.Framework;

namespace EasyFramework.Tests
{
    public class ETaskTrackerTests
    {
        private static readonly MethodInfo Tick = typeof(ETask).GetMethod("Tick", BindingFlags.Static | BindingFlags.NonPublic);
        private readonly List<ETaskTracker.Entry> _entries = new();
        private bool _enabled;
        private bool _stackTrace;

        [SetUp]
        public void SetUp()
        {
            _enabled = ETaskTracker.Enabled;
            _stackTrace = ETaskTracker.CaptureStackTrace;
            ETaskTracker.Clear();
            ETaskTracker.Enabled = true;
            ETaskTracker.CaptureStackTrace = false;
        }

        [TearDown]
        public void TearDown()
        {
            ETaskTracker.Enabled = false;
            ETaskTracker.CaptureStackTrace = _stackTrace;
            Tick.Invoke(null, null);
            ETaskTracker.Enabled = _enabled;
        }

        [Test]
        public void Snapshot_DelayedConsumptionPreservesResultsAndOriginalErrors()
        {
            var success = new ETaskCompletionSource<int>();
            var fault = new ETaskCompletionSource();
            var canceled = new ETaskCompletionSource();
            ETaskTracker.GetSnapshot(_entries);
            Assert.That(_entries, Has.Count.EqualTo(3));
            Assert.That(_entries[0].Status, Is.EqualTo(ETaskStatus.Pending));
            Assert.That(_entries[0].UnconsumedSeconds, Is.Zero);
            var id = _entries[0].Id;

            var error = new InvalidOperationException("expected");
            success.SetResult(42);
            fault.SetException(error);
            canceled.SetCanceled();
            Tick.Invoke(null, null);
            ETaskTracker.GetSnapshot(_entries);
            Assert.That(_entries, Has.Count.EqualTo(3));
            Assert.That(_entries[0].Id, Is.EqualTo(id));
            Assert.That(_entries[0].Status, Is.EqualTo(ETaskStatus.Succeeded));
            Assert.That(_entries[1].Status, Is.EqualTo(ETaskStatus.Faulted));
            Assert.That(_entries[2].Status, Is.EqualTo(ETaskStatus.Canceled));
            var elapsed = _entries[0].ElapsedSeconds;
            ETaskTracker.GetSnapshot(_entries);
            Assert.That(_entries[0].ElapsedSeconds, Is.EqualTo(elapsed));
            Assert.That(success.Task.GetAwaiter().GetResult(), Is.EqualTo(42));
            Assert.That(Assert.Throws<InvalidOperationException>(() => fault.Task.GetAwaiter().GetResult()), Is.SameAs(error));
            Assert.Throws<OperationCanceledException>(() => canceled.Task.GetAwaiter().GetResult());
            ETaskTracker.GetSnapshot(_entries);
            Assert.That(_entries, Is.Empty);
        }

        [Test]
        public void ReusedSource_UsesNewGenerationAndOnlyCapturesStackWhenRequested()
        {
            var source = new ReusableSource();
            var first = source.Begin();
            ETaskTracker.GetSnapshot(_entries);
            var previous = _entries[0];
            Assert.That(previous.StackTrace, Is.Null.Or.Empty);
            source.TrySetResult();
            first.GetAwaiter().GetResult();
            Tick.Invoke(null, null);

            ETaskTracker.CaptureStackTrace = true;
            var next = source.Begin();
            ETaskTracker.GetSnapshot(_entries);
            Assert.That(_entries, Has.Count.EqualTo(1));
            Assert.That(_entries[0].Id, Is.GreaterThan(previous.Id));
            Assert.That(_entries[0].StackTrace, Is.Not.Null.And.Not.Empty);
            Assert.That(_entries[0].Status, Is.EqualTo(ETaskStatus.Pending));
            ETaskTracker.Clear();
            source.TrySetResult();
            next.GetAwaiter().GetResult();
            ETaskTracker.GetSnapshot(_entries);
            Assert.That(_entries, Is.Empty);
        }

        [Test]
        public void CompletionOnWorker_PreserveAndForgetConsumeTheOriginalTask()
        {
            var first = new ETaskCompletionSource<int>();
            var second = new ETaskCompletionSource();
            var shared = ReadValueAsync(first.Task).Preserve();
            WaitAsync(second.Task).Forget();
            ETaskTracker.GetSnapshot(_entries);
            Assert.That(_entries.Exists(entry => entry.TypeName.Contains(nameof(ReadValueAsync))), Is.True);
            Assert.That(_entries.Exists(entry => entry.TypeName.Contains(nameof(WaitAsync))), Is.True);
            Task.Run(() => { first.SetResult(42); second.SetResult(); }).GetAwaiter().GetResult();
            Assert.That(shared.GetAwaiter().GetResult(), Is.EqualTo(42));
            Assert.That(shared.GetAwaiter().GetResult(), Is.EqualTo(42));
            ETaskTracker.GetSnapshot(_entries);
            Assert.That(_entries, Is.Empty);
        }

        [Test]
        public void Capacity_EvictsOldestAndDisablingDoesNotConsumeAnyTask()
        {
            var sources = new ETaskCompletionSource[ETaskTracker.Capacity + 1];
            sources[0] = new ETaskCompletionSource();
            ETaskTracker.GetSnapshot(_entries);
            var firstId = _entries[0].Id;
            for (int i = 1; i < sources.Length; i++) sources[i] = new ETaskCompletionSource();
            ETaskTracker.GetSnapshot(_entries);
            Assert.That(_entries, Has.Count.EqualTo(ETaskTracker.Capacity));
            Assert.That(_entries[0].Id, Is.GreaterThan(firstId));
            ETaskTracker.Enabled = false;
            var ignored = new ETaskCompletionSource();
            ETaskTracker.Enabled = true;
            ignored.SetResult();
            foreach (var source in sources) source.SetResult();
            ETask.CompletedTask.GetAwaiter().GetResult();
            ETask.FromResult(42).GetAwaiter().GetResult();
            ETaskTracker.GetSnapshot(_entries);
            Assert.That(_entries, Is.Empty);
            ignored.Task.GetAwaiter().GetResult();
            foreach (var source in sources) source.Task.GetAwaiter().GetResult();
        }

        private static async ETask<int> ReadValueAsync(ETask<int> value) => await value;
        private static async ETask WaitAsync(ETask task) => await task;

        private sealed class ReusableSource : ETask.TaskAwaiter
        {
            public ETask Begin()
            {
                Start(out var token);
                return new ETask(this, token);
            }
        }
    }
}
