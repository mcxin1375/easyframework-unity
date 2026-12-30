# PlayerBuilder

`PlayerBuilder` 使用 `IPlayerBuilderHandler` 执行完整发布过程并返回 `BuildReport`，再通过 `IPlayerBuilderReport` 分发构建报告。

## 菜单与配置

每次构建前刷新 `IPlayerBuilderHandler` 和 `IPlayerBuilderReport`，同一会话中新建或修改排序后下一次执行即可生效。单独发布 Player 不会生成 AB 或 DLC。需要连同资源构建时，请使用 [CIBuilder](CIBuilder.md)。

- `EasyFramework/Tools/PlayerBuilder - Execute`：构建 Player。
- `EasyFramework/Tools/PlayerBuilder - Export Android Project`：导出 Android Gradle 工程；只在当前 Build Target 为 Android 时可用。
- `Project Settings > EasyFramework Tools > PlayerBuilder`：配置框架构建选项。

| `PlayerBuilderSettings` 字段 | 默认值 | 作用 |
| --- | --- | --- |
| `applyAppSettings` | true | 构建前将 AppSettings 同步到 Unity PlayerSettings |
| `cleanupTempDir` | true | 构建后清理 `*_BurstDebugInformation_DoNotShip` |
| `developmentBuild` | false | 为默认构建启用 `BuildOptions.Development` |

包内的 `Settings/PlayerBuilderOptions.asset` 提供默认处理器，保持原有发布行为：使用当前 Build Target、Build Settings 中启用的场景和框架生成的输出路径，调用 Unity 构建、恢复 Gradle 导出设置并在交互式 Editor 中打开输出目录。项目可实现 `IPlayerBuilderHandler.Build(bool exportAndroidProject = false)` 自定义完整发布过程；PlayerBuilder 按 `Order` 升序调用第一个处理器，项目处理器应排在默认配置前。处理器返回的报告由 PlayerBuilder 分发给所有 `IPlayerBuilderReport`，失败结果在分发后抛出 `BuildFailedException`。可参考 [PlayerBuilderExample](../../Samples~/Editor/PlayerBuilderExample.cs)。

继承 `PlayerBuilderHandler` 可重写 `GetOptions(bool exportAndroidProject)` 生成构建参数，也可只替换需要定制的平台发布实现。Android、iOS、macOS、Windows、WebGL、WSA、tvOS 和 Linux 的平台方法均为 `protected virtual`，默认调用 `BuildPipeline.BuildPlayer`；其他目标走 `BuildOtherPlatform`。Android 的 `BuildAndroid` 单独管理 Unity Gradle 导出开关，并在构建结束后恢复原值；重写时调用基类实现可保留此行为。

```csharp
using UnityEditor;
using UnityEditor.Build.Reporting;

public class CustomPlayerBuilderHandler : PlayerBuilderHandler
{
    protected override BuildPlayerOptions GetOptions(bool exportAndroidProject)
    {
        var options = base.GetOptions(exportAndroidProject);
        // 自定义构建参数
        return options;
    }

    protected override BuildReport BuildAndroid(BuildPlayerOptions options, bool exportAndroidProject)
    {
        // 自定义 Android 发布步骤；调用基类实现保留 Gradle 开关的保存与恢复
        return base.BuildAndroid(options, exportAndroidProject);
    }
}
```

## 构建 Player

PlayerBuilder 只构建 Player，不会自动运行 AssetBuilder。需要更新资源时先运行 `AssetBuilder.Instance.Execute()`；也可在 CIBuilder 中配置完整步骤。

```csharp
using EasyFramework.Editor;

public static class GameBuild
{
    public static void Execute() => PlayerBuilder.Instance.Execute();
}
```

启用 `applyAppSettings` 时，前置扩展会同步公司名、产品名、版本和包标识；Android BuildIndex 不大于零时回退到 PlayerBuilder 工具版本，并保证至少为 1。默认处理器从启用场景和当前 Build Target 生成构建参数；自定义处理器负责自己的完整发布过程。

`PlayerBuilder.Execute()` 会运行 ToolBase 生命周期、前置扩展、工具版本升级、处理器发布和报告扩展。构建失败会抛出 `BuildFailedException` 并阻止后续阶段；失败报告也会先交给 `IPlayerBuilderReport`。默认处理器在批处理模式不会启动外部进程打开输出目录。

## 导出 Android 工程

将当前 Build Target 设为 Android，再执行菜单或调用 `PlayerBuilder.Instance.ExportAndroidProject()`。默认处理器会将输出目录设置为 `PlayerPlatformPath/<bundleIdentifier>_<bundleVersion>`。自定义 `IPlayerBuilderHandler` 在 `exportAndroidProject` 为 true 时负责完成 Android Gradle 工程导出并返回报告。

此入口调用处理器的 `Build(true)`。它是独立构建入口，不会执行 `ToolBase.Execute()` 的扩展阶段或工具版本升级。构建报告由 PlayerBuilder 分发给 `IPlayerBuilderReport`。

## DLC StreamingAssets

PlayerBuilder 不负责生成或复制 DLC。使用 `StreamingAssets` 时，在 DLCBuilder 中启用 `copyToStreamingAssets`，或先执行 `DLCBuilder - CopyVersionToStreamingAssets`；确认复制完成后再发布 Player。字段和默认行为见 [DLCBuilder](DLCBuilder.md)。

源码：[PlayerBuilder.cs](../../EasyFramework/Editor/Tools/PlayerBuilder/PlayerBuilder.cs)、[PlayerBuilderHandler.cs](../../EasyFramework/Editor/Tools/PlayerBuilder/PlayerBuilderHandler.cs)、[IPlayerBuilderHandler.cs](../../EasyFramework/Editor/Tools/PlayerBuilder/IPlayerBuilderHandler.cs)、[IPlayerBuilderReport.cs](../../EasyFramework/Editor/Tools/PlayerBuilder/IPlayerBuilderReport.cs)、[PlayerBuilderSettings.cs](../../EasyFramework/Editor/Tools/PlayerBuilder/PlayerBuilderSettings.cs)。
