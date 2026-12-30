# Profiler

Profiler 是包内独立模块，程序集为 `EasyFramework.Profiler`，命名空间为 `EasyFramework.Profiler`。它不通过 F.Profiler 访问，用于性能面板、错误显示和 Shader 变体错误通知。

## 配置与启动

项目设置由 ProfilerSettings 保存，Editor 入口为 Project Settings > EasyFramework > Profiler。ProfilerManager 是唯一运行时全局单例和组件宿主，继承框架已有的 SingletonBehaviour；性能面板、错误面板及输入遮罩均为普通 MonoBehaviour，由 Manager 按设置创建与协调。通过 `FProfiler.Manager` 获取管理器，不再直接创建 ProfilerBehaviour 或遮罩单例。性能面板收起时只运行摘要计数器，展开详情时才启动详细 Recorder，收起时释放它们。配置包括模块开关、输入遮罩开关、颜色和字号。

`ProfilerSettings.autoInitialize` 默认关闭。运行时初始化回调仅在该值为 true 时启动管理器；为 false 时不会自动创建 Profiler 宿主、面板、Recorder 或日志订阅。性能面板的配置默认开启，该配置只在启动模块后生效。发布前应在 Project Settings 中明确设置是否自动启动诊断组件。

关闭自动初始化后，仍可在 Unity 主线程显式启动：

```csharp
using EasyFramework.Profiler;

FProfiler.Manager.ProfilerGUIBehaviour = true;
```

访问 `FProfiler.Manager` 会显式启动模块；开关仅控制自动入口。重复访问复用同一管理器与宿主。运行中修改 autoInitialize 不会停止已经启动的模块。字段默认值不覆盖项目已保存的设置。

## 运行时模块与开关

自定义 asmdef 需要引用 EasyFramework.Profiler 并导入 `EasyFramework.Profiler` 命名空间。以下属性均在 Unity 主线程通过 `FProfiler.Manager` 读取或设置：

| Manager 属性 | Settings 字段 | 字段默认值 | 行为 |
| --- | --- | --- | --- |
| `ProfilerGUIBehaviour` | `profilerGUIBehaviour` | true | 开启时添加性能面板，关闭时移除并释放 Recorder |
| `ErrorGUIBehaviour` | `errorGUIBehaviour` | true | 开启时按需添加错误面板并接收新错误；关闭接收后保留已有面板与日志 |
| `BlockUIInput` | `blockUIInput` | true | 按当前面板持有状态启停透明遮罩的射线拦截，保留缓存对象 |

Manager 每帧检查 Settings 变化；通过上述属性写入时立即协调设置和模块。组件移除遵循 Unity 的帧末销毁时机，同帧关闭再开启后，Manager 会在后续更新中补回缺失组件。错误面板继续使用原 Close / Clear 关闭或清空已有日志，关闭错误接收开关不等于隐藏面板。

```csharp
using EasyFramework.Profiler;

public static class ProfilerExample
{
    public static void StopModulesAndErrorCapture()
    {
        var profiler = FProfiler.Manager;
        profiler.ProfilerGUIBehaviour = false;
        profiler.ErrorGUIBehaviour = false; // 停止新错误接收，已有日志仍由 Close / Clear 处理。
    }
}
```

多摄像机检测功能已移除：`MultipleCameraDebugBehaviour` 组件、`ProfilerManager.MultipleCameraDebugBehaviour` 属性和 `ProfilerSettings.multipleCameraDebugBehaviour` 字段不再提供，原有代码中的相关调用需要删除；已保存的旧设置字段不再生效。

## 指针交互

面板使用 IMGUI 绘制，通过 [F.InputManager](InputManager.md) 处理点击和拖动。性能面板启用期间监听标题点击，错误面板仅在有日志且面板启用时监听。点击需由同一触点或鼠标左键在同一按钮区域按下并释放，拖动超过 10 像素会取消该次点击。关闭面板会解除监听。

## 输入遮罩

性能详情展开或错误面板存在待显示日志时，Profiler 内部共用一个全屏透明 UGUI 射线遮罩，阻止新的鼠标、触摸点击穿透到下层 UI。`ProfilerSettings.blockUIInput` 默认开启，也可通过 `FProfiler.Manager.BlockUIInput` 修改；关闭后遮罩停止拦截，重新开启时按当前面板状态恢复。普通 `ProfilerInputBlocker` 组件由 Manager 按需添加，缓存 Canvas 和全屏透明 Image，只切换 Image 的 `raycastTarget`，不反复创建销毁。折叠详情、关闭最后一条错误、Clear、禁用或销毁面板时只移除自身的遮罩持有；另一面板仍显示时继续拦截。

面板不访问 WindowManager，也不修改 EventSystem 的开关，业务原有的启用或禁用状态继续生效。错误面板保留原有日志栈、滚动、Close / Clear 及 IMGUI 显示，原来的 EventSystem 开关写入由透明射线遮罩替代。此遮罩只拦截新的指针射线，不阻断原始 Input 读取、键盘或手柄导航，也不取消已经开始的拖拽。

## 数据与事件边界

FPS 使用 `Time.realtimeSinceStartupAsDouble` 的单调时钟按约 1 秒累计周期计算，不受 `timeScale` 影响，并同时显示平均帧时间；CPU/GPU 帧时间通过 `FrameTimingManager` 采集，显示 Unity 最新提供的样本，因此可能比当前帧滞后。设备不支持或暂时没有 FrameTiming 时显示 `N/A`。`ProfilerRecorder` 的非渲染计数器每帧读取，渲染计数器在 Game 相机完成渲染后读取 `CurrentValue`，同帧多相机以该帧最后一次渲染快照为准。

SRP 使用 `RenderPipelineManager.endContextRendering`，内置管线使用 `Camera.onPostRender`。渲染回调逐帧采样；固定容量的预分配历史缓冲区统计最近 1 秒的最近值、平均值和峰值，缓冲区不随运行时间增长。面板文本仍每 0.5 秒刷新，采集频率与显示频率分离。采样器在初始化时缓存属性 getter/setter 委托，不在逐帧读取时反射或装箱。

支持 Editor、Development Player 及非 Development Player，不依赖 `UnityEditor.UnityStats`。计数器不再按 Editor/Player 硬隐藏；正式包依据 `AvailabilityNonDevelopment` 标记过滤，其他平台按 Recorder 有效性判断。不可用指标显示 `N/A`，有效的 0 会显示为 0。直接读取 long 属性时，可结合 `ProfilerRecorderEx.IsAvailable(nameof(ProfilerRecorderEx.DrawCallsCount))` 判断可用性；`FormatNumber` / `FormatByte` 也区分 0 和不可用。

内存计数器是 Unity Profiler 提供的运行时统计；总内存和 GC 使用量另保留模块启动后的采样峰值。`SystemInfo.systemMemorySize` 与 `graphicsMemorySize` 表示设备容量，不是进程当前占用。Android 详情面板额外每秒读取一次 `android.os.Debug.getPss()`，显示进程 PSS；其他平台标为 `N/A`。PSS 与 Unity 内存计数口径不同，不应相加。

`Application.logMessageReceivedThreaded` 回调只向并发队列写入错误、断言和异常日志。ProfilerManager.Update 在 Unity 主线程消费队列、解析和去重 Shader 错误、更新错误面板，再派发 `OnShaderVariantError`；日志到界面与事件之间有帧延迟。原 ProfilerBehaviour 单例宿主已移除，功能组件只通过 Manager 协调。

OnShaderVariantError 参数为 ShaderVariantInfo，订阅者在主线程执行。相同 Shader 错误文本在管理器生命周期内只处理一次；普通错误不去重。无法解析的 Shader 文本作为普通错误显示，订阅者异常被记录，后续日志和订阅者仍可处理。结束使用时取消订阅。`ProfilerManager.DestroyInstance()` 按 Unity 的延迟销毁规则结束 Manager 宿主、托管组件及缓存遮罩；Manager.OnDestroy 取消日志订阅并丢弃其待处理队列，之后晚到的旧回调不会通知新管理器。

## 验证范围

此前的 Edit Mode、Play Mode 与 Windows Mono Player 结果是在采样调度调整之前记录的，不覆盖逐帧历史窗口、FrameTimingManager、详情 Recorder 按需启停或 Android PSS。1.0.4 在 Unity 2022.3.62f3 隔离工程中通过命令行运行了 6 项 ProfilerRecorder Edit Mode 测试；没有进行本次 Play Mode 或真机验证。Android、IL2CPP 及不同图形 API 的支持情况仍需在目标设备验证。

源码：[FProfiler.cs](../../EasyFramework.Profiler/Runtime/FProfiler.cs)、[ProfilerManager.cs](../../EasyFramework.Profiler/Runtime/Manager/ProfilerManager.cs)、[ProfilerSettings.cs](../../EasyFramework.Profiler/Runtime/Manager/ProfilerSettings.cs)、[ProfilerGUIBehaviour.cs](../../EasyFramework.Profiler/Runtime/Behaviour/ProfilerGUIBehaviour/ProfilerGUIBehaviour.cs)、[ProfilerRecorderEx.cs](../../EasyFramework.Profiler/Runtime/Behaviour/ProfilerGUIBehaviour/ProfilerRecorder/ProfilerRecorderEx.cs)、[ProfilerProvider.cs](../../EasyFramework.Profiler/Editor/ProfilerProvider.cs)。
