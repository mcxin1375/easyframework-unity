/*----------------------------------------------------------------
// author:Cookie(mcx)
// date:2023/12/5
// describe:
//----------------------------------------------------------------*/

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using Object = UnityEngine.Object;

namespace EasyFramework
{
    public enum EUIRenderMode
    {
        UICamera,
        Overlay
    }
    internal class UIRootBehaviour : UIBaseBehaviour
    {
        public const string UIName = "[EasyFramework-UI]";

        internal static Action<Camera> ConfigureUICamera;
#if !ENABLE_LEGACY_INPUT_MANAGER
        internal static Action<EventSystem> ConfigureInputModule;

        internal static void PrepareInputModule(EventSystem system)
        {
            // EventSystem 会逐个更新所有启用的模块，即便它们不是当前选中模块。
            bool hasCustomModule = false;
            foreach (var module in system.GetComponents<BaseInputModule>())
            {
                if (module.GetType() == typeof(StandaloneInputModule))
                    module.enabled = false;
                else if (module.enabled)
                    hasCustomModule = true;
            }

            if (hasCustomModule) return;
            if (ConfigureInputModule != null) ConfigureInputModule(system);
            else FDebug.LogWarning("UIRoot 没有可用的输入模块，请检查 com.unity.inputsystem 和 Active Input Handling。");
        }
#endif
        
        private static UIRootBehaviour _instance;
        public static UIRootBehaviour Instance
        {
            get
            {
                if (_instance == null)
                {
                    var obj = EasyFrameworkSettings.Instance.uiRoot != null
                        ? EasyFrameworkSettings.Instance.uiRoot
                        : Resources.Load<GameObject>("UIRoot");
                    var uiRoot = Object.Instantiate(obj);
                    _instance = uiRoot.GetComponent<UIRootBehaviour>();
                }
                return _instance;
            }
        }

        public Vector2 Resolution
        {
            get => resolution;
            set => SetResolution(value);
        }
        public EUIRenderMode UIRenderMode
        {
            get => uiRenderMode;
            set => SetRenderMode(value);
        }
        public Camera UICamera => uiCamera;
        public EventSystem EventSystem => eventSystem;
        public UILayerBehaviour[] UILayers => uiLayers;
        
        [SerializeField] private EUIRenderMode uiRenderMode = EUIRenderMode.UICamera;
        [SerializeField] private Vector2 resolution = new Vector2(1920, 1080);
        [SerializeField] private Camera uiCamera;
        [SerializeField] private EventSystem eventSystem;
        [SerializeField] private UILayerBehaviour[] uiLayers;
        
        private readonly Dictionary<UILayer, UILayerBehaviour> _uiLayerDict = new();
        
        private void Awake()
        {
            Object.DontDestroyOnLoad(gameObject);

            // transform.position = Vector3.up * 2000;
            transform.name = UIName;
            foreach (var uiLayerBehaviour in uiLayers)
            {
                uiLayerBehaviour.SetResolution(Resolution);
                _uiLayerDict.Add(uiLayerBehaviour.Layer, uiLayerBehaviour);
            }
            
#if !ENABLE_LEGACY_INPUT_MANAGER
            PrepareInputModule(eventSystem);
#endif
            var eventSystems = Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None);
            foreach (var es in eventSystems)
            {
                if (es != eventSystem) es.gameObject.SetActive(false);
            }
            eventSystem.gameObject.SetActive(true);

            Resolution = EasyFrameworkSettings.Instance.resolution;
            UIRenderMode = EasyFrameworkSettings.Instance.uiRenderMode;
            
            if (UIRenderMode == EUIRenderMode.UICamera) ConfigureUICamera?.Invoke(uiCamera);
        }

        protected override void OnValidateEditorEx()
        {
            base.OnValidateEditorEx();

            uiCamera = gameObject.GetComponentInChildren<Camera>(true);
            eventSystem = gameObject.GetComponentInChildren<EventSystem>(true);
            uiLayers = gameObject.GetComponentsInChildren<UILayerBehaviour>(true);
        }
        
        public Camera GetCamera(UILayer uiLayer) => uiCamera;
        public Canvas GetCanvas(UILayer uiLayer) => GetLayerData(uiLayer)?.Canvas;
        public UILayerBehaviour GetLayerData(UILayer uiLayer) => _uiLayerDict.GetValueOrDefault(uiLayer);
        public void SetResolution(Vector2 vector2)
        {
            resolution = vector2;
            foreach (var layer in uiLayers)
                layer.CanvasScaler.referenceResolution = vector2;
        }

        public void SetRenderMode(EUIRenderMode mode)
        {
            uiRenderMode = mode;
            
            switch (uiRenderMode)
            {
                case EUIRenderMode.Overlay:
                    uiCamera.gameObject.SetActive(false);
                    foreach (var uiLayer in uiLayers)
                    {
                        uiLayer.Canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                    }
                    
                    break;
                case EUIRenderMode.UICamera:
                    uiCamera.gameObject.SetActive(true);
                    foreach (var uiLayer in uiLayers)
                    {
                        uiLayer.Canvas.renderMode = RenderMode.ScreenSpaceCamera;
                        uiLayer.Canvas.worldCamera = uiCamera;
                    }
                    break;
            }
        }

        internal void UpdateRootSettings()
        {
            if (uiCamera != null)
            {
                uiCamera.gameObject.SetActive(uiRenderMode == EUIRenderMode.UICamera);
            }
            if (uiLayers?.Length > 0)
            {
                foreach (var layer in uiLayers)
                {
                    layer.CanvasScaler.referenceResolution = resolution;
                    layer.Canvas.renderMode = uiRenderMode == EUIRenderMode.Overlay ? RenderMode.ScreenSpaceOverlay : RenderMode.ScreenSpaceCamera;
                }
            }
        }
    }
}
