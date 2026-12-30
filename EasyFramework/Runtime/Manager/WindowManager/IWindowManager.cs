using System;
using UnityEngine;

namespace EasyFramework
{
    /// <summary>在 Unity 主线程管理窗口。每个类型缓存一个实例，层级和关闭后的缓存时间由 WindowConfig 指定。</summary>
    /// <remarks>先等待 F.InitializeAsync。层登记早于加载完成。打开期间的同类型请求返回 null，保留原请求。</remarks>
    public interface IWindowManager
    {
        /// <summary>UI 根对象，首次访问按框架设置创建。</summary>
        GameObject UIRoot { get; }
        /// <summary>根节点使用的 Unity 事件系统。</summary>
        UnityEngine.EventSystems.EventSystem EventSystem { get; }
        /// <summary>窗口画布的参考分辨率，以像素计。</summary>
        Vector2 Resolution { get; set; }
        /// <summary>启停 UI 事件派发，不会暂停窗口的帧更新。</summary>
        bool EventSystemEnabled { get; set; }

        /// <summary>同步打开或复用窗口。无参调用使用默认参数，加载冲突或打开失败时返回 null。</summary>
        T Open<T>() where T : class, IWindow, new();
        /// <summary>同步带参打开。参数在 OnOpen 前设置，加载冲突或打开失败时返回 null。</summary>
        T Open<T, T1>(T1 tk1) where T : class, IWindow, ITParams<T1>, new();
        /// <inheritdoc cref="Open{T,T1}(T1)"/>
        T Open<T, T1, T2>(T1 tk1, T2 tk2) where T : class, IWindow, ITParams<T1, T2>, new();
        /// <inheritdoc cref="Open{T,T1}(T1)"/>
        T Open<T, T1, T2, T3>(T1 tk1, T2 tk2, T3 tk3) where T : class, IWindow, ITParams<T1, T2, T3>, new();
        /// <summary>按动态类型打开。参数数组原样交给 SetParams，包括 null。类型已知时优先用泛型重载。</summary>
        IWindow Open(Type type, object[] tParams = null);

        /// <summary>异步打开或复用窗口。等待完成并确认非空后才能访问 WindowObject。</summary>
        /// <returns>已打开的窗口。加载冲突、加载中关闭或销毁、打开失败时返回 null。</returns>
        /// <remarks>在 OnWindowLoaded 绑定控件，在 OnOpen 读取本次参数。无参调用使用默认参数。</remarks>
        ETask<T> OpenAsync<T>() where T : class, IWindow, new();
        /// <summary>异步带参打开。预加载成功后、OnOpen 前应用参数。冲突、中途关闭或打开失败时返回 null。</summary>
        ETask<T> OpenAsync<T, T1>(T1 tk1) where T : class, IWindow, ITParams<T1>, new();
        /// <inheritdoc cref="OpenAsync{T,T1}(T1)"/>
        ETask<T> OpenAsync<T, T1, T2>(T1 tk1, T2 tk2) where T : class, IWindow, ITParams<T1, T2>, new();
        /// <inheritdoc cref="OpenAsync{T,T1}(T1)"/>
        ETask<T> OpenAsync<T, T1, T2, T3>(T1 tk1, T2 tk2, T3 tk3) where T : class, IWindow, ITParams<T1, T2, T3>, new();
        /// <summary>按动态类型异步打开。等待期间保留原数组引用，完成前请勿复用或修改数组。打开失败返回 null。</summary>
        ETask<IWindow> OpenAsync(Type type, object[] tParams = null);

        /// <summary>关闭并缓存已打开的窗口。加载中的窗口撤销登记，加载完成后释放。</summary>
        void Close(IWindow window);
        /// <inheritdoc cref="Close(IWindow)"/>
        void Close<T>() where T : class, IWindow, new();
        /// <summary>关闭指定层或组合层的所有登记窗口，包含仍在加载的窗口。</summary>
        void CloseLayer(UILayer uiLayer);
        /// <summary>关闭所有层的登记窗口，包含仍在加载的窗口。</summary>
        void CloseAll();

        /// <summary>移除缓存并销毁该实例。已经被替换的旧实例不会影响新窗口。</summary>
        void Destroy(IWindow window);
        /// <summary>销毁此类型的缓存实例。下次打开时会创建新实例。</summary>
        void Destroy<T>() where T : class, IWindow, new();

        /// <summary>刷新本帧快照中的已打开窗口。跳过加载中和已关闭的实例，分别记录各窗口的刷新异常。</summary>
        void RefreshAllWindow();

        /// <summary>判断窗口是否登记在层中。加载期间也可能为 true。</summary>
        bool IsOpen<T>() where T : class, IWindow;
        /// <summary>返回缓存实例，可能已关闭或仍在加载。未创建或已销毁时返回 null。</summary>
        T GetWindow<T>() where T : class, IWindow;
        /// <inheritdoc cref="GetWindow{T}()"/>
        IWindow GetWindow(Type type);
        /// <summary>返回指定单层中最上方的登记窗口，可能仍在加载。无窗口时返回 null。</summary>
        IWindow GetTopWindow(UILayer uiLayer);
        /// <summary>返回指定层或组合层的登记窗口快照，包含加载中的窗口。</summary>
        IWindow[] GetWindows(UILayer uiLayer);
        /// <summary>返回根节点的共享 UI 相机。屏幕空间覆盖模式下可为空。</summary>
        Camera GetCamera(UILayer uiLayer);
        /// <summary>指定单层的画布，未配置该层时返回 null。</summary>
        Canvas GetCanvas(UILayer uiLayer);
        /// <summary>读取指定单层的底层配置，未配置时返回 null。</summary>
        UILayerBehaviour GetLayerData(UILayer uiLayer);
    }
}
