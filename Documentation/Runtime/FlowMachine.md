# FlowMachine

`FlowMachine` 是业务自行创建和持有的异步流程状态机，不是单例，也没有 `F` 全局入口。状态实现独立的 `IFlowState`，或继承 `FlowState`；首次进入时创建，之后按类型缓存和复用。不同机器各自持有独立缓存。

```csharp
using EasyFramework;
using System.Threading;

public sealed class LoginFlowState : FlowState
{
    protected override async ETask OnPreEnterAsync(CancellationToken token)
    {
        if (await F.WindowManager.OpenAsync<LoadingWindow>() == null)
            throw new System.InvalidOperationException("无法打开 LoadingWindow。");
        token.ThrowIfCancellationRequested();
        await ETask.NextFrame(token);
    }

    protected override async ETask OnEnterAsync(CancellationToken token)
    {
        await F.SceneManager.EnterAsync<LoginScene>();
        token.ThrowIfCancellationRequested();
        F.WindowManager.Close<LoadingWindow>();
    }

    protected override ETask OnExitAsync(CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        return F.SceneManager.ExitAsync<LoginScene>();
    }
}

// 由业务持有并调用。
var flow = new FlowMachine();
await flow.EnterAsync<LoginFlowState>();
flow.Destroy();
```

示例中的 `LoginScene` 和 `LoadingWindow` 由业务定义。使用依赖框架初始化的模块之前，先等待 `F.InitializeAsync()`。`NextFrame` 为 UI 提供渲染机会，但不保证屏幕实际显示结果。

## 接口与参数

| 接口 | 说明 |
| --- | --- |
| `EnterAsync<T>()` | 首次创建或复用状态并进入；若实现 `ITParams`，先设置默认参数 |
| `EnterAsync<T, T1>(value)` | 向实现 `ITParams<T1>` 的状态传入一个参数 |
| `EnterAsync<T, T1, T2>(...)` / `EnterAsync<T, T1, T2, T3>(...)` | 向状态传入两个或三个强类型参数 |
| `GetState<T>()` | 查询已创建的状态；未创建时返回 `null` |
| `IsEnter<T>()` / `CurrentState` | 查询已完成进入的当前状态 |
| `Status` | 当前机器处于 `Idle`、`Entering` 或 `Destroyed` |
| `Destroy()` | 同步取消流程、调用已创建状态的销毁回调并清理缓存 |

状态需要实现 `IFlowState` 并有公共无参构造函数；实现对应 `ITParams` 接口即可接收入参。重复进入当前状态也会重新设置参数并执行预进入、退出和进入流程。进入重载直接设置强类型参数，不为捕获参数创建委托；状态首次创建、`ETask`、业务回调及其调用的功能仍可能产生分配。

继承 `FlowState` 时，首次创建调用无参 `OnCreate`；进入前先等待目标状态的 `OnPreEnterAsync`，然后依次等待旧状态的 `OnExitAsync` 和目标状态的 `OnEnterAsync`；整个 `FlowMachine` 执行 `Destroy` 时调用已创建状态的 `OnDestroy`。`OnPreEnterAsync` 默认直接完成，可用于打开 Loading 等准备工作。流程不提供监听添加、移除回调；业务需要时在自己的进入和退出逻辑中处理。

## 切换、异常与销毁

`EnterAsync` 先创建或获取目标状态并设置参数，再首先等待目标状态的 `PreEnterAsync(token)`，然后等待旧状态的 `ExitAsync(token)`，最后等待目标状态的 `EnterAsync(token)` 并提交 `CurrentState`。准备期间 `CurrentState` 仍为旧状态；旧状态开始退出到新状态进入完成之间，`CurrentState` 为 `null`。

进入编排开始时 `Status` 为 `Entering`，当前编排完成后恢复 `Idle`。如果进入编排尚未完成时触发新的进入，机器先取消正在使用的令牌并创建新令牌，再启动新的编排；旧流程返回时不会覆盖新流程的状态或当前状态。机器处于 `Idle` 时正常发起下一次进入会继续使用现有令牌，只有打断进入或销毁时才取消它。机器不排队，也不等待被取消的业务回调结束后再执行新流程。

创建、设置参数、预进入、退出或进入发生异常时，`EnterAsync` 使用 `FDebug.LogException` 记录异常并结束，不向调用者重新抛出。准备目标或预进入时失败会保留旧 `CurrentState`；旧状态开始退出后失败则不自动恢复，`CurrentState` 为 `null`。业务可以根据 `IsEnter<T>()` 或 `CurrentState` 判断目标是否已进入，并自行处理部分执行的资源。

例如，状态回调中等待 `F.SceneManager.EnterAsync<T>()` 时，场景进入异常会先传到状态回调，再由流程机记录；需要在状态中恢复时，可在该回调内捕获异常。

`Destroy()` 同步取消当前令牌，将 `Status` 设为 `Destroyed`，清空当前状态、调用缓存状态的 `OnDestroy` 并清理缓存。它不会等待或调用当前状态的异步 `OnExitAsync`。取消令牌的回调或某个状态的销毁回调抛错时，记录异常并继续释放与清理其他状态；重复销毁直接返回。销毁后调用 `EnterAsync<T>` 时，`GetOrCreateState<T>` 返回 `null`，不会创建状态、设置参数或执行进入流程。

同一轮的 `CancellationToken` 传给目标预进入、旧状态退出和目标进入回调。流程机在各异步回调返回后检查该令牌，防止被取消的流程继续切换或提交目标状态；业务回调内部需要自行检查令牌并决定如何处理。取消不会强制中断忽略令牌的异步操作，这类回调可能在新流程启动或 `OnDestroy` 后继续运行。若同一个缓存状态被重复进入，新参数也可能在上一轮回调结束前写入，业务需要根据本轮令牌处理。

Loading 和场景加载属于业务流程。例如，可以在目标状态的 `OnPreEnterAsync` 中打开 Loading、等待一帧，在 `OnEnterAsync` 中加载场景并准备业务，再在业务就绪后关闭 Loading。使用窗口、资源等模块前须先完成框架初始化。

源码：[FlowMachine.cs](../../EasyFramework/Runtime/Core/Flow/FlowMachine.cs)、[IFlowState.cs](../../EasyFramework/Runtime/Core/Flow/IFlowState.cs)、[FlowStatus.cs](../../EasyFramework/Runtime/Core/Flow/FlowStatus.cs)、[FlowState.cs](../../EasyFramework/Runtime/Core/Flow/FlowState.cs)。

### 同步 FSM

无需异步准备的同步状态使用 `FSM`。`FSM.CreateByAttribute<T>()` 在加载的程序集中只发现标记指定特性并实现 `FSM.IState` 的类型，不同特性的状态集合彼此独立。`Destroy()` 先退出活动状态以移除监听和 Tick，再逐个销毁状态。重复销毁不会重复退出。
