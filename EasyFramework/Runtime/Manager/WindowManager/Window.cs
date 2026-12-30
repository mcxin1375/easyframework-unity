/*----------------------------------------------------------------
// author:Cookie(mcx)
// date:2023/12/5
// describe:
//----------------------------------------------------------------*/

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace EasyFramework
{
    public abstract class Window : IWindow, ITimerObject, IResRequest
    {
        public bool Alive { get; private set; } = true;
        public bool IsLoading { get; private set; }
        public virtual bool KeepAlive => IsOpen || _closedTime <= 0 || _config.DestroyTime == 0 || Time.time <= _closedTime + _config.DestroyTime;

        bool ITimerObject.Alive => IsOpen;
        bool IResRequest.Alive => Alive;

        public bool IsOpen { get; private set; }
        public bool IsActive => WindowObject != null && WindowObject.activeSelf;
        public Type Type { get; }
        public UILayer UILayer => _config.Layer;
        public UILayerBehaviour LayerBehaviour { get; private set; }
        public GameObject WindowObject { get; private set; }
        public RectTransform RectTransform { get; private set; }
        public Canvas Canvas { get; private set; }
        public GraphicRaycaster GraphicRaycaster { get; private set; }

        private readonly WindowConfigAttribute _config;
        private readonly List<IWindowComponent> _componentList = new();
        private float _closedTime;
        
        protected Window()
        {
            Type = GetType();
            _config = WindowConfigAttribute.GetConfig(Type);
        }
        protected void RegisterComponent(IWindowComponent component)
        {
            if (component == null || _componentList.Contains(component)) return;
            _componentList.Add(component);
            component.Register(this);
        }
        private void InitWindowObject(bool preLoad = false)
        {
            WindowObject.name = GetType().Name;
            RectTransform = WindowObject.transform as RectTransform;
            Canvas = WindowObject.AddComponentEx<Canvas>();
            GraphicRaycaster = WindowObject.AddComponentEx<GraphicRaycaster>();
            WindowObject.AddComponentEx<UIButtonBinding>().BindAction(ButtonClick);
            
            if (this is IWindowUI windowUI)
            {
                windowUI.InitializeUI(WindowObject);
            }
            
            _componentList.Clear();
            var arr = ReflectionUtility.FindFieldsAndProperties<IWindowComponent>(this);
            foreach (var ex in arr) RegisterComponent(ex);
            var comps = WindowObject.GetComponentsInChildren<IWindowComponent>();
            foreach (var comp in comps) RegisterComponent(comp);

            if (preLoad) WindowObject.SetActive(false);
            OnWindowLoaded();
            if (_componentList.Count > 0) foreach (var ex in _componentList) ex.OnWindowLoaded();
        }
        void IWindow.Create()
        {
            OnCreate();
        }
        void IWindow.Destroy()
        {
            if (!Alive) return;
            Alive = false;

            try
            {
                ((IWindow)this).Close();
            
                OnDestroy();
                if (_componentList.Count > 0) foreach (var ex in _componentList) ex.OnDestroy();
            }
            catch (Exception e)
            {
                FDebug.LogException(e);
            }

            _componentList.Clear();
            if (WindowObject != null)
            {
                Object.Destroy(WindowObject);
                WindowObject = null;
            }
        }
        void IWindow.Open(UILayerBehaviour uiLayer)
        {
            if (!Alive) throw new InvalidOperationException($"Window.Open({Type.Name}): window has been destroyed.");
            if (IsLoading) throw new InvalidOperationException("Window creation is already in loading.");
            
            LayerBehaviour = uiLayer;
            if (WindowObject == null)
            {
                WindowObject = CreateWindowObject(uiLayer.transform);
                if (WindowObject == null)
                    throw new ArgumentNullException($"Window object is null. Type: {Type.Name}");
                
                InitWindowObject();
            }
            
            WindowObject.SetActive(true);
        
            if (!IsOpen)
            {
                IsOpen = true;
                _closedTime = 0;
                OnAddListeners();
                if (_componentList.Count > 0) foreach (var ex in _componentList) ex.OnAddListeners();
            }
            
            OnOpen();
            if (_componentList.Count > 0) foreach (var ex in _componentList) ex.OnOpen();
            
            Refresh();
        }
        async ETask IWindow.PreLoadAsync(UILayerBehaviour uiLayer)
        {
            if (!Alive) throw new InvalidOperationException($"Window.PreLoadAsync({Type.Name}): window has been destroyed.");
            if (IsLoading) throw new InvalidOperationException("Window creation is already in loading.");
            
            if (WindowObject == null)
            {
                LayerBehaviour = uiLayer;
                IsLoading = true;

                try
                {
                    WindowObject = await CreateWindowObjectAsync(uiLayer.transform);
                }
                catch (Exception e)
                {
                    FDebug.LogException(e);
                }
                finally { IsLoading = false; }

                if (!Alive)
                {
                    if (WindowObject != null) Object.Destroy(WindowObject);
                    WindowObject = null;
                    return;
                }

                if (WindowObject == null)
                    throw new ArgumentNullException($"Window object is null. Type: {Type.Name}");
                
                InitWindowObject(preLoad: true);
            }
        }

        void IWindow.Close()
        {
            try
            {
                if (!IsOpen) return;
                IsOpen = false;
                _closedTime = Time.time;

                OnRemoveListeners();
                if (_componentList.Count > 0) foreach (var ex in _componentList) ex.OnRemoveListeners();

                OnClose();
                if (_componentList.Count > 0) foreach (var ex in _componentList) ex.OnClose();

                if (WindowObject) WindowObject.SetActive(false);
            }
            finally { (this as IWindowAwaiter)?.CancelWait(); }
        }
        public void SetActive(bool value)
        {
            if (!Alive) return;
            if (WindowObject == null) return;

            WindowObject.SetActive(value);
            OnSetActive(value);
            if (_componentList.Count > 0) foreach (var ex in _componentList) ex.OnSetActive(value);
        }
        public void Refresh()
        {
            if (!Alive) return;

            OnRefresh();
            if (_componentList.Count > 0) foreach (var ex in _componentList) ex.OnRefresh();
        }
        void IWindow.RefreshOrder(UILayerBehaviour uiLayer, int orderInLayer, int orderIndex)
        {
            if (!Alive) return;

            LayerBehaviour = uiLayer;
            if (WindowObject == null) return;
            
            Canvas.overrideSorting = true;
            Canvas.sortingLayerName = LayerBehaviour.SortingLayerName;
            Canvas.sortingOrder = orderInLayer;
            
            RectTransform.SetParent(LayerBehaviour.transform);
            RectTransform.ResetLocalPropertyEx();
            // RectTransform.SetAsLastSibling();
            RectTransform.SetSiblingIndex(orderIndex);
            WindowObject.SetLayerEx(LayerBehaviour.gameObject.layer);

            OnRefreshOrderInLayer(Canvas.sortingOrder);
            if (_componentList.Count > 0) foreach (var ex in _componentList) ex.OnRefreshOrderInLayer(Canvas.sortingOrder);
        }
        void IWindow.Update()
        {
            if (!Alive) return;
            
            OnUpdate();
            if (_componentList.Count > 0) foreach (var ex in _componentList) ex.OnUpdate();
        }
        void ButtonClick(Button button)
        {
            OnButtonClick(button);
            if (_componentList.Count > 0) foreach (var ex in _componentList) ex.OnButtonClick(button);
        }

        protected void Close() => F.WindowManager.Close(this);

        protected virtual void OnCreate() { }
        protected virtual void OnDestroy() { }
        protected virtual void OnWindowLoaded() { }
        protected virtual void OnAddListeners() { }
        protected virtual void OnRemoveListeners() { }
        protected virtual void OnOpen() { }
        protected virtual void OnClose() { }
        protected virtual void OnSetActive(bool value) { }
        protected virtual void OnRefresh() { }
        protected virtual void OnRefreshOrderInLayer(int orderInLayer) { }
        protected virtual void OnButtonClick(Button btn) { }
        protected virtual void OnUpdate() { }

        protected virtual GameObject CreateWindowObject(Transform parent) => F.ResLoader.CreateObj(Type.Name, parent, this);
        protected virtual ETask<GameObject> CreateWindowObjectAsync(Transform parent) => F.ResLoader.CreateObjAsync(Type.Name, parent, this);
    }
}
