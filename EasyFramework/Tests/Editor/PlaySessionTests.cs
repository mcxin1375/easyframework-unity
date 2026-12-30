using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.TestTools;

namespace EasyFramework.Tests
{
    public class PlaySessionTests
    {
        [UnityTest]
        public IEnumerator DomainReloadDisabled_SecondPlayRecreatesHostAndDrivesFreshTasks()
        {
            var enabled = EditorSettings.enterPlayModeOptionsEnabled;
            var options = EditorSettings.enterPlayModeOptions;
            var tracking = ETaskTracker.Enabled;
            var entries = new System.Collections.Generic.List<ETaskTracker.Entry>();
            ETaskCompletionSource previousTask = null;
            long previousId = 0;
            int messages = 0;
            IWindowManager previous = null;
            try
            {
                EditorSettings.enterPlayModeOptionsEnabled = true;
                EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload;
                ETaskTracker.Enabled = true;
                for (int session = 0; session < 2; session++)
                {
                    yield return new EnterPlayMode();
                    if (previousTask != null)
                    {
                        ETaskTracker.GetSnapshot(entries);
                        Assert.That(entries.Exists(entry => entry.Id == previousId), Is.False);
                        previousTask.Task.GetAwaiter().GetResult();
                    }
                    bool created = F.Behaviour != null;
                    var manager = F.WindowManager;
                    F.Event.Invoke(default(SessionMessage));
                    F.Event.Add<SessionMessage>(message => messages++);

                    var task = ETask.Yield();
                    for (int frame = 0; frame < 30 && !task.GetAwaiter().IsCompleted; frame++)
                        yield return null;
                    bool ticked = task.GetAwaiter().IsCompleted;
                    if (ticked) task.GetAwaiter().GetResult();
                    if (session == 0)
                    {
                        previousTask = new ETaskCompletionSource();
                        previousTask.SetResult();
                        ETaskTracker.GetSnapshot(entries);
                        previousId = entries[^1].Id;
                    }
                    yield return new ExitPlayMode();

                    Assert.That(created, Is.True, $"Missing host in session {session}");
                    Assert.That(ticked, Is.True, $"PlayerLoop did not tick in session {session}");
                    Assert.That(messages, Is.Zero, "A previous session received this event.");
                    Assert.That(manager, Is.Not.SameAs(previous));
                    previous = manager;
                }
            }
            finally
            {
                ETaskTracker.Enabled = tracking;
                EditorSettings.enterPlayModeOptions = options;
                EditorSettings.enterPlayModeOptionsEnabled = enabled;
            }
        }

        private struct SessionMessage { }
    }
}
