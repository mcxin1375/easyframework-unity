using System;
using UnityEngine;
using UnityEngine.UI;

namespace EasyFramework.Samples.Modules
{
    public static class InitializationExample
    {
        // 配置好框架和资源模式后，在 Unity 主线程 await RunAsync()，再使用资源、窗口等模块。
        public static async ETask RunAsync()
        {
            await F.InitializeAsync();
            Debug.Log($"框架已初始化，资源缓存时间：{F.Settings.resRequestAliveTime} 秒");
        }

        // 在 Unity 主线程顺序调用。准备 Cube.prefab 和带 Confirm、Cancel 两个按钮的 PromptWindow.prefab。
        public static async ETask<bool> RunRoundAsync(string title)
        {
            await F.InitializeAsync();
            try
            {
                await F.SceneManager.EnterAsync<PreviewScene>();
                var window = await F.WindowManager.OpenAsync<PromptWindow, string>(title);
                if (window == null) throw new InvalidOperationException("PromptWindow 打开失败。");
                return await window.WaitResultAsync();
            }
            finally
            {
                // EnterAsync 抛错时场景也可能已入栈，退出时统一释放本轮资源。
                await F.SceneManager.ExitAsync<PreviewScene>();
            }
        }

        public static void LogSettings()
        {
            var settings = F.Settings;
            Debug.Log($"App={settings.appSettings}, AB={settings.abSuffix}, " +
                $"EditorResources={settings.resLoaderEditorMode}, ResourceMode={settings.resLoaderMode}");
            Debug.Log($"Data={settings.DataPath}, Config={settings.ConfigPath}, DLC={settings.DLCPath}, " +
                $"Download={settings.DownloadPath}, Temp={settings.DownloadTempPath}, StreamingAssets={settings.StreamingAssetsDLCPath}");
            Debug.Log($"DLC index={settings.dlcVersionIndex}, " +
                $"Retry={settings.maxRetryCount}/{settings.retryDelayMs}ms, Cache={settings.resRequestAliveTime}s");
            Debug.Log($"UIRoot={settings.uiRoot}, UI={settings.resolution}/{settings.uiRenderMode}, " +
                $"Downloads={settings.downloadParallel}, Debug={settings.debugLevel}");
        }
    }

    public sealed class PreviewScene : Scene<PreviewScene>, IResRequest
    {
        private GameObject _preview;
        public bool Alive => IsEnter;

        protected override async ETask OnEnterAsync()
        {
            _preview = await F.ResLoader.CreateObjAsync("Cube", request: this);
            if (_preview == null) throw new InvalidOperationException("Cube 资源加载失败。");
        }

        protected override ETask OnExitAsync()
        {
            F.WindowManager.Destroy<PromptWindow>();
            if (_preview != null) UnityEngine.Object.Destroy(_preview);
            _preview = null;
            F.ResLoader.Unload("Cube", this);
            return ETask.CompletedTask;
        }
    }

    public partial class PromptWindow : Window, ITParams<string>, IWindowAwaiter<bool>
    {
        protected override void OnOpen() => Debug.Log(T1);

        protected override void OnButtonClick(Button button)
        {
            if (button.name == "Confirm") TrySetResult(true);
            if (button.name == "Cancel") TrySetResult(false);
        }
    }
}
