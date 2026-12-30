using System;
using System.Diagnostics;
using NUnit.Framework;

namespace EasyFramework.Tests
{
    // 以同一 Unity 版本、运行平台和构建设置比较日志，不把开发机帧耗时写成通用阈值。
    public class RuntimeAllocationTests
    {
        private sealed class Pooled { }
        private sealed class Message
        {
            public int FormatCount;
            public override string ToString()
            {
                FormatCount++;
                return new string('x', 64);
            }
        }

        [Test]
        public void WarmedUpOperations_ReportTimeAndAllocations()
        {
            var method = typeof(GC).GetMethod("GetAllocatedBytesForCurrentThread", Type.EmptyTypes);
            if (method == null) Assert.Ignore("No managed allocation counter on this runtime.");
            var allocated = (Func<long>)Delegate.CreateDelegate(typeof(Func<long>), method);
            var pool = ObjectPool<Pooled>.Shared;
            var message = new Message();
            var level = FDebug.DebugLevel;
            Action<Message> receive = _ => { };
            F.Event.Add(receive);
            try
            {
                FDebug.DebugLevel = 0;
                Measure("Event.Invoke", () => F.Event.Invoke(message));
                Measure("ObjectPool.RentReturn", () => pool.Return(pool.Rent()));
                Measure("ETask.FromResult", () => ETask.FromResult(1).GetAwaiter().GetResult());
                var bytes = Measure("FDebug.Disabled", () => FDebug.Log(message));
                Assert.That(message.FormatCount, Is.Zero, "Disabled logging must not format the message.");
                Assert.That(bytes, Is.Zero);
            }
            finally
            {
                F.Event.Remove(receive);
                FDebug.DebugLevel = level;
            }

            long Measure(string name, Action operation)
            {
                const int count = 10000;
                for (int i = 0; i < 128; i++) operation();
                var stopwatch = Stopwatch.StartNew();
                long before = allocated();
                for (int i = 0; i < count; i++) operation();
                long bytes = allocated() - before;
                stopwatch.Stop();
                UnityEngine.Debug.Log($"[EF benchmark] {name}: {count} calls, {bytes} B, {stopwatch.Elapsed.TotalMilliseconds:F3} ms");
                return bytes;
            }
        }
    }
}
