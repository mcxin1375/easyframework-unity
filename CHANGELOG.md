# 更新日志

## [未发布]

### 新增

- [快速开始](Documentation/GettingStarted.md#一次完整调用) 提供初始化、预览资源、进入场景、带参窗口、等待结果与退出清理的可编译示例。运行时管理器接口补充失败、等待、参数应用和释放约定。
- RuntimeWindow 增加资源引用和版本切换状态，CIBuilder 增加执行步骤预览。配套仓库提供独立副本的命令行验证脚本。

### 变更

- SVCCollector 的 Shader 变体裁剪在新建设置时默认关闭，已有项目保存的配置保持不变。
- `FBehaviour` 的销毁日志直接使用宿主名称，避免重复添加方括号。

- `F.InitializeAsync` 并发调用共享本次初始化的原始异常。场景加载失败现在抛出异常，显式卸载失败会保留原场景登记。`FlowMachine` 仍会记录回调错误，业务通过 `IsEnter<T>()` 确认切换。
- DLC 远端更新仅用于 HotUpdate 模式。不同清单需要在首次加载资源前或释放旧请求后切换，切换失败保留旧索引与文件。HybridCLR 启动会检查元数据结果。
- 窗口等待源按实例隔离。直接调用旧 `WindowAwaiter<T>` 静态方法的代码请迁移到 `IWindowAwaiter<T>` 实例接口，关闭时未完成的等待会取消。无参复用会清空自动生成的参数字段，已有自定义默认设置仍生效。请同步更新生成器 DLL。
- `UIScrollRectList` 删除未消费的 OnItemPress、GetItemSizeDelegate 和 GetItemPositionDelegate，动态布局由 UIScrollRectBehaviour 配置。移除已停用的解压配置 unzipParallel 和整段注释的旧实现。
- AudioPlayer 优先使用场景已有的有效监听器。禁用日志不再格式化对象，触摸改用 GetTouch，滚动时复用已有布局，驻留 Bundle 跳过重复下载与文件校验。
- AssetImporter 会检查目录重叠并保留已有元文件。Excel 导表遇损坏工作簿会在写出前失败。CI 会跳过 AssetBuilder 已包含的独立 AB 和 DLC 步骤，AB 构建拒绝与 DLC 资源键冲突的 AppendHashToAssetBundleName。升级后请使用 Install Tools~ 更新工程内的工具副本。

### 修复

- 修复资源导入关闭差异删除时仍清理目标目录、镜像上传对相对路径误删，以及按 MD5 首次复制失败。
- 修复 Samples 和生成代码编译问题，处理同名类型、混合声明和窗口等待返回类型。
- 修复异步批量资源类型转换、下载未结束请求提前回池、场景缺包一直等待、预热缺失资源空引用，以及窗口关闭后重新显示或被其他刷新异常误销毁。
- 修复 FSM 状态特性串用、销毁后监听残留、计时器回调替换误删、任务回池残留引用和暂停时网络重试停滞。释放后的任务队列拒绝新任务。
- 修复编辑器关闭 Domain Reload 后连续进入 Play 的宿主和任务调度，构建异常后重置 Shader 裁剪状态。平台输出目录和发布扩展缓存按当前目标与配置解析。
- 业务 Scene 进入期间发生异常时，`F.SceneManager.EnterAsync` 现在向等待它的调用方传播原始异常，不再将请求标记为成功；失败不会自动回滚场景列表，详见 [SceneManager](Documentation/Runtime/SceneManager.md#异常与迁移)。

## [1.0.9] - 2026-12-11

### 新增

- 新增业务 `Scene<T>`、`SceneComponent` 和 `F.SceneManager`，管理业务 Scene 的实例、进入退出、激活与帧分发；Unity 场景加载仍由 `F.SceneLoader` 负责。
- 新增池化的 `TParamsObject`，支持临时保存强类型或非泛型参数，并在之后应用到 `ITParams` 目标。
- Roslyn 窗口和参数代码生成器支持 `internal` 窗口类型及其程序集内部参数类型。

### 变更

- PlayerBuilder 将 `IPlayerBuilderOptions` 和默认实现 `PlayerBuilderOptions` 分别重命名为 `IPlayerBuilderHandler` 和 `PlayerBuilderHandler`；默认实现扩展原构建逻辑以执行发布并返回 `BuildReport`，PlayerBuilder 负责分发报告事件。
- `PlayerBuilderHandler` 按 Build Target 分派到可重写的平台发布方法，保留默认的 Unity 构建实现。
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
