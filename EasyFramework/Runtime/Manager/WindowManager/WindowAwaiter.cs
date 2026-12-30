using System;

namespace EasyFramework
{
    /// <summary>每个窗口实例持有一个等待源。提交结果或取消后可再次等待。</summary>
    public struct WindowAwaiter<T>
    {
        private ETaskCompletionSource<T> _pending;

        public ETask<T> WaitResultAsync()
        {
            if (_pending != null) throw new InvalidOperationException("当前窗口已有未完成的结果等待。");
            _pending = new ETaskCompletionSource<T>();
            return _pending.Task;
        }

        public bool TrySetResult(in T result)
        {
            // 续体可能立即开始下一次等待。
            var pending = _pending;
            _pending = null;
            return pending != null && pending.TrySetResult(result);
        }

        public void CancelWait()
        {
            var pending = _pending;
            _pending = null;
            pending?.TrySetCanceled();
        }
    }
}
