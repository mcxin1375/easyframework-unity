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
            int messages = 0;
            IWindowManager previous = null;
            try
            {
                EditorSettings.enterPlayModeOptionsEnabled = true;
                EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload;
                for (int session = 0; session < 2; session++)
                {
                    yield return new EnterPlayMode();
                    bool created = F.Behaviour != null;
                    var manager = F.WindowManager;
                    F.Event.Invoke(default(SessionMessage));
                    F.Event.Add<SessionMessage>(message => messages++);

                    var task = ETask.Yield();
                    for (int frame = 0; frame < 30 && !task.GetAwaiter().IsCompleted; frame++)
                        yield return null;
                    bool ticked = task.GetAwaiter().IsCompleted;
                    if (ticked) task.GetAwaiter().GetResult();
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
                EditorSettings.enterPlayModeOptions = options;
                EditorSettings.enterPlayModeOptionsEnabled = enabled;
            }
        }

        private struct SessionMessage { }
    }
}
