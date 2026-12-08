#if UNITY_EDITOR
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace EasyFramework.Tests
{
    public class UIRootURPTests
    {
        private readonly List<Camera> _mainCameras = new();
        private readonly List<EventSystem> _eventSystems = new();
        private RenderPipelineAsset _previousPipeline;
        private RenderPipelineAsset _previousQualityPipeline;
        private UniversalRendererData _rendererData;
        private UniversalRenderPipelineAsset _pipeline;
        private EUIRenderMode _previousMode;
        private GameObject _mainObject;
        private GameObject _root;

        [SetUp]
        public void SetUp()
        {
            foreach (var camera in Camera.allCameras)
            {
                if (!camera.CompareTag("MainCamera")) continue;
                _mainCameras.Add(camera);
                camera.tag = "Untagged";
            }
            _eventSystems.AddRange(Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None));
            _previousPipeline = GraphicsSettings.defaultRenderPipeline;
            _previousQualityPipeline = QualitySettings.renderPipeline;
            _previousMode = EasyFrameworkSettings.Instance.uiRenderMode;
            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(
                "Packages/com.unity.render-pipelines.universal/Runtime/Data/UniversalRendererData.asset");
            _rendererData = Object.Instantiate(renderer);
            _pipeline = UniversalRenderPipelineAsset.Create(_rendererData);
            GraphicsSettings.defaultRenderPipeline = _pipeline;
            QualitySettings.renderPipeline = _pipeline;
            EasyFrameworkSettings.Instance.uiRenderMode = EUIRenderMode.UICamera;
        }

        [TearDown]
        public void TearDown()
        {
            if (_root != null) Object.DestroyImmediate(_root);
            if (_mainObject != null) Object.DestroyImmediate(_mainObject);
            foreach (var camera in _mainCameras) if (camera != null) camera.tag = "MainCamera";
            foreach (var eventSystem in _eventSystems) if (eventSystem != null) eventSystem.gameObject.SetActive(true);
            _mainCameras.Clear();
            _eventSystems.Clear();
            EasyFrameworkSettings.Instance.uiRenderMode = _previousMode;
            QualitySettings.renderPipeline = _previousQualityPipeline;
            GraphicsSettings.defaultRenderPipeline = _previousPipeline;
            Object.DestroyImmediate(_pipeline);
            Object.DestroyImmediate(_rendererData);
        }

        [Test]
        public void UICamera_IsAddedToMainCameraStack()
        {
            var mainCamera = CreateMainCamera();
            var uiCamera = CreateRoot();

            var uiData = uiCamera.GetComponent<UniversalAdditionalCameraData>();
            Assert.That(uiData, Is.Not.Null);
            Assert.That(uiData.renderType, Is.EqualTo(CameraRenderType.Overlay));
            Assert.That(uiData.renderShadows, Is.False);
            Assert.That(uiData.volumeLayerMask.value, Is.EqualTo(uiCamera.cullingMask));
            Assert.That(mainCamera.GetUniversalAdditionalCameraData().cameraStack, Does.Contain(uiCamera));
        }

        [Test]
        public void OverlayMode_DoesNotConfigureTheCameraStack()
        {
            var mainCamera = CreateMainCamera();
            EasyFrameworkSettings.Instance.uiRenderMode = EUIRenderMode.Overlay;
            var uiCamera = CreateRoot();

            Assert.That(uiCamera.gameObject.activeSelf, Is.False);
            Assert.That(uiCamera.GetComponent<UniversalAdditionalCameraData>(), Is.Null);
            Assert.That(mainCamera.GetComponent<UniversalAdditionalCameraData>(), Is.Null);
        }

        [Test]
        public void BuiltInPipeline_DoesNotConfigureURPCameras()
        {
            CreateMainCamera();
            QualitySettings.renderPipeline = null;
            GraphicsSettings.defaultRenderPipeline = null;
            var uiCamera = CreateRoot();

            Assert.That(uiCamera.GetComponent<UniversalAdditionalCameraData>(), Is.Null);
        }

        [Test]
        public void CustomCameraSettings_ArePreserved()
        {
            var mainCamera = CreateMainCamera();
            var parent = new GameObject("Inactive test parent");
            parent.SetActive(false);
            _root = Object.Instantiate(Resources.Load<GameObject>("UIRoot"), parent.transform);
            var uiCamera = _root.GetComponentInChildren<Camera>(true);
            var uiData = uiCamera.gameObject.AddComponent<UniversalAdditionalCameraData>();
            uiData.renderShadows = true;
            uiData.volumeLayerMask = 1;

            _root.transform.SetParent(null);
            Object.DestroyImmediate(parent);

            Assert.That(uiData.renderType, Is.EqualTo(CameraRenderType.Overlay));
            Assert.That(uiData.renderShadows, Is.True);
            Assert.That(uiData.volumeLayerMask.value, Is.EqualTo(1));
            Assert.That(mainCamera.GetUniversalAdditionalCameraData().cameraStack, Does.Contain(uiCamera));
        }

        private Camera CreateMainCamera()
        {
            _mainObject = new GameObject("Test main camera") { tag = "MainCamera" };
            return _mainObject.AddComponent<Camera>();
        }

        private Camera CreateRoot()
        {
            _root = Object.Instantiate(Resources.Load<GameObject>("UIRoot"));
            return _root.GetComponentInChildren<Camera>(true);
        }
    }
}
#endif
