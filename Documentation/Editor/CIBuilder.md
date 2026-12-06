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
8. `sshUploaderSync`：SSHUploader 同步上传，等待完成；在 Unity 编辑器中显示进度弹窗
9. `sshUploaderWindow`：SSHUploader 弹窗上传，启动命令行窗口后立即继续

关闭的选项会跳过对应调用。工具按各自 `ToolBase` 入口执行，任一工具抛出异常时会停止 CIBuilder 后续步骤。SSH 同步上传失败会中断 CIBuilder；弹窗模式仅能报告启动失败，上传结果显示在命令行窗口。

两个 SSH 开关独立生效。都启用时，先等待同步上传完成，再使用同一份 SSH 配置启动一次弹窗上传；第二次会按文件信息跳过已上传且未变化的文件。

AssetBuilder 会执行其 `IToolEvent<AssetBuilder>` 扩展，内置流程包含 AssetBundleBuilder 和 DLCBuilder。同时启用 `assetBuilder` 与 `assetBundleBuilder` 或 `dlcBuilder` 时，对应子工具会先由 AssetBuilder 执行，再由 CIBuilder 的单独开关执行一次。

源码：[CIBuilder.cs](../../EasyFramework/Editor/Tools/CIBuilder/CIBuilder.cs)、[CIBuilderSettings.cs](../../EasyFramework/Editor/Tools/CIBuilder/CIBuilderSettings.cs)。
