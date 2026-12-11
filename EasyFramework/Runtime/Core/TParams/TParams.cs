
namespace EasyFramework
{
    public interface ITParamsObject
    {
        void ApplyTo();
        bool TryApplyTo(ITParams target);
        void Return();
    }

    public sealed class TParamsObject : ITParamsObject, IObjectPoolEvent
    {
        private object[] _values;
        private ITParams _target;
        private bool _useDefault;

        public static TParamsObject Rent(object[] values, ITParams target = null)
        {
            var parameters = ObjectPool<TParamsObject>.Shared.Rent();
            parameters._values = values;
            parameters._target = target;
            parameters._useDefault = false;
            return parameters;
        }

        public static TParamsObject RentDefault(ITParams target = null)
        {
            var parameters = ObjectPool<TParamsObject>.Shared.Rent();
            parameters._values = null;
            parameters._target = target;
            parameters._useDefault = true;
            return parameters;
        }

        public void ApplyTo()
        {
            if (_target != null) Apply(_target);
        }

        public bool TryApplyTo(ITParams target)
        {
            if (target == null) return false;
            Apply(target);
            return true;
        }

        private void Apply(ITParams target)
        {
            if (_useDefault) target.SetParamsDefault();
            else target.SetParams(_values);
        }

        public void Return() => ObjectPool<TParamsObject>.Shared.Return(this);
        void IObjectPoolEvent.OnReturn()
        {
            _values = null;
            _target = null;
            _useDefault = false;
        }
    }

    public sealed class TParamsObject<TValue1> : ITParamsObject, IObjectPoolEvent
    {
        private TValue1 _value1;
        private ITParams<TValue1> _target;

        public static TParamsObject<TValue1> Rent(in TValue1 value1, ITParams<TValue1> target = null)
        {
            var parameters = ObjectPool<TParamsObject<TValue1>>.Shared.Rent();
            parameters._value1 = value1;
            parameters._target = target;
            return parameters;
        }

        public void ApplyTo() => _target?.SetParams(in _value1);
        public bool TryApplyTo(ITParams target)
        {
            if (target is not ITParams<TValue1> parameters) return false;
            parameters.SetParams(in _value1);
            return true;
        }
        public void Return() => ObjectPool<TParamsObject<TValue1>>.Shared.Return(this);
        void IObjectPoolEvent.OnReturn()
        {
            _value1 = default;
            _target = null;
        }
    }

    public sealed class TParamsObject<TValue1, TValue2> : ITParamsObject, IObjectPoolEvent
    {
        private TValue1 _value1;
        private TValue2 _value2;
        private ITParams<TValue1, TValue2> _target;

        public static TParamsObject<TValue1, TValue2> Rent(in TValue1 value1, in TValue2 value2, ITParams<TValue1, TValue2> target = null)
        {
            var parameters = ObjectPool<TParamsObject<TValue1, TValue2>>.Shared.Rent();
            parameters._value1 = value1;
            parameters._value2 = value2;
            parameters._target = target;
            return parameters;
        }

        public void ApplyTo() => _target?.SetParams(in _value1, in _value2);
        public bool TryApplyTo(ITParams target)
        {
            if (target is not ITParams<TValue1, TValue2> parameters) return false;
            parameters.SetParams(in _value1, in _value2);
            return true;
        }
        public void Return() => ObjectPool<TParamsObject<TValue1, TValue2>>.Shared.Return(this);
        void IObjectPoolEvent.OnReturn()
        {
            _value1 = default;
            _value2 = default;
            _target = null;
        }
    }

    public sealed class TParamsObject<TValue1, TValue2, TValue3> : ITParamsObject, IObjectPoolEvent
    {
        private TValue1 _value1;
        private TValue2 _value2;
        private TValue3 _value3;
        private ITParams<TValue1, TValue2, TValue3> _target;

        public static TParamsObject<TValue1, TValue2, TValue3> Rent(in TValue1 value1, in TValue2 value2, in TValue3 value3, ITParams<TValue1, TValue2, TValue3> target = null)
        {
            var parameters = ObjectPool<TParamsObject<TValue1, TValue2, TValue3>>.Shared.Rent();
            parameters._value1 = value1;
            parameters._value2 = value2;
            parameters._value3 = value3;
            parameters._target = target;
            return parameters;
        }

        public void ApplyTo() => _target?.SetParams(in _value1, in _value2, in _value3);
        public bool TryApplyTo(ITParams target)
        {
            if (target is not ITParams<TValue1, TValue2, TValue3> parameters) return false;
            parameters.SetParams(in _value1, in _value2, in _value3);
            return true;
        }
        public void Return() => ObjectPool<TParamsObject<TValue1, TValue2, TValue3>>.Shared.Return(this);
        void IObjectPoolEvent.OnReturn()
        {
            _value1 = default;
            _value2 = default;
            _value3 = default;
            _target = null;
        }
    }
}
