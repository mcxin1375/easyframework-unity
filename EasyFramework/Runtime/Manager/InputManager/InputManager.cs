/*----------------------------------------------------------------
// author:Cookie(mcx)
// date:2018/3/1
// describe:
//----------------------------------------------------------------*/

using System;
using UnityEngine;

namespace EasyFramework
{
    public enum EInputType
    {
        Down,
        Hover,
        Up,
    }

    public class InputManager : Singleton<InputManager>, IInputManager, IFrameworkTick
    {
        // 可选程序集在启动时覆盖工厂。每轮 Play 仅重置实例，避免依赖注册回调的执行顺序。
        internal static Func<Action<EInputType, int, Vector2>, IInputProvider> CreateInputSystemProvider;
        internal IInputProvider Provider { get; private set; }
        private Action<EInputType, int, Vector2> _listeners;
        private FBehaviour _host;
        private bool _warned;

        public event Action<EInputType, int, Vector2> OnInputEvent
        {
            add
            {
                if (value == null) return;
                _listeners += value;
                if (Provider != null) return;

#if ENABLE_LEGACY_INPUT_MANAGER
                Provider = new LegacyInputProvider(Dispatch);
#elif ENABLE_INPUT_SYSTEM
                Provider = CreateInputSystemProvider?.Invoke(Dispatch);
#endif
                if (Provider == null)
                {
                    if (!_warned)
                        FDebug.LogWarning("未找到可用的输入实现，请检查 Active Input Handling 和 com.unity.inputsystem。");
                    _warned = true;
                    return;
                }

                _host = FBehaviour.Instance;
                _host.Add(this);
            }
            remove
            {
                _listeners -= value;
                if (_listeners == null) Stop();
            }
        }

        private void Stop()
        {
            if (_host != null) _host.Remove(this);
            _host = null;
            Provider?.Dispose();
            Provider = null;
        }

        protected override void OnDestroy()
        {
            _listeners = null;
            Stop();
        }

        void IFrameworkTick.OnUpdate() => Provider?.Update();
        void IFrameworkTick.OnLateUpdate() { }
        void IFrameworkTick.OnDestroy() => OnDestroy();

        private void Dispatch(EInputType type, int pointerId, Vector2 position)
        {
            try { _listeners?.Invoke(type, pointerId, position); }
            catch (Exception error) { FDebug.LogException(error); }
        }
    }
}
