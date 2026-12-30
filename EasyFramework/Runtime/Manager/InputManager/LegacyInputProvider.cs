#if ENABLE_LEGACY_INPUT_MANAGER
using System;
using UnityEngine;

namespace EasyFramework
{
    internal sealed class LegacyInputProvider : IInputProvider
    {
        private Action<EInputType, int, Vector2> _dispatch;

        internal LegacyInputProvider(Action<EInputType, int, Vector2> dispatch) => _dispatch = dispatch;

        public void Update()
        {
            int count = Input.touchCount;
            for (int i = 0; i < count; i++)
            {
                var touch = Input.GetTouch(i);
                var type = touch.phase switch
                {
                    TouchPhase.Began => EInputType.Down,
                    TouchPhase.Ended or TouchPhase.Canceled => EInputType.Up,
                    _ => EInputType.Hover
                };
                _dispatch?.Invoke(type, touch.fingerId + 1, touch.position);
            }

            if (count != 0 || !Input.mousePresent) return;
            for (int i = 0; i < 3; i++)
            {
                bool down = Input.GetMouseButtonDown(i);
                if (down)
                    _dispatch?.Invoke(EInputType.Down, 1001 + i, Input.mousePosition);
                else if (Input.GetMouseButton(i))
                    _dispatch?.Invoke(EInputType.Hover, 1001 + i, Input.mousePosition);
                if (Input.GetMouseButtonUp(i))
                    _dispatch?.Invoke(EInputType.Up, 1001 + i, Input.mousePosition);
            }
        }

        public void Dispose() => _dispatch = null;
    }
}
#endif
