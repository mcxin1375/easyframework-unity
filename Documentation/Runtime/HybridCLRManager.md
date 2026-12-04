# HybridCLRManager

`HybridCLRManager` 的程序集和命名空间均为 `EasyFramework.HybridCLR`，用于 HybridCLR 版本进入流程和程序集加载。安装 HybridCLR 9.x 后 Unity 自动编译该程序集；没有安装时不编译。使用自定义 asmdef 的业务程序集需要引用 `EasyFramework.HybridCLR`，并通过 `HybridCLRManager.Instance` 访问。`F.HybridCLRManager` 已移除。

```csharp
using EasyFramework.HybridCLR;

var manager = HybridCLRManager.Instance;
```

## 入口配置

在 `Project Settings > EasyFramework > HybridCLR` 设置热更新入口。`HybridCLRSettings` 使用 Resources 配置，Player 和 Editor 均从该配置读取：

| 字段 | 默认值 | 说明 |
| --- | --- | --- |
| `enterType` | `HotUpdate` | 热更新入口类型名 |
| `enterMethod` | `Enter` | 入口类型中的静态方法名 |

`HybridCLRHelper.Enter(assembly)` 先查找 `<程序集名>.<enterType>`，未找到时再按 `enterType` 原样查找，因此支持相对程序集名的类型名和完整类型名。找到类型后调用指定的静态入口方法。

旧 `EasyFrameworkSettings` 中的这两个字段已移除，已有值不会迁移；升级后请在新设置页重新配置。设置资源默认位于 `Assets/EasyFrameworkData/Resources/HybridCLRSettings.asset`，实际路径取决于 EasyFramework 的 Resources 路径偏好设置。

## API

| API | 说明 |
| --- | --- |
| `State` | 当前状态：`None`、`UpdateVersion`、`Downloading`、`Loading` 或 `Completed` |
| `Enter(Action<EResult>)` | 进入运行时 HybridCLR 流程 |
| `EnterEditor(Action<EResult>)` | 在 Editor 中进入加载流程 |
| `LoadAsync(string assemblyName, ELoadType)` | 加载 DLL 或元数据程序集 |

结果 `EResult` 包括 `Success`、`UpdateVersionError`、`DownloadError` 和 `LoadError`；`ELoadType` 为 `Dll` 或 `MetaData`。

当前实现的部分 Player 下载/加载路径仍依赖项目侧配置或注释中的后续接入逻辑。使用前应先验证 HybridCLR Builder 输出、DLC 文件名和加载入口，不要把此模块当作安装 package 后即可独立工作的热更方案。

源码：[HybridCLRManager.cs](../../EasyFramework.HybridCLR/HybridCLRManager.cs)。
