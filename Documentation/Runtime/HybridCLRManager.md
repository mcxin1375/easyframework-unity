# HybridCLRManager

`IHybridCLRManager` 定义 HybridCLR 加载接口，安装 HybridCLR 9.x 后 Unity 自动编译 `EasyFramework.HybridCLR`；没有安装时不编译。通过 `FHybridCLR.Manager` 获取实现。Player 从 DLC 读取配置和程序集；`HotUpdate` 模式从 CDN 下载，`StreamingAssets` 模式读取随 Player 打包的文件。Editor 实现从 `HybridCLRBuilder` 获取当前配置，并查找 Unity 已加载的程序集。

```csharp
using EasyFramework.HybridCLR;

var manager = FHybridCLR.Manager;
```

## 入口配置

`HybridCLRBuilderSettings` 位于 `Project Settings > EasyFramework Tools > HybridCLRBuilder`。Builder 用这些设置打包热更新程序集，并生成 `HybridCLRLoadConfig.json` 到 DLC 输出：

| 字段 | 默认值 | 说明 |
| --- | --- | --- |
| `customLoadDlls` | 空 | 启动时加载程序集列表；为空时加载全部，非空时只加载指定程序集 |
| `stripDlls` | 空 | 元数据补充程序集 |
| `enterType` | `HotUpdate` | 热更新入口类型名 |
| `enterMethod` | `Enter` | 入口类型中的静态方法名 |

Builder 总是打包全部热更新 DLL，再生成包含 `allDlls`、`loadDlls`、元数据列表和入口信息的 `HybridCLRLoadConfig`。AssetBuilder 会依次触发 HybridCLRBuilder、AssetBundleBuilder 和 DLCBuilder；DLCBuilder 通过 `IDLCBuilderExtension.DataPath` 收集这些输出。`customLoadDlls` 为空时 `loadDlls` 等于 `allDlls`，否则只包含自定义启动列表；其他已打包程序集可通过 `LoadAssemblyAsync` 按需加载。

`HybridCLRManager.EnterAsync()` 通过 `F.DLCManager` 读取 `HybridCLRLoadConfig.json`，获取元数据和 DLL 并调用配置的静态入口。入口必须是无参静态方法，返回类型只支持 `void` 或 `ETask`；返回 `ETask` 时会等待它完成后再返回 `Success`。其他返回类型会导致进入流程返回 `LoadError`。Player 先等待 `F.InitializeAsync()` 完成，并确保 DLC 清单包含对应文件。`StreamingAssets` 模式会从 `StreamingAssets/ResList` 读取打包文件并缓存到 DLC 下载目录，因此首次启动不依赖 CDN。Editor 实现读取 Builder 配置和已加载程序集，不依赖 DLC 初始化。

进入失败后可以再次调用 `EnterAsync()`；已加载的程序集会保留在 `LoadAssemblies` 中，重试时直接复用，不会重复调用 `Assembly.Load`。进入成功后再次调用会返回 `Success`；正在进入时的重复调用返回 `LoadError`。

## API

| API | 说明 |
| --- | --- |
| `Config` | 当前 `HybridCLRLoadConfig` |
| `LoadAssemblies` | 已加载的程序集 |
| `EnterAsync()` | 读取配置、加载程序集并等待 `void` 或 `ETask` 入口完成，返回 `EResult` |
| `PreDownloadAsync(bool preLoadAssemblies = true)` | 准备启动所需文件，可选择预加载程序集，不执行入口 |
| `LoadAssemblyAsync(string assemblyName)` | 按名称加载程序集 |
| `HasLoadedAssembly(string assemblyName)` | 查询程序集是否已加载 |

需要提前准备启动文件时，可先调用 `await manager.PreDownloadAsync()`。Player 会下载配置、`stripDlls` 元数据、`loadDlls` 对应的 DLL 和可选 PDB，默认加载元数据和启动程序集，并将启动程序集记录到 `LoadAssemblies`。传入 `false` 时只下载文件，不加载元数据或程序集。两种模式都不会执行入口；之后调用 `EnterAsync()` 才会执行入口，并复用已加载的元数据和程序集。

Editor 无需下载，`PreDownloadAsync` 会检查启动程序集是否已由 Unity 加载；默认将它们收集到 `LoadAssemblies`，传入 `false` 时只检查，不新增记录。该方法返回 `bool` 表示准备是否成功；加载元数据或 DLL 失败时返回 `false`，已经加载的内容会保留供后续重试。

```csharp
await manager.PreDownloadAsync(false); // 只准备文件
await manager.PreDownloadAsync();      // 预加载，但不执行入口
await manager.EnterAsync();            // 执行入口
```

`EResult` 包括 `Success`、`UpdateVersionError`、`DownloadError` 和 `LoadError`。Player 加载 AOT 元数据失败时立即返回 `LoadError`，不会执行后续业务入口。仅在返回 `Success` 后关闭首屏并进入后续流程。

旧 `HybridCLRSettings` 和 Resources 配置已移除；入口参数已合并到 `HybridCLRBuilderSettings`。配置文件无法获取时返回 `UpdateVersionError`。配置中的 `allDlls`、`loadDlls` 或 `stripDlls` 可以是空列表；空列表不会被当作配置错误。

源码：[FHybridCLR.cs](../../EasyFramework.HybridCLR/Runtime/FHybridCLR.cs)、[IHybridCLRManager.cs](../../EasyFramework.HybridCLR/Runtime/IHybridCLRManager.cs)、[HybridCLRManager.cs](../../EasyFramework.HybridCLR/Runtime/HybridCLRManager.cs)、[HybridCLREditorManager.cs](../../EasyFramework.HybridCLR/Editor/HybridCLREditorManager.cs)。
