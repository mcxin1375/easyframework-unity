# DLCBuilder

DLCBuilder 将 AssetBundle 和 HybridCLRBuilder 输出整理成版本化 DLC，实现 IToolEvent<AssetBuilder>，在资源构建链末尾执行。

## 菜单与配置

每次按设置构建都会重新发现 `IDLCBuilderExtension` 数据源。启用 HybridCLR 时请先构建对应平台的热更程序集，确保每个已启用的数据源目录均存在。

配置：`Project Settings > EasyFramework Tools > DLCBuilder`。

| 菜单 | 作用 |
| --- | --- |
| `EasyFramework/Tools/DLCBuilder - Execute` | 构建 DLC |
| `EasyFramework/Tools/DLCBuilder - CopyVersionToStreamingAssets` | 复制选定版本到 StreamingAssets |

| 字段 | 说明 |
| --- | --- |
| `maxCacheNum` | 历史版本缓存数量，默认 10 |
| `dlcNameType` | `EDLCNameType.AppName` 或 `ToolVersion`，默认后者 |
| `dlcModeOptions` | `EDLCModeOptions.ResList`，基础资源清单模式 |
| `releaseVersion` | 要复制的版本，空值选最近一次构建 |
| `copyToStreamingAssets` | 构建后自动复制，默认 true |

升级旧版时，`buildName`、`buildMode` 和 `copyVersionToStreamingAssets` 已分别改名为 `dlcNameType`、`dlcModeOptions` 和 `copyToStreamingAssets`；这些旧序列化字段没有自动迁移标记，请在设置页重新检查并保存。

## 构建与输出

Utility 从非空的 `IDLCBuilderExtension.DataPath` 获取资源目录；AssetBundleBuilder 和启用的 HybridCLRBuilder 都通过该接口提供输出。Utility 收集各目录顶层文件，在暂存目录生成哈希资源、DLCVersionInfo.json、DLCVersion.json 和 DLCBuilderVersion.json，校验后再提交版本目录、LatestVersion.json 和历史列表。配置的源目录缺失、不可读文件、复制或校验失败都会抛异常，停止父构建链。

版本目录位于 DLCBuilder.ProjectPlatformPath 下。基础资源位于 `ResList` 子目录，每个文件以 MD5 重命名，索引保存原名、哈希名与长度。目录名默认来自工具版本 buildIndex；AppName 为空时回退到 buildIndex。旧版使用 `DLC` 子目录，新版不会自动读取旧路径；发布新版本或使用历史版本前，应按新结构重建或迁移并验证资源目录。

DLC 独立分包下载暂不可用，不能将基础版本构建等同于完整分包能力。

资源复制成功且长度、MD5 与源一致后才进入索引。相同资源名对应不同内容时拒绝构建；相同内容可以共用哈希文件。历史版本裁剪也参与提交和回滚；自动复制明确选定的历史 releaseVersion 会额外保留该版本，避免构建完成后选择指向已被裁剪的目录。

## 复制到 StreamingAssets

`copyToStreamingAssets` 为 true 时，Utility 在本次 DLC 发布中一起准备 releaseVersion 对应的底包；空值选择本次构建。新设置默认为 true，旧的 `copyVersionToStreamingAssets` 序列化值不会自动迁移。手动菜单也使用相同校验与暂存复制逻辑，并刷新 AssetDatabase。

复制目标为 EasyFrameworkSettings.StreamingAssetsDLCPath，固定为 StreamingAssets/ResList。先验证版本元数据、清单 UID、每个文件的长度和 MD5，将所需文件平铺到暂存目录并复核，再替换目标。无效版本或复制失败会保留原底包，构建明确失败。DLC Utility 将本次版本目录、LatestVersion、历史列表、历史裁剪和自动复制的底包作为同一组文件显式替换；替换中失败仅恢复本组产物。Utility 已经成功返回后，后续工具或 After 回调失败不撤销已完成发布。使用 StreamingAssets 的 Player 发布前需要完成此步骤。PlayerBuilder 不会自动运行 AssetBuilder，可在 DLCBuilder 中开启自动复制。

## 扩展

在 Editor 程序集中实现 IToolEvent<DLCBuilder>，通过 Order 控制顺序。直接或通过 AssetBuilder 执行时，Before → Execute → After 各调用一次；直接调用 Utility 不分发扩展事件。构建会替换基础输出目录，不要将需要长期保留的文件放入该目录。

源码：[DLCBuilder.cs](../../EasyFramework/Editor/Tools/DLCBuilder/DLCBuilder.cs)、[DLCBuilderSettings.cs](../../EasyFramework/Editor/Tools/DLCBuilder/DLCBuilderSettings.cs)、[DLCBuilderUtility.cs](../../EasyFramework/Editor/Tools/DLCBuilder/DLCBuilderUtility.cs)。
