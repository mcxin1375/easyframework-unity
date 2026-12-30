namespace EasyFramework
{
    /// <summary>窗口关闭或销毁时结束仍在等待的结果。自定义窗口可按需实现取消处理。</summary>
    public interface IWindowAwaiter
    {
        void CancelWait() { }
    }

    /// <summary>在 partial 窗口中声明此接口，由生成器为每个实例提供独立的结果等待。</summary>
    public interface IWindowAwaiter<T> : IWindowAwaiter
    {
        /// <summary>完成当前等待。未开始等待或已完成时返回 false。</summary>
        bool TrySetResult(in T result);

        /// <summary>同一实例只允许一个未完成的等待。窗口关闭或销毁时尚未提交的结果会取消。</summary>
        ETask<T> WaitResultAsync();
    }
}
