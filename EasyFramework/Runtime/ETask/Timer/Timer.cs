/*----------------------------------------------------------------
// author:Cookie(mcx)
// date:2018/3/1
// describe:计时器
//----------------------------------------------------------------*/

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;

namespace EasyFramework
{
    public interface ITimerObject
    {
        /// <summary>返回 false 后计时器在下一次检查时移除。未实现时需主动移除。</summary>
        bool Alive => true;
    }

    public class Timer
    {
        private readonly ConcurrentDictionary<Guid, TimerTask> _timerDict = new();
        private readonly Queue<Guid> _updateList = new(128);
        private bool _needRefresh = true;

        public void Dispose()
        {
            foreach (var token in _timerDict.Keys) Remove(token);
            _updateList.Clear();
        }

        public void Tick()
        {
            if (_needRefresh)
            {
                _needRefresh = false;
                _updateList.Clear();
                foreach (var key in _timerDict.Keys) _updateList.Enqueue(key);
            }

            foreach (var guid in _updateList)
            {
                if (!_timerDict.TryGetValue(guid, out var task)) continue;
                try
                {
                    if (task.Tick()) continue;
                }
                catch (Exception e) { FDebug.LogError(e); }
                // 回调可以移除自己并复用同一对象，始终只移除快照里的原令牌。
                Remove(guid);
            }
        }

        /// <summary>按游戏时钟等待 interval 秒，调用一次并移除。</summary>
        public Guid Add(float interval, Action action, ITimerObject obj = null)
            => Add(TimerTask.Create(interval, action, null, obj));

        /// <summary>每隔 interval 秒调用一次，返回 true 继续，false 停止。</summary>
        public Guid Add(float interval, Func<bool> func, ITimerObject obj = null)
            => Add(TimerTask.Create(interval, null, func, obj));

        private Guid Add(TimerTask task)
        {
            _timerDict[task.Token] = task;
            _needRefresh = true;
            return task.Token;
        }

        public void Remove(Guid guid)
        {
            if (!_timerDict.TryRemove(guid, out var task)) return;
            _needRefresh = true;
            task.Return();
        }

        sealed class TimerTask
        {
            public Guid Token;
            private float _interval;
            private float _triggerTime;
            private ITimerObject _timerObject;
            private Action _action;
            private Func<bool> _delegate;

            public bool Tick()
            {
                if (_timerObject is { Alive: false }) return false;
                if (ETask.Time < _triggerTime) return true;
                if (_delegate != null)
                {
                    _triggerTime += _interval;
                    return _delegate();
                }

                _action?.Invoke();
                return false;
            }

            public void Return()
            {
                _timerObject = null;
                _action = null;
                _delegate = null;
                ObjectPool<TimerTask>.Shared.Return(this);
            }

            public static TimerTask Create(float interval, Action action, Func<bool> del, ITimerObject timerObject)
            {
                var source = ObjectPool<TimerTask>.Shared.Rent();
                source.Token = Guid.NewGuid();
                source._interval = interval;
                source._triggerTime = ETask.Time + interval;
                source._action = action;
                source._delegate = del;
                source._timerObject = timerObject;
                return source;
            }
        }
    }
}