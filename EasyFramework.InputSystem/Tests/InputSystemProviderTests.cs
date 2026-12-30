using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Input = UnityEngine.InputSystem.InputSystem;

namespace EasyFramework.InputSystem.Tests
{
    public class InputSystemProviderTests : InputTestFixture
    {
        private InputSystemProvider _provider;
        private readonly List<(EInputType type, int id, Vector2 position)> _events = new();

        public override void Setup()
        {
            base.Setup();
            _events.Clear();
            _provider = new InputSystemProvider((type, id, position) => _events.Add((type, id, position)));
        }

        public override void TearDown()
        {
            _provider?.Dispose();
            base.TearDown();
        }

        [TestCase(InputSettings.UpdateMode.ProcessEventsInDynamicUpdate)]
        [TestCase(InputSettings.UpdateMode.ProcessEventsInFixedUpdate)]
        [TestCase(InputSettings.UpdateMode.ProcessEventsManually)]
        public void Mouse_QueuesEdgesAndHoldUntilFrameworkUpdate(InputSettings.UpdateMode mode)
        {
            Input.settings.updateMode = mode;
            if (mode == InputSettings.UpdateMode.ProcessEventsInFixedUpdate)
            {
                // InputTestFixture 的模拟固定时钟默认为 0，只处理时间戳严格小于该时钟的事件。
                var clock = typeof(InputTestFixture).GetProperty("runtime",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(this);
                clock.GetType().GetProperty("currentTimeForFixedUpdate").SetValue(clock, 1d);
            }
            var mouse = Input.AddDevice<Mouse>();
            var position = new Vector2(80, 50);
            Set(mouse.position, position);
            Press(mouse.leftButton);
            Input.Update();
            Release(mouse.leftButton);
            Assert.That(_events, Is.Empty);
            _provider.Update();
            _provider.Update();
            Assert.That(_events, Is.EqualTo(new[]
            {
                (EInputType.Down, 1001, position),
                (EInputType.Hover, 1001, position),
                (EInputType.Up, 1001, position)
            }));
        }

        [Test]
        public void ResetMouse_ReleasesHeldButtonOnce()
        {
            var mouse = Input.AddDevice<Mouse>();
            Press(mouse.leftButton);
            Input.ResetDevice(mouse);
            Input.Update();
            Input.Update();
            _provider.Update();
            Assert.That(_events, Is.EqualTo(new[]
            {
                (EInputType.Down, 1001, Vector2.zero), (EInputType.Up, 1001, Vector2.zero)
            }));
        }

        [Test]
        public void QuickClicks_SameInputUpdatePreservesAllEdges()
        {
            var mouse = Input.AddDevice<Mouse>();
            Press(mouse.rightButton, queueEventOnly: true);
            Release(mouse.rightButton, queueEventOnly: true);
            Press(mouse.middleButton, queueEventOnly: true);
            Release(mouse.middleButton, queueEventOnly: true);
            Input.Update();
            _provider.Update();
            Assert.That(_events, Is.EqualTo(new[]
            {
                (EInputType.Down, 1002, Vector2.zero), (EInputType.Up, 1002, Vector2.zero),
                (EInputType.Down, 1003, Vector2.zero), (EInputType.Up, 1003, Vector2.zero)
            }));
        }

        [Test]
        public void MultiTouch_UsesStableIdsAndSuppressesMouseThroughEndAndCancel()
        {
            Input.AddDevice<Touchscreen>();
            var mouse = Input.AddDevice<Mouse>();
            var a = new Vector2(10, 20);
            var b = new Vector2(30, 40);
            BeginTouch(1001, a);
            BeginTouch(2000, b);
            Press(mouse.leftButton);
            MoveTouch(1001, a + Vector2.one);
            CancelTouch(2000, b);
            EndTouch(1001, a + Vector2.one);
            Release(mouse.leftButton);
            _provider.Update();

            Assert.That(_events.FindAll(e => e.type == EInputType.Down).Count, Is.EqualTo(2));
            Assert.That(_events.FindAll(e => e.type == EInputType.Up).Count, Is.EqualTo(2));
            Assert.That(_events.TrueForAll(e => e.id is > 0 and <= 1000), Is.True);
            int first = _events.Find(e => e.type == EInputType.Down && e.position == a).id;
            int second = _events.Find(e => e.type == EInputType.Down && e.position == b).id;
            Assert.That(first, Is.Not.EqualTo(second));
            Assert.That(_events, Does.Contain((EInputType.Hover, first, a + Vector2.one)));
            Assert.That(_events, Does.Contain((EInputType.Up, first, a + Vector2.one)));
            Assert.That(_events, Does.Contain((EInputType.Up, second, b)));
        }

        [Test]
        public void Dispose_DropsPendingEventsAndReleasesOnlyItsOwnTouchReference()
        {
            EnhancedTouchSupport.Enable();
            try
            {
                var mouse = Input.AddDevice<Mouse>();
                Press(mouse.leftButton);
                _provider.Dispose();
                _provider.Dispose();
                Release(mouse.leftButton);
                _provider.Update();
                Assert.That(_events, Is.Empty);
                Assert.That(EnhancedTouchSupport.enabled, Is.True);
            }
            finally { EnhancedTouchSupport.Disable(); }
            Assert.That(EnhancedTouchSupport.enabled, Is.False);
        }
    }
}
