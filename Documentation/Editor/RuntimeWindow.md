# RuntimeWindow

在 Unity 菜单 `EasyFramework/Windows/RuntimeWindow` 打开运行时诊断窗口。可查看 Debug、AssetBundle、AssetBundleLoader、ETask Tracker 和 DLC 更新五个页签。

## Debug

显示 ETask 线程信息、对象池计数，以及已创建的 SceneManager、SceneLoader 和 SpriteLoader 状态。绘制页面不会创建这些模块，也不会创建 FBehaviour 场景宿主。进入 Play Mode 并由业务初始化模块后，页面显示实时数据。

## AssetBundle

显示 AssetBundleLoader 当前登记的 Bundle。Loaded 开启时隐藏尚未加载的 Bundle；Deps 控制是否展开依赖项。只有 AssetBundleLoader 已创建后才有数据可显示。

## AssetBundleLoader

列出资源请求总数、是否允许切换版本、每个 Bundle 的引用数、空闲缓存剩余秒数，以及持有者的类型和存活状态。资源池还显示资源名。引用数包含依赖引用，与持有者数量含义不同。倒计时归零后，仍有存活持有者或正在加载的请求会继续保留。搜索框按 Bundle 名过滤。只有 AssetBundleLoader 已创建后才有数据可显示。

## ETask Tracker

1. 开启「跟踪任务」后再复现问题。列表按创建顺序显示本轮编号、类型或异步方法名、状态和耗时。等待中的耗时持续增长，完成后固定为执行耗时，另显示等待消费的时间。
2. 按类型或方法名搜索，或选择「仅完成未消费」。成功、异常、取消的任务都可能尚未消费。先核对调用方是否计划延迟读取结果，再判断是否遗漏了 await 或 Forget。
3. 需要定位创建位置时再开启「采集堆栈」。它只影响之后创建的任务。展开行即可查看和复制堆栈。堆栈采集有额外开销，性能采样前请关闭。

跟踪默认关闭，只在 Editor 中编译。每次进入 Play 会清除上轮记录，窗口在同一编辑器会话的域重载后恢复开关。清空记录、关闭跟踪或关闭窗口不会取消或消费业务任务。关闭窗口同时关闭跟踪和堆栈采集。

跟踪器通过弱引用观察 `ETask.TaskAwaiter`，同一实例回池后复用会获得新编号。已消费或已被 GC 回收的记录会移除，最多保留 1,024 条，超限时淘汰最早的记录。列表每页最多显示 50 条。详情见 [ETask](../Runtime/ETask.md)。

## DLC 更新

显示最近一次 DLC 初始化或显式更新的目标版本、阶段、文件进度、缓存命中、已校验字节、预计下载量和传输中待校验字节。失败时显示错误类别和可用的失败资源名。文件进度达到 100% 时仍有可能处于校验或切换阶段，请以终态判断结果。

Editor 直读模式会跳过 DLC 初始化。要观察完整更新，请在配置好版本服务的 HotUpdate 模式下显式调用 [UpdateAsync](../Runtime/DLCManager.md)。只打开页面不会创建管理器、初始化框架或触发下载。

源码：[RuntimeWindow.cs](../../EasyFramework/Editor/Window/RuntimeWindow/RuntimeWindow.cs)。
