using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using EasyFramework.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace EasyFramework.Tests
{
    public class DebugPanelTests
    {
        [UnityTest]
        public IEnumerator ProgressTabs_DrawWithoutCreatingServicesOrConsumingTasks()
        {
            var fields = new[]
            {
                typeof(Singleton<DLCManager>).GetField("_instance", BindingFlags.NonPublic | BindingFlags.Static),
                typeof(Singleton<DLCUpdater>).GetField("_instance", BindingFlags.NonPublic | BindingFlags.Static),
                typeof(Singleton<AssetBundleLoader>).GetField("_instance", BindingFlags.NonPublic | BindingFlags.Static)
            };
            var previous = Array.ConvertAll(fields, field => field.GetValue(null));
            var enabled = ETaskTracker.Enabled;
            var capture = ETaskTracker.CaptureStackTrace;
            var window = ScriptableObject.CreateInstance<DebugPanelTestWindow>();
            ETaskCompletionSource<int> source = null;
            try
            {
                foreach (var field in fields) field.SetValue(null, null);
                window.Show();
                yield return window.DrawTab(4);
                Assert.That(DLCManager.HasInstance(), Is.False);
                Assert.That(DLCUpdater.HasInstance(), Is.False);
                Assert.That(AssetBundleLoader.HasInstance(), Is.False);

                var manager = new DLCManager();
                fields[0].SetValue(null, manager);
                var progress = new DLCUpdateOperation(value =>
                    typeof(DLCManager).GetProperty(nameof(DLCManager.CurrentProgress)).SetValue(manager, value), false, "test");
                progress.TotalFiles = 2;
                progress.TotalBytes = 256;
                progress.InFlightBytes = 64;
                progress.Report(DLCUpdateStage.Downloading);
                yield return window.DrawTab(4);
                Assert.That(manager.CurrentProgress.Progress, Is.EqualTo(0.25f));
                progress.Fail(DLCUpdateError.Download);
                yield return window.DrawTab(4);
                Assert.That(DLCUpdater.HasInstance(), Is.False);
                Assert.That(AssetBundleLoader.HasInstance(), Is.False);

                ETaskTracker.Enabled = true;
                ETaskTracker.CaptureStackTrace = true;
                source = new ETaskCompletionSource<int>();
                yield return window.DrawTab(3);
                source.SetResult(42);
                yield return window.DrawTab(3);
                Assert.That(source.Task.GetAwaiter().GetResult(), Is.EqualTo(42));
                source = null;
            }
            finally
            {
                window.Close();
                ETaskTracker.CaptureStackTrace = capture;
                ETaskTracker.Enabled = enabled;
                for (int i = 0; i < fields.Length; i++) fields[i].SetValue(null, previous[i]);
                if (source != null && source.TrySetResult(0)) source.Task.Forget();
            }
        }

        [UnityTest]
        public IEnumerator EditMode_RepaintDoesNotCreateRuntimeInstancesOrSceneObjects()
        {
            Assert.That(Application.isPlaying, Is.False);
            var fields = new[]
            {
                typeof(Singleton<SceneManager>).GetField("_instance", BindingFlags.NonPublic | BindingFlags.Static),
                typeof(Singleton<SceneLoader>).GetField("_instance", BindingFlags.NonPublic | BindingFlags.Static),
                typeof(Singleton<SpriteLoader>).GetField("_instance", BindingFlags.NonPublic | BindingFlags.Static),
            };
            var previous = new object[fields.Length];
            for (int i = 0; i < fields.Length; i++)
            {
                previous[i] = fields[i].GetValue(null);
                fields[i].SetValue(null, null);
            }

            var existingObjects = new HashSet<int>();
            foreach (var obj in Object.FindObjectsOfType<GameObject>()) existingObjects.Add(obj.GetInstanceID());
            var window = ScriptableObject.CreateInstance<DebugPanelTestWindow>();
            try
            {
                window.Show();
                for (int i = 0; i < 30 && (!window.DrewLayout || !window.DrewRepaint) && window.Failure == null; i++)
                {
                    window.Repaint();
                    yield return null;
                }

                var createdHosts = new List<GameObject>();
                foreach (var obj in Object.FindObjectsOfType<GameObject>())
                    if (!existingObjects.Contains(obj.GetInstanceID()) &&
                        (obj.name == nameof(FBehaviour) || obj.GetComponent<FBehaviour>() != null))
                        createdHosts.Add(obj);

                Assert.That(window.DrewLayout, Is.True, "The RuntimeWindow must be drawn during layout.");
                Assert.That(window.Failure, Is.Null,
                    $"Drawing the Debug tab must not throw; created hosts: {createdHosts.Count}, SceneManager: {SceneManager.HasInstance()}.");
                Assert.That(createdHosts, Is.Empty, "Drawing the panel must not create a scene host.");
                Assert.That(SceneManager.HasInstance(), Is.False);
                Assert.That(SceneLoader.HasInstance(), Is.False);
                Assert.That(SpriteLoader.HasInstance(), Is.False);
                Assert.That(window.DrewRepaint, Is.True, "The RuntimeWindow must also complete a repaint.");

                var manager = new SceneManager();
                var scenes = (List<IScene>)typeof(SceneManager)
                    .GetField("_enterList", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(manager);
                var scene = new DebugPanelTestScene();
                scenes.Add(scene);
                fields[0].SetValue(null, manager);
                for (int i = 0; i < 30 && scene.ActiveReads == 0 && window.Failure == null; i++)
                {
                    window.Repaint();
                    yield return null;
                }

                Assert.That(window.Failure, Is.Null, "Drawing an existing scene must not throw.");
                Assert.That(scene.ActiveReads, Is.GreaterThan(0), "The existing scene must be displayed.");
                Assert.That(fields[0].GetValue(null), Is.SameAs(manager));
                Assert.That(SceneLoader.HasInstance(), Is.False);
                Assert.That(SpriteLoader.HasInstance(), Is.False);
            }
            finally
            {
                window.Close();
                foreach (var obj in Object.FindObjectsOfType<GameObject>())
                    if (!existingObjects.Contains(obj.GetInstanceID()) &&
                        (obj.name == nameof(FBehaviour) || obj.GetComponent<FBehaviour>() != null))
                        Object.DestroyImmediate(obj);
                for (int i = 0; i < fields.Length; i++) fields[i].SetValue(null, previous[i]);
            }
        }
    }

    internal class DebugPanelTestScene : IScene
    {
        public int ActiveReads { get; private set; }
        public bool IsEnter => true;
        public bool IsActive { get { ActiveReads++; return true; } }
        public void OnCreate() { }
        public ETask OnEnterAsync() => ETask.CompletedTask;
        public ETask OnExitAsync() => ETask.CompletedTask;
        public void OnSetActive(bool active) { }
        public void OnUpdate() { }
        public void OnLateUpdate() { }
        public void OnDestroy() { }
    }

    public class DebugPanelTestWindow : EditorWindow
    {
        private RuntimeWindow _runtimeWindow;
        private static readonly FieldInfo SelectedTab = typeof(RuntimeWindow)
            .GetField("_selectedTab", BindingFlags.NonPublic | BindingFlags.Instance);
        private static readonly MethodInfo RuntimeWindowOnGUI = typeof(RuntimeWindow)
            .GetMethod("OnGUI", BindingFlags.NonPublic | BindingFlags.Instance);
        public bool DrewLayout { get; private set; }
        public bool DrewRepaint { get; private set; }
        public Exception Failure { get; private set; }

        public IEnumerator DrawTab(int tab)
        {
            _runtimeWindow ??= ScriptableObject.CreateInstance<RuntimeWindow>();
            SelectedTab.SetValue(_runtimeWindow, tab);
            DrewLayout = DrewRepaint = false;
            for (int i = 0; i < 30 && (!DrewLayout || !DrewRepaint) && Failure == null; i++)
            {
                Repaint();
                yield return null;
            }
            Assert.That(Failure, Is.Null);
            Assert.That(DrewLayout && DrewRepaint, Is.True);
        }

        private void OnGUI()
        {
            if (Failure != null) return;
            if (UnityEngine.Event.current.type == EventType.Layout) DrewLayout = true;
            if (UnityEngine.Event.current.type == EventType.Repaint) DrewRepaint = true;
            try
            {
                _runtimeWindow ??= ScriptableObject.CreateInstance<RuntimeWindow>();
                RuntimeWindowOnGUI.Invoke(_runtimeWindow, null);
            }
            catch (Exception exception) { Failure = exception; }
        }

        private void OnDestroy()
        {
            if (_runtimeWindow != null) Object.DestroyImmediate(_runtimeWindow);
        }
    }
}
