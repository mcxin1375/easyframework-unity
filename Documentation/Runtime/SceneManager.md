# F.SceneManager

`F.SceneManager` 管理业务 Scene 的实例、进入退出、激活和帧分发。业务 Scene 是业务模块的生命周期单元，不要求对应 Unity 场景；Unity 场景的加载与卸载由 `F.SceneLoader` 负责。所有管理器入口均在 Unity 主线程调用。

每个 Scene 类型首次使用时由管理器创建并调用 `OnCreate`，退出后缓存实例，下一次进入继续复用。`Scene<T>.Instance` 每次从管理器获取或创建实例，`GetScene<T>()` 则只查询、不创建。生命周期操作统一使用管理器泛型入口；直接实现 `IScene` 的类型也通过这些入口创建和操作。每次调用返回的 ETask 独立且只能消费一次。

| 接口 | 说明 |
| --- | --- |
| `EnterAsync<T>()` | 创建或复用 T，设置默认参数并进入 |
| `EnterAsync<T, T1>(in p1)` | 传入一个强类型参数，T 实现对应 `ITParams<T1>` |
| `EnterAsync<T, T1, T2>(in p1, in p2)` | 传入两个强类型参数 |
| `EnterAsync<T, T1, T2, T3>(in p1, in p2, in p3)` | 传入三个强类型参数 |
| `ExitAsync<T>()` | 退出已缓存的 T；未创建或已经退出时完成 |
| `ExitAllAsync()` | 快照全部已创建实例，发起普通退出并等待本批任务 |
| `GetScene<T>()` | 只查询缓存，不创建实例 |
| `EnterList` / `ActiveScene` | 已开始进入且尚未开始退出的 Scene；最后一项为 Active，列表为空时 Active 为 null |
| `HasEnter<T>()` / `HasActive<T>()` | 查询缓存实例是否已进入或为 Active，不创建实例 |

```csharp
using EasyFramework;

public sealed class GameScene : Scene<GameScene>
{
    protected override ETask OnEnterAsync() => ETask.CompletedTask;
    protected override ETask OnExitAsync() => ETask.CompletedTask;
}

await F.InitializeAsync();
var scene = await F.SceneManager.EnterAsync<GameScene>();
bool active = F.SceneManager.HasActive<GameScene>();
await F.SceneManager.ExitAsync<GameScene>();
```

## 生命周期和参数

每个 Scene 的进入和退出按顺序执行，不同 Scene 可以同时推进。进入真正开始时才调用 `SetParams`，无参进入对实现 `ITParams` 的实例调用 `SetParamsDefault`。等待期间保留传入值或引用，不深拷贝引用对象。setter 抛错时，本次任务向调用方传播异常，不进入、不改变列表、不重试，也不撤销 setter 已写入的内容。

进入请求使用与 `WindowManager` 相同的 [`TParamsObject`](TParams.md) 对象池保存参数：值类型在提交时复制，引用类型保留原引用；无参进入且 Scene 未实现 `ITParams` 时不租用参数对象。请求开始并应用参数后立即归还参数对象；setter 抛错或尚未开始的请求被覆盖时也会归还，并清除对象持有的值和引用。参数对象不需要业务代码手动管理。

开始进入前加入 `EnterList`；已经进入的 Scene 再次进入时先移出原位置、再放到末尾，重新执行进入和 AfterEnter，不先退出，也不重复绑定监听。开始退出前从列表移除；退出后继续缓存实例。进入尚未结束的 Active Scene 默认可以接收帧更新；开始退出后停止默认更新。`Scene<T>` 的 `UpdateEnabled` 默认要求已进入且 Active，子类可重写；直接实现 `IScene` 的类型自行决定帧回调行为。帧分发使用同一帧快照，退出或刷新进入的实例从当前快照失效。

激活变化先通知旧 Active 停用，再通知新 Active 激活。通知中可以提交请求；管理器在本轮通知结束后推进这些请求。单个 Scene 的 `OnSetActive` 抛错会记录，其他激活通知及生命周期仍会继续。

`Scene<T>` 负责发现和注册 `ISceneComponent`、绑定和移除监听、按顺序执行业务与组件的 Enter / AfterEnter / Exit，并在成功完成相应阶段后发送 `OnEnterEvent` / `OnExitEvent`。管理器只调用 `IScene`，不调度组件和基类事件；直接实现 `IScene` 可自行组织内部行为。计时器保持框架现有行为，不随 Scene 自动增加暂停或删除规则。

## 请求覆盖和退出

已经开始的生命周期不会被中断，即使期间收到新请求，成功时仍执行后续阶段和完成事件。同一 Scene 尚未开始的请求只保留最新一次；被覆盖的任务以取消状态完成，等待时抛出 `OperationCanceledException`，并记录包含类型和前后请求的警告。已开始的任务完成时，场景可能已被后续请求改变；需要最终状态时查询管理器。

正在退出时重复 Exit 会复用该次退出，每个调用分别等待；已退出且没有待处理进入时，Exit 直接完成。生命周期或激活回调可以发起请求，但不要在某个 Scene 自己正在执行的异步生命周期中等待该 Scene 后续操作，否则会互相等待。

进入请求和每个退出等待者都使用继承 `ETask.TaskAwaiter` 的池化任务源。每次调用返回的 `ETask` 仍然独立，只能消费一次；任务结果被消费后由 `ETask` 的后续调度回收任务源。即使取消后的任务尚未消费，其持有的参数对象也会在请求被覆盖时归还。无需等待的任务应调用 `Forget()`，以消费结果并允许任务源回池。

`ExitAllAsync` 调用时快照已创建的 Scene，先按 `EnterList` 从第一项到最后一项依次发起普通 Exit，再处理其他缓存实例；全部发起后等待本批请求。正在进入的 Scene 先完成进入，再处理其待退出请求。若本批未开始的 Exit 被后续 Enter 覆盖，批量任务等待其他本批请求结束后以取消状态完成；后续新请求也可能让批量完成时列表非空。批量回调产生的新请求按实际收到的先后参与同一套规则。

## 异常与迁移

进入期间的监听绑定、`OnEnterAsync`、AfterEnter、组件回调或 `OnEnterEvent` 抛错时，`EnterAsync` 返回失败任务，等待时抛出原始异常；`OperationCanceledException` 对应取消状态。管理器不会重复记录该异常，调用方应通过 `await` 处理；无需等待时可使用 `Forget()` 交给未观察异常处理器。失败不会回滚 `EnterList`，也不会自动重试；场景仍可退出或再次进入，已提交的后续请求会继续处理。业务需要自行处理可能只完成一部分的初始化和清理。

如果在 `FlowMachine` 的状态回调中进入场景，该异常会先传到状态回调，再由流程机按其异常策略记录并结束；流程机的 `EnterAsync` 不会向外重新抛出，详见 [FlowMachine](FlowMachine.md#切换异常与销毁)。

`OnExitAsync` 和退出事件的异常仍由管理器记录，不重新抛出，也不回滚列表。创建实例或 `OnCreate` 失败会向调用方传播，管理器移除该次缓存。参数 setter 失败也会向调用方传播，且不会改变列表。激活回调异常的处理见上文。

旧 `Controller<T>`、`IController`、`ControllerComponent` 及 `F.ControllerManager` 已迁移为 `Scene<T>`、`IScene`、`SceneComponent` 和 `F.SceneManager`，没有兼容层。将 `X.Instance.EnterAsync(...)` 改为 `F.SceneManager.EnterAsync<X, ...>(...)`，将实例退出改为 `F.SceneManager.ExitAsync<X>()`；`GetController` / `TopController` 分别改为 `GetScene` / `ActiveScene`。重编译依赖程序集。若同时使用 Unity 的 `SceneManager`，请使用 `UnityEngine.SceneManagement.SceneManager` 或类型别名。

源码：[ISceneManager.cs](../../EasyFramework/Runtime/Manager/SceneManager/ISceneManager.cs)、[SceneManager.cs](../../EasyFramework/Runtime/Manager/SceneManager/SceneManager.cs)、[IScene.cs](../../EasyFramework/Runtime/Manager/SceneManager/IScene.cs)、[Scene.cs](../../EasyFramework/Runtime/Manager/SceneManager/Scene.cs)、[SceneComponent.cs](../../EasyFramework/Runtime/Manager/SceneManager/SceneComponent.cs)。
