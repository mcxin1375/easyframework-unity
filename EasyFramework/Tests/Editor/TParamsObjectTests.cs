using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using NUnit.Framework;

namespace EasyFramework.Tests
{
    public class TParamsObjectTests
    {
        [Test]
        public void Rent_CapturesValueAndReferenceUntilApplied()
        {
            var reference = new MutableReference { Value = 1 };
            var value = new ValueArgs { Number = 11, Reference = reference };
            var target = new Target();
            var parameters = TParamsObject<ValueArgs>.Rent(in value, target);

            try
            {
                value.Number = 23;
                reference.Value = 2;
                Assert.That(target.Calls, Is.Zero);

                ((ITParamsObject)parameters).ApplyTo();

                Assert.That(target.Calls, Is.EqualTo(1));
                Assert.That(target.T1.Number, Is.EqualTo(11));
                Assert.That(target.T1.Reference, Is.SameAs(reference));
                Assert.That(target.T1.Reference.Value, Is.EqualTo(2));
            }
            finally { parameters.Return(); }
        }

        [Test]
        public void ApplyTo_UsesMatchingTypedSetterForOneTwoAndThreeValues()
        {
            var target = new Target();
            var first = new ValueArgs { Number = 1 };
            var second = new ValueArgs { Number = 2 };
            var third = new ValueArgs { Number = 3 };
            string secondText = "second";
            string thirdText = "third";
            bool enabled = true;

            var one = TParamsObject<ValueArgs>.Rent(in first, target);
            var two = TParamsObject<ValueArgs, string>.Rent(in second, in secondText, target);
            var three = TParamsObject<ValueArgs, string, bool>.Rent(in third, in thirdText, in enabled, target);
            try
            {
                one.ApplyTo();
                Assert.That(target.LastArity, Is.EqualTo(1));
                Assert.That(target.T1.Number, Is.EqualTo(1));

                two.ApplyTo();
                Assert.That(target.LastArity, Is.EqualTo(2));
                Assert.That(target.T1.Number, Is.EqualTo(2));
                Assert.That(target.T2, Is.EqualTo("second"));

                three.ApplyTo();
                Assert.That(target.LastArity, Is.EqualTo(3));
                Assert.That(target.T1.Number, Is.EqualTo(3));
                Assert.That(target.T2, Is.EqualTo("third"));
                Assert.That(target.T3, Is.True);

                Assert.That(one.TryApplyTo(target), Is.True);
                Assert.That(target.LastArity, Is.EqualTo(1));
                Assert.That(target.T1.Number, Is.EqualTo(1));
                Assert.That(two.TryApplyTo(target), Is.True);
                Assert.That(target.LastArity, Is.EqualTo(2));
                Assert.That(target.T1.Number, Is.EqualTo(2));
                Assert.That(target.T2, Is.EqualTo("second"));
                Assert.That(three.TryApplyTo(target), Is.True);
                Assert.That(target.LastArity, Is.EqualTo(3));
                Assert.That(target.T1.Number, Is.EqualTo(3));
                Assert.That(target.T2, Is.EqualTo("third"));
                Assert.That(target.T3, Is.True);
            }
            finally
            {
                one.Return();
                two.Return();
                three.Return();
            }
        }

        [Test]
        public void OutstandingParameters_AreIndependent()
        {
            var firstValue = new ValueArgs { Number = 1 };
            var secondValue = new ValueArgs { Number = 2 };
            var target = new Target();
            var first = TParamsObject<ValueArgs>.Rent(in firstValue, target);
            var second = TParamsObject<ValueArgs>.Rent(in secondValue, target);

            try
            {
                Assert.That(first, Is.Not.SameAs(second));
                second.ApplyTo();
                Assert.That(target.T1.Number, Is.EqualTo(2));
                first.ApplyTo();
                Assert.That(target.T1.Number, Is.EqualTo(1));
            }
            finally
            {
                first.Return();
                second.Return();
            }
        }

        [Test]
        public void ReturnedParameters_AreReusedWithNewValues()
        {
            ObjectPool<TParamsObject<ReuseValue>>.Shared.Clear();
            var firstValue = new ReuseValue { Number = 1 };
            var previousTarget = new ReuseTarget();
            var first = TParamsObject<ReuseValue>.Rent(in firstValue, previousTarget);
            first.Return();

            var secondValue = new ReuseValue { Number = 2 };
            var second = TParamsObject<ReuseValue>.Rent(in secondValue);
            try
            {
                var target = new ReuseTarget();
                Assert.That(second, Is.SameAs(first));
                second.ApplyTo();
                Assert.That(previousTarget.Calls, Is.Zero);
                Assert.That(second.TryApplyTo(target), Is.True);
                Assert.That(target.T1.Number, Is.EqualTo(2));
            }
            finally { second.Return(); }
        }

        [Test]
        public void Return_ReleasesReferencesForAllArities()
        {
            var references = RentAndReturnReferences();
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();

            foreach (var reference in references) Assert.That(reference.IsAlive, Is.False);
        }

        [Test]
        public void SetterFailure_PropagatesAndParametersCanBeReturned()
        {
            ObjectPool<TParamsObject<ValueArgs>>.Shared.Clear();
            var value = new ValueArgs { Number = 7 };
            var target = new Target { ThrowOnSet = true };
            var parameters = TParamsObject<ValueArgs>.Rent(in value, target);
            try
            {
                Assert.Throws<InvalidOperationException>(() => parameters.ApplyTo());
                Assert.Throws<InvalidOperationException>(() => parameters.TryApplyTo(target));
            }
            finally { parameters.Return(); }

            target.ThrowOnSet = false;
            var reused = TParamsObject<ValueArgs>.Rent(in value, target);
            try
            {
                Assert.That(reused, Is.SameAs(parameters));
                reused.ApplyTo();
                Assert.That(target.T1.Number, Is.EqualTo(7));
            }
            finally { reused.Return(); }
        }

        [Test]
        public void TryApplyTo_ReturnsFalseForNullOrDifferentParameterTypes()
        {
            int value = 7;
            string text = "room";
            bool enabled = true;
            ITParamsObject one = TParamsObject<int>.Rent(in value);
            ITParamsObject two = TParamsObject<int, string>.Rent(in value, in text);
            ITParamsObject three = TParamsObject<int, string, bool>.Rent(in value, in text, in enabled);
            var incompatible = new Target();
            try
            {
                Assert.That(one.TryApplyTo(null), Is.False);
                Assert.That(two.TryApplyTo(null), Is.False);
                Assert.That(three.TryApplyTo(null), Is.False);
                Assert.That(one.TryApplyTo(incompatible), Is.False);
                Assert.That(two.TryApplyTo(incompatible), Is.False);
                Assert.That(three.TryApplyTo(incompatible), Is.False);
            }
            finally
            {
                one.Return();
                two.Return();
                three.Return();
            }
        }

        [Test]
        public void Rent_OptionallyBindsTargetForApplyTo()
        {
            var value = new ValueArgs { Number = 7 };
            var first = new Target();
            var second = new Target();
            var unbound = TParamsObject<ValueArgs>.Rent(in value);
            var firstParameters = TParamsObject<ValueArgs>.Rent(in value, first);
            var secondParameters = TParamsObject<ValueArgs>.Rent(in value, second);
            try
            {
                unbound.ApplyTo();
                Assert.That(first.Calls, Is.Zero);
                Assert.That(second.Calls, Is.Zero);

                firstParameters.ApplyTo();
                firstParameters.ApplyTo();
                Assert.That(first.Calls, Is.EqualTo(2));

                secondParameters.ApplyTo();
                Assert.That(first.Calls, Is.EqualTo(2));
                Assert.That(second.Calls, Is.EqualTo(1));
                Assert.That(second.T1.Number, Is.EqualTo(7));
            }
            finally
            {
                unbound.Return();
                firstParameters.Return();
                secondParameters.Return();
            }
        }

        [Test]
        public void TryApplyTo_UsesSuppliedTargetWithoutChangingBinding()
        {
            var value = new ValueArgs { Number = 7 };
            var bound = new Target();
            var other = new Target();
            var unboundParameters = TParamsObject<ValueArgs>.Rent(in value);
            var boundParameters = TParamsObject<ValueArgs>.Rent(in value, bound);
            try
            {
                ITParamsObject untyped = unboundParameters;
                Assert.That(untyped.TryApplyTo(other), Is.True);
                Assert.That(other.Calls, Is.EqualTo(1));
                Assert.That(other.T1.Number, Is.EqualTo(7));
                untyped.ApplyTo();
                Assert.That(other.Calls, Is.EqualTo(1));

                untyped = boundParameters;
                Assert.That(untyped.TryApplyTo(other), Is.True);
                untyped.ApplyTo();
                Assert.That(bound.Calls, Is.EqualTo(1));
                Assert.That(bound.T1.Number, Is.EqualTo(7));
                Assert.That(other.Calls, Is.EqualTo(2));
            }
            finally
            {
                unboundParameters.Return();
                boundParameters.Return();
            }
        }

        [Test]
        public void UntypedParameters_ApplyTheSuppliedArrayAtApplyTime()
        {
            var values = new object[] { 1 };
            var target = new UntypedTarget();
            ITParamsObject parameters = TParamsObject.Rent(values, target);
            try
            {
                values[0] = 2;
                Assert.That(target.ArraySets, Is.Zero);
                parameters.ApplyTo();
                Assert.That(target.ArraySets, Is.EqualTo(1));
                Assert.That(target.Values, Is.SameAs(values));
                Assert.That(target.Values[0], Is.EqualTo(2));
                Assert.That(target.DefaultSets, Is.Zero);
            }
            finally { parameters.Return(); }
        }

        [Test]
        public void UntypedParameters_DefaultAndNullArrayStayDistinctWhenReused()
        {
            ObjectPool<TParamsObject>.Shared.Clear();
            var target = new UntypedTarget();
            var defaults = TParamsObject.RentDefault(target);
            defaults.ApplyTo();
            defaults.Return();

            var array = TParamsObject.Rent(null, target);
            try
            {
                Assert.That(array, Is.SameAs(defaults));
                array.ApplyTo();
                Assert.That(target.DefaultSets, Is.EqualTo(1));
                Assert.That(target.ArraySets, Is.EqualTo(1));
                Assert.That(target.Values, Is.Null);
            }
            finally { array.Return(); }

            var reused = TParamsObject.RentDefault(target);
            try
            {
                Assert.That(reused, Is.SameAs(array));
                reused.ApplyTo();
                Assert.That(target.DefaultSets, Is.EqualTo(2));
                Assert.That(target.ArraySets, Is.EqualTo(1));
            }
            finally { reused.Return(); }
        }

        [Test]
        public void UntypedParameters_TryApplyToDoesNotChangeBoundTarget()
        {
            var values = new object[] { 7 };
            var bound = new UntypedTarget();
            var other = new UntypedTarget();
            ITParamsObject unbound = TParamsObject.Rent(values);
            ITParamsObject defaults = TParamsObject.RentDefault(bound);
            try
            {
                unbound.ApplyTo();
                Assert.That(unbound.TryApplyTo(null), Is.False);
                Assert.That(unbound.TryApplyTo(other), Is.True);
                Assert.That(other.Values, Is.SameAs(values));
                unbound.ApplyTo();
                Assert.That(other.ArraySets, Is.EqualTo(1));

                Assert.That(defaults.TryApplyTo(null), Is.False);
                Assert.That(defaults.TryApplyTo(other), Is.True);
                defaults.ApplyTo();
                Assert.That(other.DefaultSets, Is.EqualTo(1));
                Assert.That(bound.DefaultSets, Is.EqualTo(1));
            }
            finally
            {
                unbound.Return();
                defaults.Return();
            }
        }

        [Test]
        public void UntypedParameters_PropagateSetterExceptions()
        {
            var target = new UntypedTarget { ThrowOnSet = true };
            ITParamsObject array = TParamsObject.Rent(null, target);
            ITParamsObject defaults = TParamsObject.RentDefault(target);
            try
            {
                Assert.That(Assert.Throws<InvalidOperationException>(() => array.ApplyTo()), Is.SameAs(target.Failure));
                Assert.That(Assert.Throws<InvalidOperationException>(() => defaults.TryApplyTo(target)), Is.SameAs(target.Failure));
            }
            finally
            {
                array.Return();
                defaults.Return();
            }
        }

        [Test]
        public void RentApplyAndReturn_WarmedUntypedParametersDoNotAllocate()
        {
            var allocated = AllocationCounter();
            var target = new UntypedTarget();
            var values = new object[] { target };
            for (int i = 0; i < 32; i++) ApplyUntyped(target, values);
            allocated();

            long before = allocated();
            for (int i = 0; i < 1024; i++) ApplyUntyped(target, values);
            long bytes = allocated() - before;

            Assert.That(bytes, Is.Zero);
        }

        [Test]
        public void RentApplyAndReturn_WarmedTypedParametersDoNotAllocate()
        {
            var allocated = AllocationCounter();
            var target = new Target();
            ITParams incompatible = new ReuseTarget();
            var value = new ValueArgs { Number = 7 };
            string text = "room";
            bool enabled = true;
            for (int i = 0; i < 32; i++) ApplyAll(target, incompatible, in value, in text, in enabled);
            allocated();

            long before = allocated();
            for (int i = 0; i < 1024; i++) ApplyAll(target, incompatible, in value, in text, in enabled);
            long bytes = allocated() - before;

            Assert.That(bytes, Is.Zero);
        }

        private static Func<long> AllocationCounter()
        {
            var method = typeof(GC).GetMethod("GetAllocatedBytesForCurrentThread", BindingFlags.Public | BindingFlags.Static);
            if (method == null) Assert.Ignore("This runtime has no per-thread allocation counter.");
            return (Func<long>)Delegate.CreateDelegate(typeof(Func<long>), method);
        }

        private static void ApplyUntyped(UntypedTarget target, object[] values)
        {
            ITParamsObject array = TParamsObject.Rent(values, target);
            array.ApplyTo();
            array.TryApplyTo(target);
            array.TryApplyTo(null);
            array.Return();
            ITParamsObject defaults = TParamsObject.RentDefault(target);
            defaults.ApplyTo();
            defaults.TryApplyTo(target);
            defaults.TryApplyTo(null);
            defaults.Return();
        }

        private static void ApplyAll(Target target, ITParams incompatible, in ValueArgs value, in string text, in bool enabled)
        {
            var one = TParamsObject<ValueArgs>.Rent(in value, target);
            one.ApplyTo();
            one.TryApplyTo(target);
            one.TryApplyTo(incompatible);
            one.Return();
            var two = TParamsObject<ValueArgs, string>.Rent(in value, in text, target);
            two.ApplyTo();
            two.TryApplyTo(target);
            two.TryApplyTo(incompatible);
            two.Return();
            var three = TParamsObject<ValueArgs, string, bool>.Rent(in value, in text, in enabled, target);
            three.ApplyTo();
            three.TryApplyTo(target);
            three.TryApplyTo(incompatible);
            three.Return();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static WeakReference[] RentAndReturnReferences()
        {
            var first = new MutableReference();
            var second = new MutableReference();
            var third = new MutableReference();
            var fourth = new MutableReference();
            var fifth = new MutableReference();
            var sixth = new MutableReference();
            var firstTarget = new Target();
            var secondTarget = new Target();
            var thirdTarget = new Target();
            var untypedValue = new MutableReference();
            var untypedValues = new object[] { untypedValue };
            var untypedTarget = new UntypedTarget();
            var defaultTarget = new UntypedTarget();
            var references = new[]
            {
                new WeakReference(first), new WeakReference(second), new WeakReference(third),
                new WeakReference(fourth), new WeakReference(fifth), new WeakReference(sixth),
                new WeakReference(firstTarget), new WeakReference(secondTarget), new WeakReference(thirdTarget),
                new WeakReference(untypedValue), new WeakReference(untypedValues),
                new WeakReference(untypedTarget), new WeakReference(defaultTarget)
            };
            var nested = new ValueArgs { Reference = fifth };
            TParamsObject<MutableReference>.Rent(in first).Return();
            TParamsObject<MutableReference, MutableReference>.Rent(in second, in third).Return();
            TParamsObject<MutableReference, ValueArgs, MutableReference>.Rent(in fourth, in nested, in sixth).Return();
            var value = default(ValueArgs);
            string text = null;
            bool enabled = false;
            var one = TParamsObject<ValueArgs>.Rent(in value, firstTarget);
            var two = TParamsObject<ValueArgs, string>.Rent(in value, in text, secondTarget);
            var three = TParamsObject<ValueArgs, string, bool>.Rent(in value, in text, in enabled, thirdTarget);
            one.Return();
            two.Return();
            three.Return();
            TParamsObject.Rent(untypedValues, untypedTarget).Return();
            TParamsObject.RentDefault(defaultTarget).Return();
            return references;
        }

        private struct ValueArgs
        {
            public int Number;
            public MutableReference Reference;
        }

        private struct ReuseValue { public int Number; }
        private sealed class MutableReference { public int Value; }

        private sealed class UntypedTarget : ITParams
        {
            public readonly Exception Failure = new InvalidOperationException("setter failed");
            public object[] Values;
            public int DefaultSets, ArraySets;
            public bool ThrowOnSet;

            public void SetParamsDefault()
            {
                if (ThrowOnSet) throw Failure;
                DefaultSets++;
            }

            public void SetParams(object[] values)
            {
                if (ThrowOnSet) throw Failure;
                Values = values;
                ArraySets++;
            }
        }

        private sealed class Target : ITParams<ValueArgs>, ITParams<ValueArgs, string>, ITParams<ValueArgs, string, bool>
        {
            private ValueArgs _value;
            private string _text;
            private bool _enabled;
            public int Calls;
            public int LastArity;
            public bool ThrowOnSet;
            public ref readonly ValueArgs T1 => ref _value;
            public ref readonly string T2 => ref _text;
            public ref readonly bool T3 => ref _enabled;

            public void SetParams(in ValueArgs value)
            {
                if (ThrowOnSet) throw new InvalidOperationException("setter failed");
                _value = value;
                Calls++;
                LastArity = 1;
            }

            public void SetParams(in ValueArgs value, in string text)
            {
                _value = value;
                _text = text;
                Calls++;
                LastArity = 2;
            }

            public void SetParams(in ValueArgs value, in string text, in bool enabled)
            {
                _value = value;
                _text = text;
                _enabled = enabled;
                Calls++;
                LastArity = 3;
            }

            public void SetParams(object[] values) => throw new NotSupportedException();
        }

        private sealed class ReuseTarget : ITParams<ReuseValue>
        {
            private ReuseValue _value;
            public int Calls;
            public ref readonly ReuseValue T1 => ref _value;
            public void SetParams(in ReuseValue value) { _value = value; Calls++; }
            public void SetParams(object[] values) => throw new NotSupportedException();
        }
    }
}
