using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace EasyFramework.URP
{
    internal static class URPUIRoot
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Register() => UIRootBehaviour.ConfigureUICamera = ConfigureUICamera;

        private static void ConfigureUICamera(Camera uiCamera)
        {
            if (GraphicsSettings.currentRenderPipeline is not UniversalRenderPipelineAsset) return;

            var mainCamera = Camera.main;
            if (mainCamera == null) return;

            if (!uiCamera.TryGetComponent<UniversalAdditionalCameraData>(out var uiData))
            {
                uiData = uiCamera.gameObject.AddComponent<UniversalAdditionalCameraData>();
                uiData.renderShadows = false;
                uiData.volumeLayerMask = uiCamera.cullingMask;
            }
            uiData.renderType = CameraRenderType.Overlay;
            mainCamera.GetUniversalAdditionalCameraData().cameraStack.Add(uiCamera);
        }
    }
}
