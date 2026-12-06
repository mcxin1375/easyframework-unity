# F.Settings

`F.Settings` 的类型是 `EasyFrameworkSettings`，来源于 `EasyFramework/Runtime/ProjectSettings/EasyFrameworkSettings.cs`。它集中保存资源、DLC、下载、UI 和调试参数。HybridCLR 的入口与加载参数由 [HybridCLRBuilderSettings](../Editor/HybridCLRBuilder.md#配置) 保存，并由 Builder 生成运行时配置。

## 常用配置

| 配置 | 作用 |
| --- | --- |
| `appSettings` | 应用级设置来源，包含 `DLCBuilderUrl` 和 `DLCVersionUrl` 等项目配置 |
| `abSuffix` | AssetBundle 文件后缀，默认 `.ab` |
| `resLoaderEditorMode` | Editor 中是否使用编辑器资源桥接，默认 true |
| `resLoaderMode` | `EResLoaderMode.StreamingAssets` 从底包读取资源，`EResLoaderMode.HotUpdate` 从 CDN 获取版本和资源 |
| `resRequestAliveTime` | 无活跃持有者时的资源缓存时间，默认 60 秒；长期使用应传 IResRequest |
| `dlcVersionIndex` | 底包记录的 DLC 版本索引 |
| `dlcDownloadLog` | 是否输出 DLC 文件下载完成日志，默认 `true`；日志还受 `debugLevel` 的 `Log` 级别控制 |
| `downloadParallel` | DLC 下载并行数，默认 `3` |
| `unzipParallel` | 保留字段，当前没有启用的框架解压模块使用它 |
| `maxRetryCount` / `retryDelayMs` | 下载重试参数 |
| `uiRoot` / `resolution` / `uiRenderMode` | UI 根节点、分辨率和渲染模式 |
| `debugLevel` | 调试日志级别 |

配置创建时计算 StreamingAssetsDLCPath、DataPath、DLCPath、ConfigPath、DownloadPath 和 DownloadTempPath。StreamingAssetsDLCPath 固定为 `StreamingAssets/ResList`，旧的 `streamingAssetsResRelativePath` 配置已移除；运行时创建所需目录，Editor 非 Play 模式不创建这些持久目录。iOS 使用 temporaryCachePath，其他当前分支使用 persistentDataPath。业务读取属性，不硬编码路径。PlayerBuilder 和 DLCBuilder 是独立 Editor 设置，发布默认行为见对应工具文档。

AppSettings 的 `DLCBuilderUrl` 指向 DLCBuilder 发布根目录，`DLCVersionUrl` 指向最新版本文件，支持 `{Platform}` 占位符。升级旧版时需重新检查这两个 URL；旧字段的迁移说明见 [更新日志](../../CHANGELOG.md#104---2026-12-06)。

## 编辑器入口

在 Unity 中打开 `EasyFramework/Settings...` 修改项目设置。`F.Settings` 是运行时读取入口；设置资源的生成和保存由框架的 Project Settings 系统处理。设置页保存时，已存在的 Resources 配置会直接写回对应资源；Editor 配置继续保存在 `ProjectSettings/EasyFramework/*.asset`。

源码：[EasyFrameworkSettings.cs](../../EasyFramework/Runtime/ProjectSettings/EasyFrameworkSettings.cs)。
