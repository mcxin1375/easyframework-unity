/*----------------------------------------------------------------
// author:meng cheng xin
// date:2024/8/13
// describe:
//----------------------------------------------------------------*/

using UnityEngine;
using UnityEngine.UI;

namespace EasyFramework
{
    /// <summary>窗口实例的生命周期。业务通过 F.WindowManager 打开、关闭和销毁，避免绕开层登记。</summary>
    public interface IWindow
    {
        /// <summary>关闭后仍可复用，销毁后为 false。</summary>
        bool Alive { get; }
        /// <summary>关闭缓存的保留条件。返回 false 后由管理器在更新时销毁。</summary>
        bool KeepAlive { get; }
        bool IsLoading { get; }
        UILayer UILayer { get; }
        UILayerBehaviour LayerBehaviour { get; }
        GameObject WindowObject { get; }
        void Create();
        void Destroy();
        /// <summary>在指定层显示窗口。加载中或已销毁的窗口会抛出 InvalidOperationException。</summary>
        void Open(UILayerBehaviour uiLayer);
        /// <summary>仅创建并绑定对象，不执行 OnOpen。首次预加载的对象保持隐藏。</summary>
        ETask PreLoadAsync(UILayerBehaviour uiLayer);
        void Close();
        /// <summary>只切换显示状态，不改变窗口管理器中的登记状态。</summary>
        void SetActive(bool enabled);
        void Refresh();
        void RefreshOrder(UILayerBehaviour uiLayer, int orderInLayer, int orderIndex);
        void Update();
    }
    public interface IWindowComponent
    {
        void Register(IWindow window);
        /// <summary>首次创建时绑定控件。异步预加载时当前打开参数尚未应用。</summary>
        void OnWindowLoaded();
        void OnDestroy();
        void OnAddListeners();
        void OnRemoveListeners();
        /// <summary>每次打开时执行，在这里使用本次参数。</summary>
        void OnOpen();
        void OnClose();
        void OnSetActive(bool value) { }
        void OnRefresh();
        void OnRefreshOrderInLayer(int orderInLayer);
        void OnButtonClick(Button btn);
        void OnUpdate();
    }
    public interface IWindowUI
    {
        void InitializeUI(GameObject uiObject);
    }
    public interface IWindowUI<out T> : IWindowUI where T : class, IWindowComponent, new()
    {
        public T UI { get; }
    }
}
