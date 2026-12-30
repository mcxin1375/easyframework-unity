using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using UnityEngine.InputSystem.LowLevel;
using Input = UnityEngine.InputSystem.InputSystem;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace EasyFramework.InputSystem
{
    internal sealed class InputSystemProvider : IInputProvider
    {
        private readonly Action<EInputType, int, Vector2> _dispatch;
        private readonly Queue<(EInputType type, int id, Vector2 position)> _pending = new();
        private readonly List<(int device, int touch, Vector2 position, uint step)> _contacts = new();
        private readonly List<(int button, bool pressed, Vector2 position)> _changes = new();
        private readonly InputAction _buttons = new(type: InputActionType.PassThrough);
        private int _pressed;
        private Vector2 _mousePosition;
        private bool _disposed;

        internal InputSystemProvider(Action<EInputType, int, Vector2> dispatch)
        {
            _dispatch = dispatch;
            // 保存每次按键状态变化，避免一次更新内完整的快点击被最终状态覆盖。
            _buttons.AddBinding("<Mouse>/leftButton");
            _buttons.AddBinding("<Mouse>/rightButton");
            _buttons.AddBinding("<Mouse>/middleButton");
            _buttons.performed += OnButton;
            _buttons.Enable();
            EnhancedTouchSupport.Enable();
            Input.onAfterUpdate += Collect;
        }

        private static bool IsPlayerUpdate => InputState.currentUpdateType is
            InputUpdateType.Dynamic or InputUpdateType.Fixed or InputUpdateType.Manual;

        private void OnButton(InputAction.CallbackContext context)
        {
            if (!IsPlayerUpdate || context.control.device is not Mouse mouse) return;
            int index = context.control == mouse.leftButton ? 0 : context.control == mouse.rightButton ? 1 : 2;
            _changes.Add((index, context.ReadValueAsButton(), mouse.position.ReadValue()));
        }

        private void Collect()
        {
            if (_disposed || !IsPlayerUpdate) return;

            var touches = Touch.activeTouches;
            for (int i = 0; i < touches.Count; i++) CollectTouch(touches[i]);

            // 设备拔出、重置时可能没有 Ended 记录。
            for (int i = 0; i < _contacts.Count; i++)
            {
                var contact = _contacts[i];
                if (contact.device == 0 || contact.step == InputState.updateCount) continue;
                _pending.Enqueue((EInputType.Up, i + 1, contact.position));
                _contacts[i] = default;
            }

            var mouse = Mouse.current;
            if (mouse != null) _mousePosition = mouse.position.ReadValue();
            int changed = 0;
            if (touches.Count == 0 && mouse != null)
            {
                foreach (var change in _changes)
                {
                    int bit = 1 << change.button;
                    if (((_pressed & bit) != 0) == change.pressed) continue;
                    _pressed ^= bit;
                    changed |= bit;
                    _pending.Enqueue((change.pressed ? EInputType.Down : EInputType.Up, 1001 + change.button, change.position));
                }
            }
            _changes.Clear();

            // 触摸优先。切换设备时结束已有的鼠标按压，不为模拟鼠标再派发一份事件。
            for (int i = 0; i < 3; i++)
            {
                int bit = 1 << i;
                if ((_pressed & bit) == 0) continue;
                if (touches.Count != 0 || mouse == null)
                {
                    _pressed &= ~bit;
                    _pending.Enqueue((EInputType.Up, 1001 + i, _mousePosition));
                }
                else if ((changed & bit) == 0)
                    _pending.Enqueue((EInputType.Hover, 1001 + i, _mousePosition));
            }
        }

        private void CollectTouch(Touch touch)
        {
            int device = touch.screen.deviceId;
            int free = -1;
            int slot = -1;
            for (int i = 0; i < _contacts.Count; i++)
            {
                var contact = _contacts[i];
                if (contact.device == 0 && free < 0) free = i;
                if (contact.device != device || contact.touch != touch.touchId) continue;
                slot = i;
                break;
            }

            var position = touch.screenPosition;
            if (touch.phase is TouchPhase.Ended or TouchPhase.Canceled)
            {
                if (slot < 0) return;
                _pending.Enqueue((EInputType.Up, slot + 1, position));
                _contacts[slot] = default;
                return;
            }

            bool began = slot < 0;
            if (began)
            {
                slot = free >= 0 ? free : _contacts.Count;
                if (slot >= 1000) return;
                if (slot == _contacts.Count) _contacts.Add(default);
            }
            _contacts[slot] = (device, touch.touchId, position, InputState.updateCount);
            _pending.Enqueue((began ? EInputType.Down : EInputType.Hover, slot + 1, position));
        }

        public void Update()
        {
            // 只在框架 Update 派发，手动更新和多个 FixedUpdate 的事件按原顺序消费。
            int count = _pending.Count;
            while (count-- > 0 && _pending.TryDequeue(out var item))
                _dispatch(item.type, item.id, item.position);
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            Input.onAfterUpdate -= Collect;
            _buttons.performed -= OnButton;
            _buttons.Dispose();
            EnhancedTouchSupport.Disable();
            _pending.Clear();
        }
    }
}
