/*----------------------------------------------------------------
// author:Cookie(mcx)
// date:2023/6/23
// describe:
//----------------------------------------------------------------*/

using UnityEngine;
using System;

namespace EasyFramework
{
    public static class F
    {
        public static EasyFrameworkSettings Settings => EasyFrameworkSettings.Instance;
        public static FBehaviour Behaviour => FBehaviour.Instance;

        public static ISceneManager SceneManager => EasyFramework.SceneManager.Instance;
        
        public static Event Event => Event.Instance;
        public static IDLCManager DLCManager => EasyFramework.DLCManager.Instance;
        public static IWindowManager WindowManager => EasyFramework.WindowManager.Instance;
        
        public static ISpriteLoader SpriteLoader => EasyFramework.SpriteLoader.Instance;
        public static IShaderLoader ShaderLoader => EasyFramework.ShaderLoader.Instance;
        public static ISceneLoader SceneLoader => EasyFramework.SceneLoader.Instance;
        public static IInputManager InputManager => EasyFramework.InputManager.Instance;
        public static IPoolManager PoolManager => EasyFramework.PoolManager.Instance;
        
        public static IAudioPlayer AudioPlayer => EasyFramework.AudioPlayer.Instance;

        public static IResLoader ResLoader
        {
            get
            {
#if UNITY_EDITOR
                if (EasyFrameworkSettings.Instance.resLoaderEditorMode)
                {
                    _editorResLoader ??= (IResLoader)Activator.CreateInstance(Type.GetType("EasyFramework.Editor.AssetBundleLoaderEditor, EasyFramework.Editor", true));
                    return _editorResLoader;
                }
#endif
                return AssetBundleLoader.Instance;
            }
        }

#if UNITY_EDITOR
        private static IResLoader _editorResLoader;
        internal static event Action ResetPlayState;

        // 关闭 Domain Reload 后编辑器会沿用上一次的静态变量，但旧场景和 PlayerLoop 已销毁。
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void BeginPlay()
        {
            _editorResLoader = null;
            _initialization = null;
            EasyFramework.SceneManager.DestroyInstance();
            EasyFramework.WindowManager.DestroyInstance();
            EasyFramework.InputManager.DestroyInstance();
            EasyFramework.SceneLoader.DestroyInstance();
            EasyFramework.SpriteLoader.DestroyInstance();
            EasyFramework.ShaderLoader.DestroyInstance();
            EasyFramework.PoolManager.DestroyInstance();
            EasyFramework.DLCManager.DestroyInstance();
            DLCUpdater.DestroyInstance();
            AssetBundleLoader.DestroyInstance();
            ResetPlayState?.Invoke();
        }
#endif

        private static SharedETask? _initialization;

        /// <summary>在 Unity 主线程初始化 DLC 和资源清单，完成后再进入业务流程。</summary>
        /// <remarks>并发调用共享同一轮结果。失败向所有调用者抛出原异常，下一次调用可重试。</remarks>
        public static async ETask InitializeAsync()
        {
            if (_initialization is { } current)
            {
                await current;
                return;
            }

            var completion = new ETaskCompletionSource();
            _initialization = completion.Task.Preserve();
            try
            {
                await EasyFramework.DLCManager.Instance.InitializeAsync();
                await AssetBundleLoader.Instance.InitializeAsync();
                completion.SetResult();
            }
            catch (Exception error)
            {
                _initialization = null;
                completion.SetException(error);
                FDebug.LogException(error);
                throw;
            }
        }

        [RuntimeInitializeOnLoadMethod]
        private static void InitOnLoadMethod()
        {
            FDebug.DebugLevel = EasyFrameworkSettings.Instance.debugLevel;
        }
    }
}
