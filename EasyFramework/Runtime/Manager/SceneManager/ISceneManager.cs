using System.Collections.Generic;

namespace EasyFramework
{
    /// <summary>在 Unity 主线程管理业务场景。相同类型按顺序进入或退出，只保留最新的待处理请求，被替换的请求取消。</summary>
    public interface ISceneManager
    {
        /// <summary>栈顶场景，空栈返回 null。进入回调结束前就可能成为栈顶。</summary>
        IScene ActiveScene { get; }
        /// <summary>按进入顺序排列的实时视图。跨 await 保存列表时需复制。</summary>
        IReadOnlyList<IScene> EnterList { get; }

        /// <summary>检查场景是否在栈中，不能替代等待进入操作。</summary>
        bool HasEnter<T>() where T : class, IScene, new();
        /// <summary>检查场景是否是当前栈顶。</summary>
        bool HasActive<T>() where T : class, IScene, new();
        /// <summary>获取已创建的实例，未创建返回 null。退出后仍可能命中缓存。</summary>
        T GetScene<T>() where T : class, IScene;

        /// <summary>进入并等待回调完成。进入异常向外传播，已入栈的实例需要调用方决定是否退出。</summary>
        ETask<T> EnterAsync<T>() where T : class, IScene, new();
        /// <summary>在本次进入开始时设置参数，完成后返回实例。参数或进入回调的异常向调用方传播。</summary>
        ETask<T> EnterAsync<T, T1>(in T1 p1) where T : class, IScene, ITParams<T1>, new();
        /// <summary>在本次进入开始时设置参数，完成后返回实例。参数或进入回调的异常向调用方传播。</summary>
        ETask<T> EnterAsync<T, T1, T2>(in T1 p1, in T2 p2) where T : class, IScene, ITParams<T1, T2>, new();
        /// <summary>在本次进入开始时设置参数，完成后返回实例。参数或进入回调的异常向调用方传播。</summary>
        ETask<T> EnterAsync<T, T1, T2, T3>(in T1 p1, in T2 p2, in T3 p3) where T : class, IScene, ITParams<T1, T2, T3>, new();

        /// <summary>退出指定场景。无活动请求且未入栈时直接完成，退出回调异常只记录。</summary>
        ETask ExitAsync<T>() where T : class, IScene;

        /// <summary>等待已知场景退出，包含请求中的实例。</summary>
        ETask ExitAllAsync();
    }
}
