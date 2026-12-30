/*----------------------------------------------------------------
// author:Cookie(mcx)
// date:2018/3/1
// describe:
//----------------------------------------------------------------*/

using System.Collections.Generic;
using UnityEngine;

namespace EasyFramework.Profiler
{
    public class ErrorGUIBehaviour : MonoBehaviour
    {
        private GUIContent _labelContent = new GUIContent();
        private GUIStyle _labelStyle;
        private GUIStyle _buttonStyle;
        private Texture2D _bgTexture;
        private Texture2D _btnTexture;
        
        private Vector2 _scrollPos;
        private ProfilerPointer _pointer;
        private IInputManager _input;
        private static Rect CloseRect => new(Screen.width - 200, 50, 130, 50);
        private static Rect ClearRect => new(Screen.width - 350, 50, 130, 50);
        private float _scrollStartY;
        
        private readonly Stack<Message> _logStack = new();

        private ProfilerSettings Settings => ProfilerSettings.Instance;

        void Awake()
        {
            if (_bgTexture == null)
            {
                _bgTexture = new Texture2D(1, 1);
                _bgTexture.SetPixel(0, 0, Settings.errorBgColor);
                _bgTexture.Apply();
            }
            if (_btnTexture == null)
            {
                _btnTexture = new Texture2D(1, 1);
                _btnTexture.SetPixel(0, 0, new Color(0.4f, 0.4f, 0.4f, 1));
                _btnTexture.Apply();
            }
            
            _labelStyle = new GUIStyle()
            {
                fontSize = Settings.errorFontSize,
                contentOffset = new Vector2(10, 10),
                wordWrap = true,
                normal = { background = _bgTexture, textColor = Settings.errorFontColor },
            };
            
            _buttonStyle = new GUIStyle
            {
                fontSize = Settings.errorFontSize,
                alignment = TextAnchor.MiddleCenter,
                normal = { background = _btnTexture, textColor = Color.white }
            };
        }

        private void OnEnable() => UpdateInputBlocker();

        private void OnDisable()
        {
            StopListening();
            SetInputBlocked(false);
        }

        private void StopListening()
        {
            if (_input != null) _input.OnInputEvent -= OnInputAction;
            _input = null;
            _pointer = default;
        }

        private void OnGUI()
        {
            if (_logStack.Count == 0) return;

            if (!_logStack.TryPeek(out var logMessage)) return;
            
            _labelContent.text = logMessage.ToString();
            var labelHeight = _labelStyle.CalcHeight(_labelContent, Screen.width) + 100;
            if (labelHeight < Screen.height) labelHeight = Screen.height;
            var viewRect = new Rect(0, 0, Screen.width, Screen.height);
            var fullRect = new Rect(0, 0, Screen.width, labelHeight);
           
            _scrollPos = GUI.BeginScrollView(viewRect, _scrollPos, fullRect);
            GUI.Label(new Rect(0, 0, Screen.width, labelHeight), _labelContent, _labelStyle);
            GUI.EndScrollView();

            GUI.Label(CloseRect, "Close", _buttonStyle);
            GUI.Label(ClearRect, $"Clear({_logStack.Count})", _buttonStyle);
        }

        private void OnClearLog()
        {
            _logStack.Clear();
            UpdateInputBlocker();
        }

        private void OnCloseLog()
        {
            if (_logStack.Count > 0) _logStack.TryPop(out _);
            UpdateInputBlocker();
        }

        public void AddLog(string condition, string stackTrace, LogType type)
        {
            switch (type)
            {
                case LogType.Error:
                case LogType.Assert:
                case LogType.Exception:
                    _logStack.Push(new Message(condition, stackTrace, type));
                    UpdateInputBlocker();
                    break;
            }
        }

        private void UpdateInputBlocker()
        {
            bool visible = _logStack.Count > 0 && isActiveAndEnabled;
            if (visible && _input == null)
            {
                _input = F.InputManager;
                _input.OnInputEvent += OnInputAction;
            }
            else if (!visible) StopListening();
            SetInputBlocked(visible);
        }

        private void SetInputBlocked(bool blocked)
        {
            if (ProfilerManager.HasInstance()) ProfilerManager.Instance.SetInputBlocked(this, blocked);
        }

        private void OnInputAction(EInputType type, int id, Vector2 position)
        {
            if (!_pointer.Track(type, id, position)) return;
            switch (type)
            {
                case EInputType.Down:
                    _scrollStartY = _scrollPos.y;
                    break;
                case EInputType.Hover:
                    _scrollPos.y = _scrollStartY + (_pointer.Start.y - _pointer.Position.y) * 3;
                    break;
                case EInputType.Up:
                    if (_pointer.Clicked(CloseRect)) OnCloseLog();
                    else if (_pointer.Clicked(ClearRect)) OnClearLog();
                    break;
            }
        }

        private readonly struct Message
        {
            public readonly string Condition;
            public readonly string StackTrace;
            public readonly LogType LogType;
            public Message(string condition, string stackTrace, LogType logType)
            {
                Condition = condition;
                StackTrace = stackTrace;
                LogType = logType;
            }
            public override string ToString()
            {
                return $"LogType:{LogType}\n\ncondition:\n{Condition}\n\nstackTrace:\n{StackTrace}";
            }
        }
    }
}
