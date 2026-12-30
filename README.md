# EasyFramework for Unity

EasyFramework 是面向 Unity 的模块化 C# 框架，围绕异步任务、业务流程、资源与 UI，提供从游戏运行到构建发布的一套开发工具。UPM 包名为 `cn.mengchengxin.easyframework`，当前版本为 `1.0.10`。

[核心能力](#核心能力) · [快速开始](#快速开始) · [文档索引](#文档索引) · [更新日志](CHANGELOG.md) · [许可证](LICENSE)

## 核心能力

### ETask · 面向 0 GC 的轻量异步

`ETask` / `ETask<T>` 以 0 GC 为优化方向，使用值类型、自定义异步方法构建器和池化 awaiter，减少异步任务的分配开销。支持时间与帧等待、条件等待，以及 Unity 异步操作适配，让异步流程保持直观：

```csharp
await ETask.DelaySeconds(1);
```

实际分配取决于等待的操作、续体、闭包及业务代码，并非所有调用都保证 0 GC；池化任务应由调用方消费一次。[了解 ETask](Documentation/Runtime/ETask.md)

### ResLoader · 按资源名加载

初始化框架并配置资源后，传入资源名即可加载并实例化：

```csharp
var cube = await F.ResLoader.CreateObjAsync("Cube");
var texture = await F.ResLoader.LoadAssetAsync<Texture2D>("Textures", "Texture1");
```

资源按原始大小写加载。合包资源使用 `abName` 和 `assetName` 定位，完全同名的条目可通过 `LoadAllAssets<T>` 一起获取。Player 使用构建清单定位 Bundle 并处理依赖，Editor 默认通过编辑器资源加载器加载。长期持有资源时，可通过 `IResRequest` 管理持有与释放。[了解资源管理](Documentation/Runtime/ResLoader.md)

### PlayerBuilder · 一键构建发布

完成资源目录、应用设置、构建平台与场景配置后，执行：

```text
EasyFramework/Tools/PlayerBuilder - Execute
```

PlayerBuilder 只构建 Player；需要生成资源时先运行 AssetBuilder，或用 CIBuilder 编排各工具。AssetBuilder 的扩展会执行 AssetBundleBuilder 和 DLCBuilder，CIBuilder 会合并重复勾选的 AB 和 DLC 构建步骤。[了解 PlayerBuilder](Documentation/Editor/PlayerBuilder.md)

### 业务、界面与基础模块

- **FlowMachine**：由业务创建和持有，异步编排状态的预进入、退出与进入，支持参数和取消。[了解 FlowMachine](Documentation/Runtime/FlowMachine.md)
- **Scene**：用进入、退出、激活和帧分发组织业务流程，支持组件与参数传递。
- **Window**：按类型管理窗口，支持分层、同步或异步打开、带参和生命周期回调；可结合 Roslyn 生成器辅助 UI 绑定。
- **常用模块**：事件、FSM、场景、输入、音频、对象池、Sprite 与 Shader。
- **[InputManager](Documentation/Runtime/InputManager.md)** 自动适配 Unity 新旧输入系统，默认 UI Root 和 Profiler 共用项目的输入配置。
- **Profiler**：独立程序集，提供性能与错误面板和 Shader 错误通知。
- **HybridCLR**：提供可选集成与构建入口，完整热更新流程需要项目配置和验证。
- **URP**：可选程序集，在 URP 下自动配置 UI 摄像机叠加。

## 快速开始

### 1. 准备依赖并安装

`package.json` 声明 Newtonsoft.Json 和 Scriptable Build Pipeline 依赖；包本身未声明最低 Unity 版本，[配套示例工程](https://github.com/mcxin1375/easyframework-projects)使用 Unity 2022.3.62f3。

框架需要 TextMesh Pro 和 Unity UI。请先在目标工程中准备这些依赖，再通过 Unity Package Manager 的 **Add package from git URL** 安装：

```text
https://github.com/mcxin1375/easyframework-unity.git#dev
```

此地址安装 `dev` 分支；省略 `#dev` 时使用仓库默认分支，版本可能不同。

HybridCLR 是可选集成，安装 HybridCLR 9.x 后会自动编译 `EasyFramework.HybridCLR`，无需手动设置编译符号。HybridCLR 8.x 及更早版本不兼容。完整步骤与限制见 [安装前提](Documentation/GettingStarted.md)。

URP 也是可选集成。安装 Universal RP 后自动编译 `EasyFramework.URP`；使用 URP 和 UI Camera 模式时，它会在 UI Root 创建时将 UI 摄像机加入主摄像机的堆栈，无需手动配置编译符号。主摄像机应先创建，类型设为 Base，并使用支持摄像机堆栈的 Renderer。详见 [WindowManager](Documentation/Runtime/WindowManager.md)。

使用自定义 asmdef 时，业务程序集引用 `EasyFramework`，Editor 工具程序集引用 `EasyFramework.Editor`；使用 HybridCLR 或 Profiler 的程序集还需分别引用 `EasyFramework.HybridCLR` 或 `EasyFramework.Profiler`。HybridCLR 命名空间为 `EasyFramework.HybridCLR`，入口为 `FHybridCLR.Manager`；Profiler 命名空间为 `EasyFramework.Profiler`，入口为 `FProfiler.Manager`。

安装后，可在 `Package Manager > Easy Framework > Samples` 导入 **EasyFramework Samples**。示例是按 Runtime 和 Editor 分类的简短代码，不包含独立运行场景；资源、URL 和构建配置由接入工程提供。参见 [示例说明](Documentation/Examples.md)。

通过 Unity 菜单 `EasyFramework > Editor > Install Tools~` 可将配套工具安装到与 `Assets` 同级的 `EasyFramework.Tools`；可执行文件的版本或内容不同时会更新，已有配置和其他文件会保留。当前提供 Windows x64 的 Excel 导出和 SSH 上传工具，需要 .NET 10 Runtime；SSH 默认在独立命令行窗口显示进度，也可同步调用并在 Unity 中显示进度弹窗。安装与使用说明见 [快速开始](Documentation/GettingStarted.md)。

### 2. 初始化并进入业务

先在 `Project Settings > EasyFramework Tools > AssetBundleBuilder` 配置资源目录，默认目录为 `Assets/Res_DLC`。准备一个根节点为 `RectTransform` 的 `HelloWindow.prefab` 并放入构建目录，然后将以下 `Bootstrap` 挂到启动场景的 GameObject 上：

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
    protected override async ETask OnEnterAsync()
    {
        await F.WindowManager.OpenAsync<HelloWindow>();
    }
}

[WindowConfig(Layer = UILayer.Popup)]
public sealed class HelloWindow : Window
{
    protected override void OnOpen() => Debug.Log("Hello, EasyFramework!");
}
```

先等待 `F.InitializeAsync()`，再使用资源、窗口和 DLC。业务 Scene 通过 `F.SceneManager` 的泛型接口进入和退出；Unity 场景加载使用 `F.SceneLoader`。异步打开的窗口应等待完成后再访问。

Editor 默认使用编辑器资源加载器，可在不构建 Bundle 的情况下调试。Player 需要先构建资源并准备 DLC。长期持有资源时，结束使用后应先销毁实例，再使用同一个 `IResRequest` 释放资源。窗口的关闭、销毁和资源释放约定见 [WindowManager](Documentation/Runtime/WindowManager.md)；完整示例见 [ResLoader](Documentation/Runtime/ResLoader.md)。

### 3. 配置资源与发布

1. 在 `AssetBundleBuilder` 的 Build Directories 中配置资源目录。普通文件按文件分别打包，以 `.ab` 结尾的目录整体打包；会跳过 `Editor`、`.meta` 和配置的过滤项。多个 `IAssetBundleBuilderSettings` 的配置会合并、去重。
2. 通过 `Create > EasyFramework > AppSettings` 创建应用配置，填写公司、产品、包标识、版本和 URL，并在 `Project Settings > EasyFramework` 中引用。
3. 包内默认 PlayerBuilder 选项会使用当前 Build Target 和 Build Settings 中启用的场景；自定义发布流程可实现 `IPlayerBuilderHandler.Build()`，并设置更靠前的 `Order`。
4. 使用 `StreamingAssets` 时，DLCBuilder 的 `copyToStreamingAssets` 默认开启；也可手动执行 `EasyFramework/Tools/DLCBuilder - CopyVersionToStreamingAssets`。`releaseVersion` 留空时使用本次构建的版本。
5. 执行 `EasyFramework/Tools/PlayerBuilder - Execute`。

PlayerBuilder 调用排序后优先级最高的 `IPlayerBuilderHandler` 执行发布，并将返回的报告分发给 `IPlayerBuilderReport`；`applyAppSettings` 默认开启，会在构建前同步 AppSettings。需要更新资源时先单独执行 AssetBuilder。也可在 Editor 程序集中调用：

```csharp
using EasyFramework.Editor;

public static class GameBuild
{
    public static void Execute() => PlayerBuilder.Instance.Execute();
}
```

PlayerBuilder 只构建 Player。需要更新资源时，先单独执行 AssetBuilder，再执行 PlayerBuilder；CIBuilder 也可按配置执行资源和 Player 步骤。详细规则见 [CIBuilder](Documentation/Editor/CIBuilder.md)、[AssetBundleBuilder](Documentation/Editor/AssetBundleBuilder.md)、[DLCBuilder](Documentation/Editor/DLCBuilder.md) 和 [PlayerBuilder](Documentation/Editor/PlayerBuilder.md)。

## 文档索引

从 [快速开始](Documentation/GettingStarted.md) 和 [F 总览](Documentation/Runtime/F.md) 进入，按需查看模块接口、生命周期与使用边界。

通过 [RuntimeWindow](Documentation/Editor/RuntimeWindow.md) 查看调试与资源信息、跟踪等待中或完成未消费的 ETask、观察 [DLC 更新进度](Documentation/Runtime/DLCManager.md)。

| 方向        | 文档                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                |
| --------- | ----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| 入门与示例     | [快速开始](Documentation/GettingStarted.md) · [示例说明](Documentation/Examples.md)                                                                                                                                                                                                                                                                                                                                                                                                                                       |
| 框架基础      | [F](Documentation/Runtime/F.md) · [ETask](Documentation/Runtime/ETask.md) · [Settings](Documentation/Runtime/EasyFrameworkSettings.md) · [Behaviour](Documentation/Runtime/FBehaviour.md) · [TParams](Documentation/Runtime/TParams.md)                                                                                                                                                                                                                                                                                                                         |
| 业务组织      | [FlowMachine](Documentation/Runtime/FlowMachine.md) · [Scene](Documentation/Runtime/SceneManager.md) · [同步事件](Documentation/Runtime/Event.md) · [异步事件](Documentation/Runtime/AsyncEvent.md)                                                                                                                                                                                                                                                                                                                                                                   |
| 资源与内容     | [ResLoader](Documentation/Runtime/ResLoader.md) · [DLCManager](Documentation/Runtime/DLCManager.md)                                                                                                                                                                                                                                                                                                                                                         |
| UI 与表现    | [WindowManager](Documentation/Runtime/WindowManager.md) · [SceneLoader](Documentation/Runtime/SceneLoader.md) · [SpriteLoader](Documentation/Runtime/SpriteLoader.md) · [ShaderLoader](Documentation/Runtime/ShaderLoader.md)                                                                                                                                                                                                                                                                                     |
| 常用模块      | [InputManager](Documentation/Runtime/InputManager.md) · [PoolManager](Documentation/Runtime/PoolManager.md) · [AudioPlayer](Documentation/Runtime/AudioPlayer.md)                                                                                                                                                                                                                                                                                                                                                 |
| 集成与诊断     | [HybridCLRManager](Documentation/Runtime/HybridCLRManager.md) · [Profiler](Documentation/Runtime/Profiler.md) · [ECS](Documentation/Runtime/WorldManager.md)                                                                                                                                                                                                                                                                                                                                                 |
| Editor 工具 | [ToolBase](Documentation/Editor/ToolBase.md) · [CIBuilder](Documentation/Editor/CIBuilder.md) · [ExcelImporter](Documentation/Editor/ExcelImporter.md) · [SSHUploader](Documentation/Editor/SSHUploader.md) · [AssetImporter](Documentation/Editor/AssetImporter.md) · [AssetCreator](Documentation/Editor/AssetCreator.md) · [AssetBuilder](Documentation/Editor/AssetBuilder.md) · [AssetBundleBuilder](Documentation/Editor/AssetBundleBuilder.md) · [HybridCLRBuilder](Documentation/Editor/HybridCLRBuilder.md) · [DLCBuilder](Documentation/Editor/DLCBuilder.md) · [PlayerBuilder](Documentation/Editor/PlayerBuilder.md) |

## 接入边界

- DLC 已提供基础版本和文件下载，**独立分包下载暂不可用**。
- HybridCLR 是可选集成。构建、下载与加载依赖项目配置，完整热更新流程需要在目标平台验证。
- ECS 是可选功能，项目直接创建、更新和销毁 `FWorld`；框架不会默认创建或驱动它。详见 [ECS 文档](Documentation/Runtime/WorldManager.md)。
- Scene 支持管理器帧分发与 `ExitAllAsync()`；不同进入、退出入口的事件行为和异常处理见 [Scene 文档](Documentation/Runtime/SceneManager.md)。

Profiler 的采样与显示需要在目标 Unity Player 和设备上验证；已有验证的范围与限制见 [Profiler 文档](Documentation/Runtime/Profiler.md)。

## 包内结构

```text
EasyFramework/Runtime/         运行时核心与模块
EasyFramework/Editor/          编辑器工具与构建流程
EasyFramework/Tests/           核心与编辑器工具的自动化测试
EasyFramework.Profiler/        独立性能诊断模块
EasyFramework.Profiler/Tests/  Profiler 自动化测试
EasyFramework.HybridCLR/       可选 HybridCLR 运行时与编辑器集成
EasyFramework.HybridCLR/Tests/ HybridCLR 自动化测试
EasyFramework.URP/             可选 URP 运行时集成
EasyFramework.URP/Tests/       URP 自动化测试
Documentation/Runtime/        Runtime 模块文档
Documentation/Editor/         Editor 工具文档
Samples~/Runtime/             Runtime 示例
Samples~/Editor/              Editor 示例
Tool~/                         可安装的配套工具
Plugins/                       生成器等插件
```

核心和 Profiler 的测试按 `Tests/Editor/`、`Tests/Runtime/` 分别组织 EditMode 和 PlayMode 测试；HybridCLR 测试位于 `Tests/Editor/`，URP 测试位于 `Tests/`。HybridCLR 和 URP 的测试程序集仅在相应包已安装时编译。

按程序集筛选测试时，核心使用 `EasyFramework.Tests` 和 `EasyFramework.Lifecycle.Tests`；HybridCLR 使用 `EasyFramework.HybridCLR.Tests`；Profiler 使用 `EasyFramework.Profiler.Editor.Tests` 和 `EasyFramework.Profiler.Tests`；URP 使用 `EasyFramework.URP.Tests`。

## 许可证

基于 [MIT License](LICENSE) 开源。
