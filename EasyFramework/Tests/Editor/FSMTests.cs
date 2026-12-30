using System;
using NUnit.Framework;

namespace EasyFramework.Tests
{
    public class FSMTests
    {
        private sealed class FirstAttribute : Attribute { }
        private sealed class SecondAttribute : Attribute { }

        [First]
        public sealed class FirstState : FSMState
        {
            public int Listeners;
            protected override void OnAddListeners() => Listeners++;
            protected override void OnRemoveListeners() => Listeners--;
        }

        [Second]
        public sealed class SecondState : FSMTickState
        {
            public bool Listening;
            protected override void OnAddListeners() => Listening = true;
            protected override void OnRemoveListeners() => Listening = false;
        }

        [Test]
        public void AttributeGroupsAreIndependentAndDestroyUnsubscribesActiveStates()
        {
            var first = FSM.CreateByAttribute<FirstAttribute>();
            var second = FSM.CreateByAttribute<SecondAttribute>();
            Assert.That(first.GetState<SecondState>(), Is.Null);
            Assert.That(second.GetState<FirstState>(), Is.Null);

            first.Enter<FirstState>();
            second.Enter<SecondState>();
            var a = first.GetState<FirstState>();
            var b = second.GetState<SecondState>();
            Assert.That(a.Listeners, Is.EqualTo(1));
            Assert.That(b.Listening, Is.True);

            first.Destroy();
            first.Destroy();
            second.Destroy();
            Assert.That(a.Listeners, Is.Zero);
            Assert.That(b.Listening, Is.False);
        }
    }
}
