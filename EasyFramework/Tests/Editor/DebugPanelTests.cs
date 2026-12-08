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
        public IEnumerator EditMode_RepaintDoesNotCreateRuntimeInstancesOrSceneObjects()
        {
            Assert.That(Application.isPlaying, Is.False);
            var fields = new[]
            {
                typeof(Singleton<ControllerManager>).GetField("_instance", BindingFlags.NonPublic | BindingFlags.Static),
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
                    $"Drawing the Debug tab must not throw; created hosts: {createdHosts.Count}, ControllerManager: {ControllerManager.HasInstance()}.");
                Assert.That(createdHosts, Is.Empty, "Drawing the panel must not create a scene host.");
                Assert.That(ControllerManager.HasInstance(), Is.False);
                Assert.That(SceneLoader.HasInstance(), Is.False);
                Assert.That(SpriteLoader.HasInstance(), Is.False);
                Assert.That(window.DrewRepaint, Is.True, "The RuntimeWindow must also complete a repaint.");

                var manager = new ControllerManager();
                var controllers = (List<IController>)typeof(ControllerManager)
                    .GetField("_enterList", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(manager);
                var controller = new DebugPanelTestController();
                controllers.Add(controller);
                fields[0].SetValue(null, manager);
                for (int i = 0; i < 30 && controller.ActiveReads == 0 && window.Failure == null; i++)
                {
                    window.Repaint();
                    yield return null;
                }

                Assert.That(window.Failure, Is.Null, "Drawing an existing controller must not throw.");
                Assert.That(controller.ActiveReads, Is.GreaterThan(0), "The existing controller must be displayed.");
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

    internal class DebugPanelTestController : IController
    {
        public int ActiveReads { get; private set; }
        public bool IsEnter => true;
        public bool IsActive { get { ActiveReads++; return true; } }
        public bool UpdateEnabled => true;
        public void OnCreate() { }
        public ETask OnPreEnterAsync() => ETask.CompletedTask;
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
        private static readonly MethodInfo RuntimeWindowOnGUI = typeof(RuntimeWindow)
            .GetMethod("OnGUI", BindingFlags.NonPublic | BindingFlags.Instance);
        public bool DrewLayout { get; private set; }
        public bool DrewRepaint { get; private set; }
        public Exception Failure { get; private set; }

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
