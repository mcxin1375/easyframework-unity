# F 总览

`F` 是 EasyFramework 的全局入口。业务通过 `F.xxx` 访问运行时模块；业务 Scene 的实例和进入退出由 `F.SceneManager` 管理，Unity 场景加载由 `F.SceneLoader` 负责。

```csharp
using EasyFramework;

public static class GameBootstrap
{
    public static async ETask StartAsync()
    {
        await F.InitializeAsync();
        await F.SceneManager.EnterAsync<GameScene>();
    }
}

public sealed class GameScene : Scene<GameScene>
{
    protected override ETask OnEnterAsync() { FDebug.Log("Game entered"); return ETask.CompletedTask; }
}
```

## 初始化

在进入业务流程前等待 `F.InitializeAsync()`，再使用资源、窗口或 DLC。当前源码没有 `F.Initialize()`。

初始化依次等待 DLCManager 和 AssetBundleLoader 初始化。配置与其他模块通过各自的入口按需创建；`F.Behaviour` 由使用它的模块按需创建。

框架不会自动调用 `F.InitializeAsync()`；Unity 启动回调设置日志级别，编辑器进入新一轮 Play 时还会清理旧运行状态。业务必须在使用依赖初始化的模块前主动等待 `await F.InitializeAsync()`。初始化只使用 ETask，每次调用返回各自独立、单次消费的 ETask；成功后重复调用直接完成。请在 Unity 主线程调用初始化入口。

同一轮初始化共享一次执行。DLC 版本、清单或资源索引失败时，框架在初始化入口记录原异常，所有等待者收到本轮原异常。下一次调用会重新尝试。资源加载器先准备完整索引，校验成功再替换。业务仍需处理单个资源缺失的情况。

## 如何判断操作是否成功

| 等待的操作 | 操作结束后 |
| --- | --- |
| `F.InitializeAsync()` | 正常返回即可使用已配置的资源系统。失败抛异常。 |
| `F.WindowManager.OpenAsync<T>()` | 返回非空才可访问窗口。加载冲突、失败或中途关闭返回 null。 |
| `F.SceneManager.EnterAsync<T>()` | 失败抛异常，业务实例可能已入栈。被新请求替换的待处理请求会取消。 |
| `F.SceneLoader.LoadSceneAsync(name)` | 返回时场景就绪。缺包或操作失败会抛异常。 |
| `flow.EnterAsync<T>()` | 流程机会记录异常。需要确认目标已进入时检查 `flow.IsEnter<T>()`。 |
| `F.DLCManager.UpdateAsync()` | 仅 Success 代表更新成功。在首次加载资源前切换版本。 |
| `F.Event.InvokeAsync(value)` | 本轮通知结束。订阅者失败会记录并继续，关键业务步骤应直接等待。 |

完整的初始化、带参窗口、异常恢复和成对释放示例见[快速开始](../GettingStarted.md#一次完整调用)。

## 入口索引

| 入口 | 职责 | 文档 |
| --- | --- | --- |
| `F.Settings` | 参数与运行路径 | [Settings](EasyFrameworkSettings.md) |
| `F.Behaviour` | Unity 生命周期宿主 | [Behaviour](FBehaviour.md) |
| `F.SceneManager` | Scene 实例、进入退出、栈与帧分发 | [SceneManager](SceneManager.md) |
| `F.Event` | 同步派发与异步逐个等待事件 | [Event](Event.md) / [异步事件](AsyncEvent.md) |
| `F.ResLoader` | 资源加载与持有关系 | [ResLoader](ResLoader.md) |
| `F.DLCManager` | 版本与文件下载 | [DLCManager](DLCManager.md) |
| `F.WindowManager` | 窗口、层级与生命周期 | [WindowManager](WindowManager.md) |
| `F.SpriteLoader` | SpriteAtlas 与 Sprite | [SpriteLoader](SpriteLoader.md) |
| `F.ShaderLoader` | Shader 资源 | [ShaderLoader](ShaderLoader.md) |
| `F.SceneLoader` | 场景管理 | [SceneLoader](SceneLoader.md) |
| `F.InputManager` | 旧版 Unity Input 输入事件 | [InputManager](InputManager.md) |
| `F.PoolManager` | GameObject 对象池 | [PoolManager](PoolManager.md) |
| `F.AudioPlayer` | 音效、音乐与频道 | [AudioPlayer](AudioPlayer.md) |

ETask 是独立类型，见 [ETask](ETask.md)。异步流程状态机由业务自行创建和持有，见 [FlowMachine](FlowMachine.md)，`F` 不提供其全局入口。HybridCLR 接入通过 `FHybridCLR.Manager` 使用，见 [HybridCLRManager](HybridCLRManager.md)。Profiler 独立程序集通过 `FProfiler.Manager` 管理，见 [Profiler](Profiler.md)。ECS 由项目直接创建和维护 World，见 [ECS](WorldManager.md)。

完整流程见 [快速开始](../GettingStarted.md)，可导入代码见 [基础示例](../Examples.md)。

源码：[F.cs](../../EasyFramework/Runtime/F.cs)。
