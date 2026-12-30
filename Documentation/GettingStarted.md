# 快速开始

从 UPM 安装开始，完成初始化、资源、窗口、Scene 与发布。示例与当前源码接口对应；资源和 Player 流程需要在你的 Unity 工程中配置并验证。

最低支持版本为 Unity 2022.3.61f1。

## 一次完整调用

[InitializationExample.cs](../Samples~/Runtime/InitializationExample.cs) 里的 `RunRoundAsync` 串起初始化、业务场景、资源、窗口参数和退出。导入 Samples 后，在构建目录准备 `Cube.prefab` 和 `PromptWindow.prefab`。窗口根节点使用 RectTransform，子节点放置名为 Confirm 和 Cancel 的两个 UGUI Button。配置好 UI Root 后，在主线程顺序发起调用。

```csharp
using EasyFramework;
using EasyFramework.Samples.Modules;

public static class PreviewEntry
{
    public static async ETask ShowAsync()
    {
        try
        {
            bool confirmed = await InitializationExample.RunRoundAsync("使用这个模型？");
            FDebug.Log(confirmed ? "已确认" : "已取消");
        }
        catch (System.OperationCanceledException) { FDebug.Log("窗口已关闭"); }
        catch (System.Exception error) { FDebug.LogException(error); }
    }
}
```

- 业务 Scene 持有模型请求，退出时销毁实例并以同一个请求卸载。进入失败时也会尝试退出，释放已创建部分。
- 窗口通过 `ITParams<string>` 接收标题，在 OnOpen 中读取。Confirm 和 Cancel 分别提交 true 和 false。未提交结果就关闭时，等待以取消结束。
- `finally` 等待 Scene 退出后才返回。需要重试时可以在资源或配置修好后重新调用。普通窗口先等初始化。示例项目的首屏使用 `WindowResources` 直接读取内置 Resources，不依赖 DLC 或 AB 清单。

## 1. 安装与导入示例

Unity Package Manager 中选择 Add package from git URL：

```text
https://github.com/mcxin1375/easyframework-unity.git#dev
```

此地址安装 `dev` 分支；省略 `#dev` 时使用仓库默认分支，版本可能不同。

包名为 `cn.mengchengxin.easyframework`，当前版本为 `1.0.10`。package.json 自动声明 Newtonsoft.Json 与 Scriptable Build Pipeline 依赖。版本变更见 [更新日志](../CHANGELOG.md)。

先在目标 Unity 的 Package Manager 安装兼容版本的以下包，再导入框架：

- Unity UI：com.unity.ugui。
- TextMesh Pro：com.unity.textmeshpro。

Input System 是可选集成。仅启用新版输入时安装 `com.unity.inputsystem`，框架会自动适配 [指针事件](Runtime/InputManager.md) 和默认 UI Root。Old 和 Both 保留旧版输入，无需改动业务程序集。

URP 是可选集成。安装 `com.unity.render-pipelines.universal` 后 Unity 自动编译 `EasyFramework.URP`，无需手动设置编译符号或修改业务 asmdef。当前使用 URP 管线时，UI Camera 模式会在 UI Root 创建时将 UI 摄像机加入主摄像机的堆栈；请先创建带 `MainCamera` 标签的 Base Camera，并使用支持堆栈的 Renderer。详见 [WindowManager](Runtime/WindowManager.md)。

HybridCLR 是可选集成。需要时通过 Git URL https://github.com/focus-creative-games/hybridclr_unity.git 安装 HybridCLR 9.x 并按其要求配置；8.x 及更早版本不兼容。安装后 Unity 自动编译 `EasyFramework.HybridCLR`，无需手动设置编译符号。

业务 asmdef 引用 EasyFramework；Editor 工具单独引用 EasyFramework.Editor。使用 HybridCLR 的程序集还需引用 EasyFramework.HybridCLR，导入同名命名空间并通过 `FHybridCLR.Manager` 访问。在 `Project Settings > EasyFramework Tools > HybridCLRBuilder` 配置热更新入口、程序集和元数据列表。AssetBuilder 按 HybridCLRBuilder（安装 HybridCLR 时）→ AssetBundleBuilder → DLCBuilder 的顺序打包；HybridCLRLoadConfig 与 DLL 一并进入 DLC。Profiler 示例另外引用 EasyFramework.Profiler。

在 `Package Manager > Easy Framework > Samples` 导入唯一的 **EasyFramework Samples** 条目，源码位于 [Samples~](../Samples~)。Unity 将其复制到 `Assets/Samples/<框架显示名>/<框架版本>/EasyFramework Samples`。所有简短示例类直接放在 `Runtime` 和 `Editor` 两个目录，必要前提、调用和释放方式写在代码注释中，没有独立说明 Markdown 或运行场景。导入本身不会自动执行业务；资源、URL 和构建配置由接入工程提供。源码索引见 [示例](Examples.md)。

需要配套工具时，选择 Unity 菜单 `EasyFramework > Editor > Install Tools~`。该菜单遍历包内 `Tool~` 的第一层工具目录，将缺失文件复制到工程根目录的 `EasyFramework.Tools`；当 `.exe` 的版本或内容不同时覆盖安装，保留已有配置和其他文件。Console 会显示新增文件和更新程序数量。Windows x64 的 Excel 和 SSH 工具各自位于独立目录。

`EasyFramework.Excel.exe` 和 `EasyFramework.SSH.exe` 是依赖框架的单文件程序。运行前请安装 Windows x64 版 [.NET 10 Runtime](https://dotnet.microsoft.com/download/dotnet/10.0)；已安装对应版本的 .NET SDK 也可以。可通过 `dotnet --list-runtimes` 确认存在 `Microsoft.NETCore.App 10.x`。

Excel 工具的输入、输出和格式均在 JSON 中配置。默认读取可执行文件同级的配置，也可以指定另一份配置文件：

```text
EasyFramework.Tools/EasyFramework.Excel/EasyFramework.Excel.exe
EasyFramework.Tools/EasyFramework.Excel/EasyFramework.Excel.exe --config <配置文件路径>
```

配置中的相对路径以配置文件所在目录为基准。命令行导出只覆盖本次生成的文件，保留输出目录中的其他文件和 `.meta`；旧版本或其他格式的生成文件不会自动删除。

在 Unity 中也可通过 `Project Settings > EasyFramework Tools > ExcelImporter` 安装 Excel 工具和直接编辑所选 JSON，并运行 `EasyFramework/Tools/ExcelImporter - Execute`。该入口先导出到临时目录，再更新生成文件，保留目标目录中的其他文件和 `.meta`。完整设置见 [ExcelImporter](Editor/ExcelImporter.md)。

在 `Project Settings > EasyFramework Tools > SSHUploader` 可安装 SSH 工具、编辑 FTP/SFTP 上传配置并执行；默认执行后在独立命令行窗口查看上传进度和结果，Unity 不会等待上传结束；也可通过 `SSHUploader - Execute Sync` 同步等待上传，并在 Unity 中查看进度弹窗。工具按文件大小和修改时间跳过未变化的文件。工具目录内的 `EasyFramework.SSH.Config.example.json` 提供带中文说明的示例，详见 [SSHUploader](Editor/SSHUploader.md)。

## 2. 资源目录与请求

在 Project Settings > EasyFramework Tools > AssetBundleBuilder 配置 Build Directories，默认 Assets/Res_DLC。将 Cube.prefab 保存到该目录，再由业务显式调用示例中的 `await ResourceExample.RunAsync("Cube", parent)`。

普通文件按去掉扩展名的文件名分包，以 `.ab` 结尾的目录整体打包。扫描时跳过 `Editor` 目录、`.meta` 文件及配置的过滤项。框架自动收集多个 `IAssetBundleBuilderSettings` 的配置，将 Bundle 名转为小写并合并同名定义。加载时传入保留原始大小写的资源名（如 `Cube`），无须拼接 `.ab`、哈希名或下载路径。合包资源使用 `F.ResLoader.LoadAsset<T>(abName, assetName)` 按地址加载。

Editor 默认 resLoaderEditorMode = true，使用编辑器资源加载器，可不打包运行资源示例。Player 前必须构建资源并准备 DLC。

## 3. 等待初始化

Unity 的 void 入口调用返回 ETask 的异步方法：

```csharp
using EasyFramework;
using UnityEngine;

public sealed class Bootstrap : MonoBehaviour
{
    private void Start() => StartGameAsync().Forget();

    private async ETask StartGameAsync()
    {
        await F.InitializeAsync();
        if (this == null) return;
        await F.SceneManager.EnterAsync<GameScene>();
    }
}

public sealed class GameScene : Scene<GameScene>
{
    protected override ETask OnEnterAsync() { Debug.Log("Game entered"); return ETask.CompletedTask; }
}
```

框架不会自动调用 F.InitializeAsync()；先等待初始化，再使用资源、窗口和 DLC。业务通过 `F.SceneManager.EnterAsync<GameScene>()` 进入，通过 `F.SceneManager.ExitAsync<GameScene>()` 退出。退出后保留实例缓存，后续进入复用；不提供公开 Destroy。监听管理及生命周期并发规则见 [Scene 文档](Runtime/SceneManager.md)。

资源加载和清理的最小调用见 [Runtime/ResourceExample.cs](../Samples~/Runtime/ResourceExample.cs)：`RunAsync(string resourceName = "Cube", Transform parent = null)` 先等待初始化，通过局部 `IResRequest` 创建实例，并在 `finally` 中销毁实例、令请求不再存活，再以同一个请求调用 `Unload`。该模板展示一次完整使用范围；跨帧持有时，业务自行保存请求和实例，退出后释放，并在异步完成后检查自身生命周期。

## 4. 定义资源窗口

正常业务窗口按类型名加载资源：

```csharp
using EasyFramework;
using UnityEngine;

public sealed class HelloWindow : Window
{
    protected override void OnOpen() => Debug.Log("HelloWindow opened");
    protected override void OnClose() => Debug.Log("HelloWindow closed");
}
```

准备以 RectTransform 为根的 HelloWindow.prefab，放入构建目录。初始化后调用 `await F.WindowManager.OpenAsync<HelloWindow>()`；窗口层可通过 `[WindowConfig(Layer = UILayer.Popup)]` 配置，未配置时使用 `HUD`。未指定 UI Root 时使用包内 Resources/UIRoot。自定义 Root 要配置层、Camera、EventSystem。

暂时隐藏用 Close<HelloWindow>()，释放实例先关闭再 Destroy<HelloWindow>()。继承 WindowResources 并重写 `ResourcePath` 可指定 `Resources` 下的资源路径。[Runtime/WindowExample.cs](../Samples~/Runtime/WindowExample.cs) 提供 `OpenAsync()`、`Close()` 和 `Release()` 模板；需先准备以 RectTransform 为根的 `TemplateWindow.prefab`，顺序等待打开后再关闭或释放。

## 5. 应用配置与发布

1. 通过 Create > EasyFramework > AppSettings 创建配置，设置公司、产品、App Name、包标识、版本、Build Index、DLCBuilder URL 和 DLCVersion URL。
2. 在 Project Settings > EasyFramework 的 App Settings 字段引用配置。
3. 包内已提供默认 PlayerBuilder 选项，使用当前 Build Target 和 Build Settings 中启用的场景；需要自定义发布过程时，实现 `IPlayerBuilderHandler.Build()` 并设置比默认处理器更靠前的 `Order`。
4. `StreamingAssets` 模式下，DLCBuilder 的 `copyToStreamingAssets` 默认开启，会在构建时复制所选版本；`releaseVersion` 留空使用本次版本，也可手动执行 `DLCBuilder - CopyVersionToStreamingAssets`。
5. 执行 EasyFramework/Tools/PlayerBuilder - Execute。

```csharp
using EasyFramework.Editor;

public static class GameBuild
{
    public static void Execute()
    {
        PlayerBuilder.Instance.Execute();
    }
}
```

PlayerBuilder 只执行 Player 构建；`applyAppSettings` 默认启用，会在构建前同步 AppSettings。需要生成或更新资源时，先执行 AssetBuilder，再执行 PlayerBuilder。

StreamingAssets 复制由 DLCBuilder 负责；只运行 PlayerBuilder 不会生成或复制 DLC。使用底包资源时，应先构建或手动复制所需版本，并确认结果。

## 当前边界

DLC 独立分包下载暂不可用。使用 HybridCLR 时，需要安装并配置 HybridCLR 9.x；Player 侧可从 DLC 读取配置和程序集，完整流程仍需在目标平台验证。

ECS 是可选功能；项目可直接创建、驱动和销毁 `FWorld`，见 [ECS 文档](Runtime/WorldManager.md)。Scene 支持管理器帧分发和 `ExitAllAsync()`；入口与异常处理见 [Scene 文档](Runtime/SceneManager.md)。

文档核对不能替代目标 Unity 场景运行和平台构建。包内 Profiler 的唯一 Manager 入口、启动配置、模块开关、缓存点击遮罩及计数器边界见 [Profiler](Runtime/Profiler.md)；自动启动遵循已保存的 autoInitialize 设置。
