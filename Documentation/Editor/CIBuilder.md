# CIBuilder

`CIBuilder` 根据 `CIBuilderSettings` 中启用的选项，依次执行 Editor 工具。可通过菜单运行：

```text
EasyFramework/Tools/CIBuilder - Execute
```

在 `Project Settings > EasyFramework Tools > CIBuilder` 中配置开关。面板显示最终执行顺序、已合并的构建步骤和重复上传提醒。执行时从同一份计划输出日志并依次运行下列步骤。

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

AssetBuilder 会通过 `IToolEvent<AssetBuilder>` 执行 AssetBundleBuilder 和 DLCBuilder。勾选 `assetBuilder` 后，CI 自动跳过同一计划中单独勾选的 AB 或 DLC 构建并给出提示，避免重复发布。只需构建 AB 或 DLC 时，关闭 `assetBuilder` 并选择对应独立步骤。仅勾选 PlayerBuilder 时保留独立构建 Player 的能力。

源码：[CIBuilder.cs](../../EasyFramework/Editor/Tools/CIBuilder/CIBuilder.cs)、[CIBuilderSettings.cs](../../EasyFramework/Editor/Tools/CIBuilder/CIBuilderSettings.cs)。
