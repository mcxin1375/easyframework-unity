# 更新日志

## 未发布

- [RuntimeWindow](Documentation/Editor/RuntimeWindow.md) 增加仅在 Editor 编译的 ETask Tracker，支持按类型筛选、查看完成未消费任务及按需采集创建堆栈。默认关闭。
- [DLCManager](Documentation/Runtime/DLCManager.md) 通过可选的 `IDLCProgressSource` 提供初始化和更新进度、缓存命中、传输与校验字节、失败类别及资源名。原有更新接口与返回值保持不变。RuntimeWindow 和 DlcExample 已接入。

## [1.0.10] - 2026-12-30

### 新增

- [InputManager](Documentation/Runtime/InputManager.md) 支持 Unity Input System。仅启用新版输入时，框架自动加载可选程序集 `EasyFramework.InputSystem`，默认 UI Root 使用 `InputSystemUIInputModule`。Old 和 Both 继续使用旧版，项目无需增加包依赖或修改订阅代码。
- [Profiler](Documentation/Runtime/Profiler.md) 的标题、日志拖动、关闭和清空操作统一使用框架指针事件。错误面板仅在有日志且启用时监听，拖动和其他触点不会误触按钮。
- [SSHUploader](Documentation/Editor/SSHUploader.md) 支持只添加、添加并覆盖、镜像三种同步模式。`SyncMode` 默认为 `1`（添加并覆盖）。选择 `2` 时会删除目录映射内远端多余的文件，请使用专用目录。
- RuntimeWindow 增加资源引用和版本切换状态，CIBuilder 增加执行步骤预览。[快速开始](Documentation/GettingStarted.md#一次完整调用) 增加初始化、资源预览、业务场景、带参窗口、结果等待和退出清理的完整示例。

### 运行时变更与修复

- 输入采集随首个订阅启动，最后一个订阅解除时释放。新版保留快速点击与多点触摸各自的按下和抬起，按输入更新顺序在框架 Update 中派发。旧版触摸使用 `GetTouch`，无触摸时按鼠标设备可用性采集。
- `F.InitializeAsync()` 的并发调用共享本轮执行和原始异常，失败后可重试。业务 Scene 进入失败会向等待者传播异常，已入栈的实例不会自动回滚。`FlowMachine` 仍记录回调错误，请通过 `IsEnter<T>()` 确认状态。详见 [SceneManager](Documentation/Runtime/SceneManager.md#异常与迁移)。
- Unity 场景加载失败向调用方抛出异常，显式卸载失败保留场景登记。修复缺包时持续等待、异步批量资源类型转换错误、预热缺失资源空引用及下载未结束时请求提前回池的问题。
- DLC 仅在 HotUpdate 模式下执行远端更新。切换清单前需释放旧请求，切换失败保留原索引和文件。驻留 Bundle 跳过重复下载和文件校验。HybridCLR 启动时检查元数据加载结果。
- 窗口等待结果按实例隔离，关闭或销毁时取消未完成的等待。无参复用清空自动生成的参数字段，保留自定义默认设置。修复关闭后的窗口再次显示及刷新异常误销毁其他窗口的问题。滚动列表复用已有布局。
- 修复 FSM 状态特性串用、销毁后监听残留、计时器替换回调被误删、任务回池残留引用及暂停时网络重试停滞的问题。已释放的任务队列拒绝新任务，对象池在执行回收回调前检查重复归还。
- 编辑器关闭 Domain Reload 后，连续进入 Play 会重置框架宿主、事件、Unity 对象池和任务调度。AudioPlayer 优先使用场景中已有的有效监听器。关闭日志时跳过对象格式化，`FBehaviour` 销毁日志移除重复方括号。

### 构建、工具与验证

- [PlayerBuilder](Documentation/Editor/PlayerBuilder.md) 支持按平台重写发布方法，由处理器返回 `BuildReport`，再分发报告事件。输出目录和发布扩展按当前平台与配置刷新。CI 跳过 AssetBuilder 已包含的 AB 和 DLC 步骤，AB 构建拒绝与 DLC 资源键冲突的 `AppendHashToAssetBundleName`。
- SVCCollector 新建设置默认关闭 Shader 变体裁剪，保留已有项目的设置。构建异常后重置裁剪状态。
- AssetImporter 检查目录重叠并保留已有 `.meta`，修复关闭差异删除后仍清理目标目录、按 MD5 首次复制失败的问题。FTP 和 SFTP 镜像同步统一解析相对路径，阻止越界清理。
- Excel 导表遇损坏工作簿时在写出前失败。Roslyn 生成器修复同名类型、混合声明和窗口等待返回类型问题，更新包内工具和 Samples。
- 补充运行时接口使用与释放说明，以及输入、窗口、场景、资源、任务和编辑器连续运行的回归测试。[配套仓库](https://github.com/mcxin1375/easyframework-projects) 同步更新示例启动与生成代码，增加 Excel、SSH、Roslyn 测试及独立工程副本验证脚本 `Test-EasyFramework.ps1`。

### 升级提示

- 直接调用 `WindowAwaiter<T>` 静态方法的代码，请迁移到窗口实例的 `IWindowAwaiter<T>.WaitResultAsync()` 和 `TrySetResult()`，并处理窗口关闭时的取消。请同步更新 Roslyn 生成器 DLL。详见 [WindowManager](Documentation/Runtime/WindowManager.md)。
- 自定义发布扩展请将 `IPlayerBuilderOptions` 和 `PlayerBuilderOptions` 分别迁移到 `IPlayerBuilderHandler` 和 `PlayerBuilderHandler`。按需重写平台方法或实现 `Build` 返回构建报告。
- `UIScrollRectList` 移除未使用的 `OnItemPress`、`GetItemSizeDelegate` 和 `GetItemPositionDelegate`，动态布局改由 `UIScrollRectBehaviour` 配置。清理停用的 `unzipParallel` 配置及已注释的旧实现。
- 更新 UPM 包后，通过 `EasyFramework > Editor > Install Tools~` 更新工程内的 Excel 与 SSH 工具副本。

## [1.0.9] - 2026-12-11

### 新增

- 新增业务 `Scene<T>`、`SceneComponent` 和 `F.SceneManager`，管理业务 Scene 的实例、进入退出、激活与帧分发；Unity 场景加载仍由 `F.SceneLoader` 负责。
- 新增池化的 `TParamsObject`，支持临时保存强类型或非泛型参数，并在之后应用到 `ITParams` 目标。
- Roslyn 窗口和参数代码生成器支持 `internal` 窗口类型及其程序集内部参数类型。

### 变更

- 业务 Scene 的进入和退出按实例顺序推进；尚未开始的同实例请求只保留最新请求，被覆盖的任务会取消。`ExitAllAsync` 快照已创建实例并等待本批退出请求。
- 窗口底层异步入口调整为 `IWindow.PreLoadAsync`，只创建和初始化窗口；`F.WindowManager.OpenAsync` 在预加载完成后设置参数并打开窗口，重叠请求不会修改正在打开窗口的参数。
- Excel 工具根据 `OutputDataType` 生成 `.json` 或 `.bytes`，默认数据文件名不带后缀；命令行和 Unity 导入器只覆盖本次生成的文件，保留其他文件与 `.meta`。
- 更新业务 Scene、窗口、参数、示例及调试面板文档，UPM 包版本更新至 `1.0.9`。

### 升级提示

- `Controller<T>`、`IController`、`ControllerComponent`、`ControllerLoading`、`ControllerResLoader` 和 `F.ControllerManager` 已迁移为对应的 `Scene` 类型及 `F.SceneManager`，没有兼容层。将实例进入和退出改为 `F.SceneManager.EnterAsync<T>()`、`ExitAsync<T>()`，并检查生命周期、请求覆盖和异常处理语义，详见 [SceneManager](Documentation/Runtime/SceneManager.md)。
- 同时使用 Unity 场景类型或场景管理器时，为 `UnityEngine.SceneManagement.Scene` 和 `UnityEngine.SceneManagement.SceneManager` 使用完整类型名或别名。
- 自定义 `IWindow` 实现及直接调用者需将底层 `OpenAsync` 迁移至 `PreLoadAsync`；预加载完成后如需打开，另行调用 `Open`。异步打开时 `OnWindowLoaded` 不应依赖本次打开参数。`IWindowManager` 泛型打开参数改为按值传递，调用处显式使用的 `in` 需移除。
- 更新框架后重新运行 `Install Tools~` 更新 Excel 程序，配置中的 `OutputDataFileName` 建议去除后缀。检查并迁移不再使用的旧生成代码和数据文件，避免重复定义或同名资源冲突。

## [1.0.8] - 2026-12-08

### 新增

- 新增由业务创建和持有的异步流程状态机 `FlowMachine`，支持状态缓存、预进入和退出、强类型参数与取消。

### 变更

- 自动化测试按核心、HybridCLR、Profiler 和 URP 模块分别存放，并拆分对应的测试程序集。
- 运行时的 Helper、ProjectSettings、Reflection 和 Singleton 源码整理至 `EasyFramework/Runtime/Core` 目录。
- Editor 资源加载器由框架直接创建，首次查询资源时再建立资源索引；项目设置加载委托按设置类型缓存。
- UPM 包版本更新至 `1.0.8`。

### 升级提示

- 移除对 `IEditorBridgeObject`、`EditorBridge` 和 `EditorBridgeObject` 的自定义实现或引用；Editor 代码可直接使用 `UnityEditorHelper.LoadProjectSettings<T>()`。
- 如果项目通过源码路径直接引用 Helper、ProjectSettings、Reflection 或 Singleton 文件，请更新至 `EasyFramework/Runtime/Core` 下对应目录。

## [1.0.7] - 2026-12-08

### 新增

- SSHUploader 新增同步上传和 Unity 进度弹窗，CIBuilder 可分别启用同步上传和命令行弹窗上传。

### 变更

- SSHUploader 命令行使用单行进度条显示整体上传进度。
- 重构 ECS：项目直接创建并维护 `FWorld`；Entity 改为结构体，组件按类型连续存储，System 支持单组件和二至四组件遍历。
- UPM 包版本更新至 `1.0.7`。

### 升级提示

- ECS 原有类组件、组件回调、`ISystem`、System 排序特性及程序集扫描注册已移除；Entity 和组件操作改用 `FEntityManager`，System 由项目按顺序显式注册，详见 ECS 文档。

## [1.0.6] - 2026-12-06

### 修复

- WebGL Player 的 DLC 热更新资源改用 UnityWebRequest 下载，避免使用不支持浏览器网络访问的 HttpClient。

## [1.0.5] - 2026-12-06

### 新增

- 新增 FTP/SFTP 上传工具 EasyFramework.SSH 和 SSHUploader 设置面板，按文件大小及修改时间增量上传；附带带中文注释的示例配置。

### 变更

- URP UI 摄像机适配拆分至可选的 `EasyFramework.URP` 程序集，安装 Universal RP 后自动生效；核心和 Profiler 不再引用 URP，移除 `EF_URP` 编译符号。默认 UI Root 在运行时按需添加 URP 摄像机组件。
- Install Tools~ 更新版本或内容有差异的可执行文件，并保留已有配置和其他文件。
- SSHUploader 在独立命令行窗口执行并显示上传进度，Unity 不再等待上传结束；工具版本记录表示启动成功，不代表上传成功。
- HybridCLR 的 `PreDownloadAsync` 默认预加载元数据和启动程序集，可传入 `false` 只准备文件。
- Excel 导出器生成的 `TableLoader` 改为返回独立的加载实例，由业务代码管理。
- 资源加载模式 `EResLoaderMode.DLC_StreamingAssets` 和 `DLC_CDN` 分别更名为 `StreamingAssets` 和 `HotUpdate`。
- UPM 包版本更新至 `1.0.5`。

### 升级提示

- 将代码中的 `EResLoaderMode.DLC_StreamingAssets` 和 `EResLoaderMode.DLC_CDN` 分别改为 `EResLoaderMode.StreamingAssets` 和 `EResLoaderMode.HotUpdate`；枚举值顺序未变。
- `IHybridCLRManager.PreDownloadAsync()` 现在默认预加载；需要保持只下载文件的行为时传入 `false`。自定义 `IHybridCLRManager` 实现也需要更新该方法签名。
- 重新导出 Excel 后，将 `TableLoader.LoadInstanceFromFile`、`LoadInstanceFromText` 和 `Instance` 迁移至返回对象的 `LoadFromFile` 或 `LoadFromText`，并由业务持有返回值。
- 更新框架后可重新执行 `Install Tools~` 更新配套程序；已有配置文件会保留。

## [1.0.4] - 2026-12-06

### 新增

- 新增 ExcelImporter，可在 Project Settings 中编辑 Excel 导出工具的 JSON 配置，先导出到临时目录，再更新生成文件。
- 新增 CIBuilder，可按配置顺序执行导入、资源和 Player 构建工具。
- 新增 RuntimeWindow，集中查看运行时 Debug、AssetBundle 和 AssetBundleLoader 信息。
- PlayerBuilder 新增独立的 Android Gradle 工程导出接口和菜单。

### 变更

- HybridCLR 运行时和编辑器集成拆分为可选程序集，入口调整为 `FHybridCLR.Manager`；Builder 生成 `HybridCLRLoadConfig.json`，并通过 DLCBuilder 收集热更新输出。
- PlayerBuilder 使用 `IPlayerBuilderOptions`、`IPlayerBuilderReport` 和包内默认选项资产；项目可通过 `Order` 覆盖默认选项。
- 安装工具菜单调整为 `EasyFramework > Editor > Install Tools~`，已有工具目录会跳过。
- DLC 基础模式改名为 `EDLCModeOptions.ResList`；版本资源目录和 StreamingAssets 底包目录均改为 `ResList`。
- Profiler 使用 `FProfiler.Manager` 入口，收起性能面板时释放详情 Recorder，并调整采样、统计与设备信息显示。
- `F.InitializeAsync()` 只等待 DLCManager 和 AssetBundleLoader 初始化；其他模块按需创建。
- 移除 `F.HttpManager`、`IHttpManager` 和 `UnzipManager`。
- UPM 包版本更新至 `1.0.4`。

### 升级提示

- 项目使用 HybridCLR 时需安装并配置 9.x，8.x 及更早版本不兼容；业务程序集引用 `EasyFramework.HybridCLR`，并将旧入口迁移至 `FHybridCLR.Manager`。
- 将 `IAppSettings.CdnURL` 和 `AppVersionURL` 的实现及调用改为 `DLCBuilderUrl` 和 `DLCVersionUrl`。旧 AppSettings 的 `dlcURL`、`appVersionURL` 序列化字段没有自动迁移标记，需重新填写 URL。
- 将 `EDLCModeOptions.DLC` 改为 `ResList`。旧版使用 `DLC` 目录，新版使用 `ResList`：请重新构建并发布资源、重新复制底包；需要使用旧历史版本时，还须按新目录结构迁移并验证。
- DLCBuilder 的 `buildName`、`buildMode` 和 `copyVersionToStreamingAssets` 已改名，新字段没有旧值自动迁移标记；请重新检查 `dlcNameType`、`dlcModeOptions` 和 `copyToStreamingAssets`。新的自动复制默认开启。
- 将 PlayerBuilder 的 `IPlayerBuilderSettings` 和 `IPlayerBuilderExtension` 实现分别迁移至 `IPlayerBuilderOptions` 和 `IPlayerBuilderReport`。PlayerBuilder 不再自动构建资源，需要时先执行 AssetBuilder；独立 Gradle 导出不执行 ToolBase 扩展阶段。
- 框架不再自动调用 `F.InitializeAsync()`，使用依赖初始化的功能前需主动等待该调用；移除的 HTTP 和解压模块需由业务改用其他实现。

## [1.0.3] - 2026-12-03

### 新增

- AssetBundle 窗口新增材质筛选，可将材质纳入资源列表和统计。
- 新增 `Install > Tools` 菜单，可安装配套的 Windows x64 Excel 配置导出工具及默认表格；运行工具需要 .NET 10 Runtime。

### 变更

- UPM 包名由 `com.cookie.easyframework` 调整为 `cn.mengchengxin.easyframework`，官网地址更新为 `https://easyframework.cn/`。
- 移除 Profiler 的多摄像机检测功能，以兼容内置渲染管线。
- UPM 包版本更新至 `1.0.3`。

### 修复

- 修复 HybridCLR 9.0 及以上版本的 Editor API 命名空间变化导致的编译错误，同时保留对 8.14.1 的编译兼容。
- 修复编辑模式下打开框架调试面板时创建运行时对象的问题；面板只显示已经创建的模块。
- 修复 AssetBundle 模拟分析失败后无法从窗口重试的问题。

### 升级提示

- 如果工程使用旧包名，请将包引用和直接引用的包内路径更新为 `cn.mengchengxin.easyframework`。
- 移除代码中对 `MultipleCameraDebugBehaviour`、`ProfilerManager.MultipleCameraDebugBehaviour` 和 `ProfilerSettings.multipleCameraDebugBehaviour` 的引用；已保存的旧设置字段不再生效。
- 升级 HybridCLR 后，启用热更新前仍需按 HybridCLR 的安装流程更新运行时和构建环境。

## [1.0.2] - 2026-11-24

### 新增

- AssetBundle 模拟分析基于临时序列化数据检测跨包内容重复，分别统计同对象重复和内容重复，并估算重复数据的字节数。模拟结果新增“写入资源”列表，显示 SBP 实际写入的资源。
- AssetBundle 窗口增加代码、Shader 和“直接资源数大于 1”筛选。悬浮重复资源可查看写入该资源的 Bundle。
- AssetBundle 布局报告升级至第 3 版，记录资源加载索引。窗口标黄同包内完全相同的索引。
- AssetBundleBuilder 支持扫描 `Packages/...` 下的资源，兼容带 `@版本` 的 Package 路径。

### 变更

- `WindowConfigAttribute` 统一配置窗口层级、同层前置窗口和关闭后的回收时间。默认层级为 `HUD`，回收时间为 60 秒，设为 0 可关闭自动回收。可通过 `IWindow.UILayer` 查询窗口层级。
- AssetBundle 名统一转为小写，同名构建定义合并。资源地址采用去掉扩展名的原始文件名并保留大小写，同包保留不同路径下的同名资源。
- AssetBundle 构建列表按直接资源标记重复配置。若构建布局仍有包名冲突（忽略大小写），构建会终止并输出冲突包名及直接资源路径。窗口将冲突包名标红并置顶。
- AssetBundle 模拟分析只在当前活动场景有未保存修改时提示保存，Shader 和 ComputeShader 导入对象的脏状态不再阻止分析。
- `CreateObj` 和 `CreateObjAsync` 在包名与资源地址相同时走单参数加载。Editor 资源桥接的单参数加载优先匹配地址，可回退到包内首个匹配类型的资源。
- SVCCollector 将新收集的 Shader 变体增量合并到已有集合。
- UPM 包版本更新至 `1.0.2`。

### 修复

- 修复扫描 `Assets/...` 和 `Packages/...` 子目录时生成的资源路径缺少配置目录前缀的问题。
- Editor 资源桥接卸载场景时使用解析后的场景路径。
- 将 `UnityDebugger` 的 `HideInCallstack` 标记限定在编辑器编译中。

### 升级提示

- 从 `IWindowManager.Open` 和 `OpenAsync` 的调用中移除 `UILayer` 参数，在窗口类型上用 `[WindowConfig(Layer = UILayer.Popup)]` 指定层级。自行实现 `IWindow` 的类型需提供 `UILayer`。
- 将 `WindowOpenBeforeAttribute` 迁移到 `WindowConfigAttribute.OpenBeforeType`，将 `Window.KeepAliveTime` 的配置迁移到 `WindowConfigAttribute.DestroyTime`。
- `ITimerObject.IsTimerAlive` 更名为 `Alive`，`UGUIHelper` 更名为 `UIHelper`。
- 按新规则重打包后，将原来使用完整资源路径加载同名资源的调用改为使用资源地址。地址完全相同的资源可通过 `LoadAllAssets<T>` 批量获取。

## [1.0.1] - 2026-11-20

### 新增

- 新增 AssetBundle 构建布局报告：正式构建保存 `AssetBundleBuildLayout.json`，`AssetBundleWindow` 支持查看正式布局、模拟分析当前配置，并生成独立的分析报告。
- `IResLoader` 新增按 `abName` 与 `assetName` 精确加载合包子资源的同步与异步接口；`IResLoaderEx` 的 `CreateObj` 系列同步支持该加载方式。
- 新增 AssetBundle 构建布局数据模型与 Editor 测试覆盖。

### 变更

- 重构 AssetBundle 构建工具与窗口，区分直接资源和间接依赖，记录资源引用来源，并按对象标识检测跨 Bundle 重复对象。
- 更新 AssetBundleBuilder、ResLoader、快速开始和 README 文档，补充模拟分析与合包资源加载说明。
- UPM 包版本更新至 `1.0.1`。

### 修复

- 修复 `ProfilerGUIBehaviour` 在 Unity 原生构造阶段创建 `ProfilerRecorderEx` 的初始化时机问题，改为在 `Awake` 中初始化并支持安全销毁。

## [1.0.0] - 2026-11-07

### 新增

- 按 Runtime 与 Editor 模块提供可从 Unity Package Manager 导入的示例。
- 补充快速开始、模块接口、资源生命周期和 Editor 构建工具文档。

### 变更

- UPM 包版本更新至 `1.0.0`。
- 将运行时代码与 Editor 工具分别整理到 `EasyFramework/Runtime` 和 `EasyFramework/Editor`，Profiler 独立放置于 `EasyFramework.Profiler`。
- 将文档目录由 `Documentation/Editor.Tools` 调整为 `Documentation/Editor`，同步更新 README 与源码链接。
- 清理旧版 Socket API；使用旧 `FSocket`、`TChannel` 或 `ReceiveBuffer` 类型的项目需要迁移到新的 socket channel 与 ring buffer API。

### 升级提示

- 源码目录已调整。若项目脚本直接定位包内文件，请改用 `EasyFramework/Runtime`、`EasyFramework/Editor` 和 `EasyFramework.Profiler` 下的新路径。

### 修复

- 修复 Profiler 计数器归零后界面仍显示旧值的问题。
