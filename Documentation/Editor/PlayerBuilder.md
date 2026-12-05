# PlayerBuilder

`PlayerBuilder` 使用 `IPlayerBuilderOptions` 提供 `BuildPlayerOptions`，并通过 `IPlayerBuilderReport` 接收构建报告。

## 菜单与配置

- `EasyFramework/Tools/PlayerBuilder - Execute`：构建 Player。
- `EasyFramework/Tools/PlayerBuilder - Export Android Project`：导出 Android Gradle 工程；只在当前 Build Target 为 Android 时可用。
- `Project Settings > EasyFramework Tools > PlayerBuilder`：配置框架构建选项。

| `PlayerBuilderSettings` 字段 | 默认值 | 作用 |
| --- | --- | --- |
| `applyAppSettings` | true | 构建前将 AppSettings 同步到 Unity PlayerSettings |
| `cleanupTempDir` | true | 构建后清理 `*_BurstDebugInformation_DoNotShip` |
| `developmentBuild` | false | 为内置构建选项启用 `BuildOptions.Development` |

包内的 `Settings/PlayerBuilderOptions.asset` 提供默认构建选项，使用当前 Build Target、Build Settings 中启用的场景和框架生成的输出路径。项目需要自定义构建参数时，实现 `IPlayerBuilderOptions.GetOptions(bool exportAndroidProject)` 并通过 `Order` 设置优先级；PlayerBuilder 使用排序后第一个选项提供者，项目自定义选项应排在默认配置前。可参考 [PlayerBuilderExample](../../Samples~/Editor/PlayerBuilderExample.cs)。构建报告扩展实现 `IPlayerBuilderReport`。

## 构建 Player

PlayerBuilder 只构建 Player，不会自动运行 AssetBuilder。需要更新资源时先运行 `AssetBuilder.Instance.Execute()`；也可在 CIBuilder 中配置完整步骤。

```csharp
using EasyFramework.Editor;

public static class GameBuild
{
    public static void Execute() => PlayerBuilder.Instance.Execute();
}
```

启用 `applyAppSettings` 时，前置扩展会同步公司名、产品名、版本和包标识；Android BuildIndex 不大于零时回退到 PlayerBuilder 工具版本，并保证至少为 1。内置选项从启用场景和当前 Build Target 生成构建参数。自定义选项由项目提供完整 `BuildPlayerOptions`。

`PlayerBuilder.Execute()` 会运行 ToolBase 生命周期、前置扩展、工具版本升级、构建和报告扩展。构建失败会抛出 `BuildFailedException` 并阻止后续阶段；失败报告也会先交给 `IPlayerBuilderReport`。批处理模式不会启动外部进程打开输出目录。

## 导出 Android 工程

将当前 Build Target 设为 Android，再执行菜单或调用 `PlayerBuilder.Instance.ExportAndroidProject()`。内置选项会将输出目录设置为 `PlayerPlatformPath/<bundleIdentifier>_<bundleVersion>`。自定义 `IPlayerBuilderOptions` 在 `exportAndroidProject` 为 true 时，应返回 Android target 和 Gradle 输出目录。

此入口调用 `PlayerBuilderUtility.BuildBySettings(true)`，在构建期间临时开启 Unity 的 Gradle 工程导出设置，并在成功或失败后恢复原值。它是独立构建入口，不会执行 `ToolBase.Execute()` 的扩展阶段或工具版本升级。

## DLC StreamingAssets

PlayerBuilder 不负责生成或复制 DLC。使用 `DLC_StreamingAssets` 时，在 DLCBuilder 中启用 `copyToStreamingAssets`，或先执行 `DLCBuilder - CopyVersionToStreamingAssets`；确认复制完成后再发布 Player。字段和默认行为见 [DLCBuilder](DLCBuilder.md)。

源码：[PlayerBuilder.cs](../../EasyFramework/Editor/Tools/PlayerBuilder/PlayerBuilder.cs)、[PlayerBuilderOptions.cs](../../EasyFramework/Editor/Tools/PlayerBuilder/PlayerBuilderOptions.cs)、[IPlayerBuilderOptions.cs](../../EasyFramework/Editor/Tools/PlayerBuilder/IPlayerBuilderOptions.cs)、[IPlayerBuilderReport.cs](../../EasyFramework/Editor/Tools/PlayerBuilder/IPlayerBuilderReport.cs)、[PlayerBuilderSettings.cs](../../EasyFramework/Editor/Tools/PlayerBuilder/PlayerBuilderSettings.cs)、[PlayerBuilderUtility.cs](../../EasyFramework/Editor/Tools/PlayerBuilder/PlayerBuilderUtility.cs)。
