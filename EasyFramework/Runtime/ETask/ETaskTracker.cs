#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace EasyFramework
{
    /// <summary>仅记录本轮任务的元数据。任务可以在脱离 Ticker 很久后才被消费。</summary>
    internal static class ETaskTracker
    {
        internal const int Capacity = 1024;

        internal readonly struct Entry
        {
            public readonly long Id;
            public readonly string TypeName;
            public readonly ETaskStatus Status;
            public readonly double ElapsedSeconds;
            public readonly double UnconsumedSeconds;
            public readonly string StackTrace;

            public Entry(long id, string typeName, ETaskStatus status, double elapsed, double unconsumed, string stackTrace)
            {
                Id = id;
                TypeName = typeName;
                Status = status;
                ElapsedSeconds = elapsed;
                UnconsumedSeconds = unconsumed;
                StackTrace = stackTrace;
            }
        }

        private sealed class Record
        {
            public long Id;
            public Guid Token;
            public WeakReference<ETask.TaskAwaiter> Source;
            public string TypeName;
            public string StackTrace;
            public long Started;
            public long Completed;
            public ETaskStatus Status;
        }

        // 同一等待器回池后会取得新 Token，旧轮次的通知只能命中自己的记录。
        private static readonly Dictionary<Guid, LinkedListNode<Record>> ByToken = new();
        private static readonly LinkedList<Record> Records = new();
        private static volatile bool _enabled;
        private static volatile bool _captureStackTrace;
        private static long _nextId;
        private static int _lastCollection;

        internal static bool Enabled
        {
            get => _enabled;
            set
            {
                lock (Records)
                {
                    if (_enabled == value) return;
                    _enabled = value;
                    if (!value) Clear();
                }
            }
        }

        internal static bool CaptureStackTrace
        {
            get => _captureStackTrace;
            set => _captureStackTrace = value;
        }

        internal static void Clear()
        {
            lock (Records)
            {
                Records.Clear();
                ByToken.Clear();
            }
        }

        internal static void Track(ETask.TaskAwaiter source, Guid token)
        {
            string stack = null;
            if (_captureStackTrace)
            {
                try { stack = new StackTrace(2, true).ToString(); }
                catch (Exception error) { stack = $"无法获取创建堆栈 ({error.GetType().Name})"; }
            }
            lock (Records)
            {
                if (!_enabled) return;
                if (Records.Count == Capacity && _lastCollection != GC.CollectionCount(0)) Collect(null);
                if (Records.Count == Capacity) Remove(Records.First);
                var record = new Record
                {
                    Id = ++_nextId,
                    Token = token,
                    Source = new WeakReference<ETask.TaskAwaiter>(source),
                    TypeName = source.GetType().ToString(),
                    StackTrace = stack,
                    Started = Stopwatch.GetTimestamp()
                };
                ByToken.Add(token, Records.AddLast(record));
            }
        }

        internal static void SetStateMachine(Guid token, Type type)
        {
            lock (Records)
            {
                if (!ByToken.TryGetValue(token, out var node)) return;
                // 用户方法比所有 async ETask 共享的 ETaskStateMachine 更容易定位。
                var name = type.Name;
                int end = name.IndexOf('>');
                node.Value.TypeName = end > 1 && name[0] == '<' && type.DeclaringType != null
                    ? type.DeclaringType + "." + name.Substring(1, end - 1)
                    : type.ToString();
            }
        }

        internal static void Complete(Guid token, ETaskStatus status)
        {
            lock (Records)
            {
                if (!ByToken.TryGetValue(token, out var node)) return;
                node.Value.Completed = Stopwatch.GetTimestamp();
                node.Value.Status = status;
            }
        }

        internal static void Consume(Guid token)
        {
            lock (Records)
            {
                if (ByToken.TryGetValue(token, out var node)) Remove(node);
            }
        }

        private static void Remove(LinkedListNode<Record> node)
        {
            ByToken.Remove(node.Value.Token);
            Records.Remove(node);
        }

        internal static void GetSnapshot(List<Entry> entries)
        {
            entries.Clear();
            lock (Records) Collect(entries);
        }

        private static void Collect(List<Entry> entries)
        {
            _lastCollection = GC.CollectionCount(0);
            long now = Stopwatch.GetTimestamp();
            var node = Records.First;
            while (node != null)
            {
                var current = node;
                node = node.Next;
                var record = current.Value;
                if (!record.Source.TryGetTarget(out _))
                {
                    Remove(current);
                    continue;
                }
                if (entries == null) continue;
                long end = record.Status == ETaskStatus.Pending ? now : record.Completed;
                entries.Add(new Entry(record.Id, record.TypeName, record.Status,
                    (end - record.Started) / (double)Stopwatch.Frequency,
                    (now - end) / (double)Stopwatch.Frequency, record.StackTrace));
            }
        }
    }
}
#endif
