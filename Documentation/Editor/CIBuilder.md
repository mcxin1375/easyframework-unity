# CIBuilder

`CIBuilder` 根据 `CIBuilderSettings` 中启用的选项，依次执行 Editor 工具。可通过菜单运行：

```text
EasyFramework/Tools/CIBuilder - Execute
```

在 `Project Settings > EasyFramework Tools > CIBuilder` 中配置各项开关。`CIBuilderProvider` 将设置面板绑定到 `CIBuilderSettings`，并保存修改。执行顺序如下：

1. `assetImporter`：AssetImporter
2. `excelImporter`：ExcelImporter
3. `assetCreator`：AssetCreator
4. `assetBuilder`：AssetBuilder
5. `assetBundleBuilder`：AssetBundleBuilder
6. `dlcBuilder`：DLCBuilder
7. `playerBuilder`：PlayerBuilder

关闭的选项会跳过对应调用。工具按各自 `ToolBase.Execute()` 入口执行，任一工具抛出异常时会停止 CIBuilder 后续步骤。

AssetBuilder 会执行其 `IToolEvent<AssetBuilder>` 扩展，内置流程包含 AssetBundleBuilder 和 DLCBuilder。同时启用 `assetBuilder` 与 `assetBundleBuilder` 或 `dlcBuilder` 时，对应子工具会先由 AssetBuilder 执行，再由 CIBuilder 的单独开关执行一次。

源码：[CIBuilder.cs](../../EasyFramework/Editor/Tools/CIBuilder/CIBuilder.cs)、[CIBuilderSettings.cs](../../EasyFramework/Editor/Tools/CIBuilder/CIBuilderSettings.cs)。
