using UnityEngine;

namespace EasyFramework.Profiler
{
    // 面板只跟踪一个触点或鼠标左键。拖动一旦越过阈值，移回按钮也不会触发点击。
    internal struct ProfilerPointer
    {
        private int _id;
        private bool _dragged;
        internal Vector2 Start { get; private set; }
        internal Vector2 Position { get; private set; }
        internal bool Clicked(Rect rect) => !_dragged && rect.Contains(Start) && rect.Contains(Position);

        internal bool Track(EInputType type, int id, Vector2 screen)
        {
            if (id > 1001) return false;
            var position = new Vector2(screen.x, Screen.height - screen.y);
            if (type == EInputType.Down)
            {
                if (_id != 0 && _id != id) return false;
                _id = id;
                _dragged = false;
                Start = position;
            }
            if (_id != id) return false;
            Position = position;
            _dragged |= (position - Start).sqrMagnitude > 100;
            if (type == EInputType.Up) _id = 0;
            return true;
        }
    }
}
