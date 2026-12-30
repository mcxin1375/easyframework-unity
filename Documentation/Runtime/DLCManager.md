# F.DLCManager

`F.DLCManager` 的类型是 `IDLCManager`，负责 DLC 版本更新、文件路径查询、存在性检查和下载。DLC 依赖 `F.Settings` 中的版本、路径、CDN 和重试配置。

| API | 说明 |
| --- | --- |
| `UpdateAsync()` | 按当前配置执行 DLC 更新 |
| `UpdateAsync(string dlcVersion)` | 更新到指定 DLC 版本 |
| `GetFileName(string resName)` | 查询资源对应的文件名 |
| `GetFilePath(string resName)` | 查询资源本地文件路径 |
| `Exists(string resName)` | 判断本地资源是否存在 |
| `DownloadAsync(string resName)` | 下载指定资源并返回成功状态 |
| `DownloadAsync(string resName, out string filePath)` | 下载资源，检查返回状态后使用输出的本地文件路径 |

`UpdateAsync` 返回 `IDLCManager.EResult`：`Success`、`InitVersionError` 或 `DLCUpdaterError`。初始化阶段会先等待 DLC 管理器完成，再初始化 AssetBundle loader；业务资源加载应位于 `await F.InitializeAsync()` 之后。

升级旧版时，DLCBuilder 的版本目录和 StreamingAssets 底包目录均从 `DLC` 改为 `ResList`。应重新构建并发布资源，或将需要保留的历史版本按新目录结构迁移并验证；旧底包也需重新复制。详见 [DLCBuilder](../Editor/DLCBuilder.md)。

## 订阅更新进度

内置管理器同时实现 [IDLCProgressSource](../../EasyFramework/Runtime/Manager/DLCManager/DLCUpdateProgress.cs)。`CurrentProgress` 可随时读取最近的快照，`ProgressChanged` 通知后续变化。已有 IDLCManager 实现无需增加成员。以下示例在初始化后、第一次加载业务资源前订阅显式更新。

```csharp
using EasyFramework;

public static class UpdateEntry
{
    public static async ETask<IDLCManager.EResult> UpdateAsync()
    {
        await F.InitializeAsync();
        var manager = F.DLCManager;
        if (manager is not IDLCProgressSource source) return await manager.UpdateAsync();
        source.ProgressChanged += ShowProgress;
        try { return await manager.UpdateAsync(); }
        finally { source.ProgressChanged -= ShowProgress; }
    }

    private static void ShowProgress(DLCUpdateProgress p)
    {
        if (p.Stage == DLCUpdateStage.Failed)
            FDebug.LogError($"DLC 更新失败  {p.Error}  {p.FailedResource}");
        else
            FDebug.Log($"{p.Stage}  {p.CompletedFiles}/{p.TotalFiles}  {p.Progress:P1}");
    }
}
```

在 Unity 主线程调用更新。实际 UI 建议保存最新快照，在下一次刷新时显示。一个文件可能触发多次通知，避免每次通知都刷新布局或输出日志。订阅者抛错时会记录异常并继续通知其他订阅者。重复发起更新返回 DLCUpdaterError，不覆盖正在执行的进度。重试请等待本轮 UpdateAsync 返回后重新发起。

| 字段 | 说明 |
| --- | --- |
| Stage、VersionName | 初始 Idle。按需经过 CheckingVersion、ReadingManifest、Downloading、Verifying、Switching，最终为 Succeeded 或 Failed。并发传输和校验阶段可交替出现。 |
| IsInitialization | 初始化可能仅准备清单和资源索引。要观察该过程，可在 F.InitializeAsync 前挂接进度事件，初始化完成前不要发起资源请求。Editor 直读时跳过初始化通知。 |
| CompletedFiles、TotalFiles、CachedFiles | 以物理文件名去重。已完成数包含缓存命中，多个逻辑名映射到同一文件只计一次。 |
| TotalBytes、DownloadBytes | 本轮计划的内容长度和扣除已验证缓存后的预计下载量。版本与清单文本、重试流量不计入。 |
| VerifiedBytes、InFlightBytes | 已确认可用的字节和正在传输尚未校验的字节。HttpClient 按数据块更新，UnityWebRequest 按调度 tick 读取原生接收量。 |
| Progress | 已校验与传输中的字节之和除以总字节。零字节时按文件数计算，成功终态为 1。失败或重试可能使比例回退。100% 不保证版本已切换，最终以 UpdateAsync 的返回值为准。 |
| Error、FailedResource | 失败类别为 UnsupportedMode、Version、Manifest、InUse、Download、Verification、Index 或 Publication。文件失败时附首个失败的逻辑资源名，其他阶段可为空。 |

单独调用 DownloadAsync 不会开始新一轮更新进度。全量更新复用同一物理文件正在进行的按需请求时，会把其已有字节计入本轮。可直接使用 [DlcExample.UpdateWithProgressAsync](../../Samples~/Runtime/DlcExample.cs) 或打开 [RuntimeWindow](../Editor/RuntimeWindow.md) 观察。

## 缓存与版本切换

在 Unity 主线程等待 `F.InitializeAsync()` 完成后，使用 `HotUpdate` 模式的 `UpdateAsync` 切换版本。初始化只准备索引，资源仍可按需下载。显式更新等待全部文件校验成功，验证 Bundle 依赖和路径，将配置与清单一同写入后启用新索引，最后清理旧文件。下载、索引解析或写入失败时保留旧版本及其资源。已下载的新版内容可能保留在缓存里，重试时复用。

建议在业务首次加载 Bundle 之前切换版本。已有 Bundle 请求或仍有加载器下载时，不允许切换到不同清单，应先释放请求并等待相关加载结束。同一版本仍可补全文件。并行重复更新、版本切换失败或在 `StreamingAssets` 模式下请求远端更新均返回 `DLCUpdaterError`。StreamingAssets 可以正常读取与缓存随包文件。

资源文件使用 DLCBuilder 生成的 MD5 文件名。`Exists` 同时校验文件存在、清单长度与内容 MD5；未知资源、残缺文件或内容损坏均返回 false。`GetFilePath` 只查询当前清单中的目标路径，不保证文件已经下载。

按需下载与批量更新共用文件请求，相同目标文件的并发请求只下载一次，并遵循 `downloadParallel` 上限。内容下载到同目录临时文件，校验通过后替换目标；失败不覆盖原文件，也不会把半包标记为可用。下载失败返回 false 或空路径，可再次调用重试。

在 `HotUpdate` 模式下，缺失资源从当前版本 CDN 下载；在 `StreamingAssets` 模式下，从 `StreamingAssetsDLCPath`（`StreamingAssets/ResList`）读取打包文件并缓存到 `DLCPath`。热更新模式下，WebGL Player 使用 `UnityWebRequest` 获取资源，再写入临时缓存文件；其他平台使用 `HttpClient` 流式写入。`StreamingAssets` 模式在所有平台都使用 `UnityWebRequest`。浏览器下载受 CORS 限制，CDN 需允许游戏页面来源访问。两种模式都会按清单校验 MD5 和长度，调用者得到的都是可供文件 API 读取的本地路径。

`EasyFrameworkSettings.dlcDownloadLog` 控制 DLCManager 的逐文件下载完成日志，默认开启；也可在 `Project Settings > EasyFramework` 中修改。日志包含文件名、字节数和耗时（毫秒），资源文件还会显示原始资源名，例如：`DLC download: <文件名> (<资源名>), size: 1024 bytes, time: 12.34 ms`。版本文件、清单文件和资源文件的成功下载都会记录；StreamingAssets 读取并写入缓存按一次下载记录。资源文件校验通过并写入缓存后才输出成功日志，缓存命中、失败和同一文件的并发等待不会重复输出。耗时从实际请求开始计算，不包含排队和资源文件的后续校验。日志使用 `FDebug.Log`，因此还需在 `debugLevel` 中启用 `Log`；开关不控制其他诊断和错误日志。

新清单须通过 UID、资源名、文件名和长度校验，并成功保存后才替换内存中的版本；下载、解析或保存失败时保留旧清单及其资源服务器地址。更新失败仍返回错误，不会把旧清单的存在当作新版本更新成功。切换版本后路径直接来自当前清单，不保留上个版本的路径缓存。

缓存清理只处理 `DLCPath` 根层不属于当前版本的 MD5 资源文件，保留版本元数据、其他业务文件及子目录，不遍历应用数据根目录。`DLCPath` 应专用于框架缓存，业务数据放在其他目录。

源码：[IDLCManager.cs](../../EasyFramework/Runtime/Manager/DLCManager/IDLCManager.cs)、[DLCManager.cs](../../EasyFramework/Runtime/Manager/DLCManager/DLCManager.cs)。
