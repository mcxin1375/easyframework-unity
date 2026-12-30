using System.Collections;
using System.Reflection;
using System.Threading;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace EasyFramework.Tests
{
    public class ETaskRuntimeTests
    {
        private static readonly MethodInfo TickMethod = typeof(ETask).GetMethod("Tick", BindingFlags.Static | BindingFlags.NonPublic);

        private sealed class CompletedObject : IObjectTask
        {
            public bool IsCompleted => true;
        }

        private sealed class Transfer : IHttpReceiver
        {
            public ulong Bytes;
            public void OnProgress(int requestIndex, ulong bytesReceived) => Bytes = bytesReceived;
        }

        [UnityTest]
        public IEnumerator WebRequest_ReportsReceivedBytesAndReleasesTheObserver()
        {
            string path = System.IO.Path.Combine(Application.temporaryCachePath, System.Guid.NewGuid().ToString("N"));
            try
            {
                System.IO.File.WriteAllBytes(path, new byte[4096]);
                var observer = new Transfer();
                var task = ETask.UnityWebRequest(new System.Uri(path).AbsoluteUri, observer);
                const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
                var source = typeof(ETask<UnityEngine.Networking.UnityWebRequest>).GetField("_source", flags).GetValue(task);
                float deadline = Time.realtimeSinceStartup + 5;
                while (!task.GetAwaiter().IsCompleted && Time.realtimeSinceStartup < deadline) yield return null;
                Assert.That(task.GetAwaiter().IsCompleted, Is.True);
                Assert.That(task.GetAwaiter().GetResult().result, Is.EqualTo(UnityEngine.Networking.UnityWebRequest.Result.Success));
                Assert.That(observer.Bytes, Is.EqualTo(4096));
                yield return null;
                yield return null;
                Assert.That(source.GetType().GetField("_receiver", flags).GetValue(source), Is.Null);
            }
            finally { System.IO.File.Delete(path); }
        }

        [UnityTest]
        public IEnumerator CompletedWaitObject_DropsItsReferenceWhenRecycled()
        {
            var task = ETask.WaitObject(new CompletedObject());
            const System.Reflection.BindingFlags fields = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            var source = typeof(ETask).GetField("_source", fields).GetValue(task);
            yield return null;
            yield return null;
            task.GetAwaiter().GetResult();
            yield return null;
            yield return null;
            Assert.That(source.GetType().GetField("_objectTask", fields).GetValue(source), Is.Null);
        }

        [UnityTest]
        public IEnumerator RequestRetriesWhileGameTimeIsPaused()
        {
            var settings = F.Settings;
            int retries = settings.maxRetryCount;
            int delay = settings.retryDelayMs;
            float previousScale = Time.timeScale;
            try
            {
                Time.timeScale = 0;
                settings.maxRetryCount = 2;
                settings.retryDelayMs = 20;
                string path = System.IO.Path.Combine(Application.temporaryCachePath, System.Guid.NewGuid().ToString("N"));
                var task = ETask.UnityWebRequest(new System.Uri(path).AbsoluteUri);
                float deadline = Time.realtimeSinceStartup + 5;
                while (!task.GetAwaiter().IsCompleted && Time.realtimeSinceStartup < deadline) yield return null;
                Assert.That(task.GetAwaiter().IsCompleted, Is.True);
                Assert.That(task.GetAwaiter().GetResult().result, Is.Not.EqualTo(UnityEngine.Networking.UnityWebRequest.Result.Success));
            }
            finally
            {
                Time.timeScale = previousScale;
                settings.maxRetryCount = retries;
                settings.retryDelayMs = delay;
            }
        }

        [UnityTest]
        public IEnumerator DelayClockTypes_RespectTimeScale()
        {
            float originalTimeScale = Time.timeScale;
            var cancellation = new CancellationTokenSource();
            try
            {
                Time.timeScale = 0;
                float startUnscaledTime = Time.unscaledTime;
                float startRealtime = Time.realtimeSinceStartup;
                var scaled = ETask.DelaySeconds(0.1f, ETaskDelayType.Scaled, cancellation.Token);
                var unscaled = ETask.DelaySeconds(0.1f, ETaskDelayType.Unscaled, cancellation.Token);
                var realtime = ETask.DelaySeconds(0.1f, ETaskDelayType.Realtime, cancellation.Token);

                yield return new WaitForSecondsRealtime(0.15f);
                TickMethod.Invoke(null, null);

                Assert.That(scaled.Status, Is.EqualTo(ETaskStatus.Pending));
                Assert.That(unscaled.Status, Is.EqualTo(ETaskStatus.Succeeded),
                    $"unscaledTime {startUnscaledTime} -> {Time.unscaledTime}; realtime {startRealtime} -> {Time.realtimeSinceStartup}; thread={ETask.ThreadType}");
                Assert.That(realtime.Status, Is.EqualTo(ETaskStatus.Succeeded),
                    $"realtime {startRealtime} -> {Time.realtimeSinceStartup}; thread={ETask.ThreadType}");
                unscaled.GetAwaiter().GetResult();
                realtime.GetAwaiter().GetResult();

                Time.timeScale = originalTimeScale;
                cancellation.Cancel();
                yield return new WaitForSecondsRealtime(0.02f);
                TickMethod.Invoke(null, null);
                Assert.That(scaled.Status, Is.EqualTo(ETaskStatus.Canceled));
                Assert.That(Catch(() => scaled.GetAwaiter().GetResult()), Is.TypeOf<System.OperationCanceledException>());
            }
            finally
            {
                Time.timeScale = originalTimeScale;
                cancellation.Dispose();
            }
        }

        private static System.Exception Catch(System.Action action)
        {
            try { action(); return null; }
            catch (System.Exception exception) { return exception; }
        }
    }
}
