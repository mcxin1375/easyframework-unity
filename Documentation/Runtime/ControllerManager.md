# F.ControllerManager

`F.ControllerManager` 的类型是 `IControllerManager`，通过 `IController` 统一管理实例、进入栈、激活及帧分发。`Controller<T>` 提供业务回调、组件支持、监听维护、实例入口转发和只读查询；它的 `Instance` 在首次从管理器获取后保留静态引用，不决定进入退出时机。

管理器不引用 IControllerComponent，也不反射发现或分发组件。组件、监听、AfterEnter 和完成事件完全是 Controller<T> 的内部实现；业务可以直接定义 CustomController : IController，使用同一套管理器入口进入、刷新和退出，自行实现内部行为，无需继承基类或实现组件、AfterEnter、完成通知等额外接口约定。

所有入口在 Unity 主线程调用。继承基类的业务可以调用 X.Instance.EnterAsync(...) / ExitAsync()；Controller 分别在自身进入和退出流程末尾发送 OnEnterEvent 和 OnExitEvent。自定义 IController 可以使用管理器的泛型入口，也可以对已有对象使用 EnterAsync / ExitAsync 扩展方法。每个返回的 ETask 只消费一次。

## 管理器接口

| API | 说明 |
| --- | --- |
| `EnterAsync<T>()` | 创建或复用 T，使用默认参数进入，返回 `ETask<T>` |
| `EnterAsync<T, T1>(in p1)` | 强类型传入一个参数，T 必须实现 `ITParams<T1>` |
| `EnterAsync<T, T1, T2>(in p1, in p2)` | 强类型传入两个参数 |
| `EnterAsync<T, T1, T2, T3>(in p1, in p2, in p3)` | 强类型传入三个参数 |
| `ExitAsync<T>()` | 退出泛型缓存中的 T 实例；尚未创建或已退出时直接完成 |
| `ExitAllAsync()` | 按当前栈顶顺序逐个调用退出；每次退出分别占用操作标记 |
| `GetController<T>()` | 查询当前缓存的实例，不创建、不进入 |
| `TopController` | 当前栈顶 Controller，空栈时为 null |
| `EnterList` | 当前进入栈的只读视图 |
| `HasEnter<T>()` / `HasActive<T>()` | 查询泛型缓存中的 T 实例是否已入栈或为栈顶，不创建实例 |

按类型进入的泛型类型需要满足 `class, IController, new()`；有参重载另有对应的 `ITParams` 约束。管理器的泛型入口只使用内部字典中的实例，泛型退出复用实例退出流程；退出后该实例仍保留供复用。业务也可以使用 `IControllerExtensions` 直接进入或退出给定实例，传入对象无需属于字典，也不会替换其中的泛型实例；传入 null 进入时抛出 `ArgumentNullException`。

## 定义与使用

```csharp
using EasyFramework;

public sealed class GameController : Controller<GameController>
{
    protected override ETask OnEnterAsync() { FDebug.Log("Enter"); return ETask.CompletedTask; }
    protected override ETask OnExitAsync() { FDebug.Log("Exit"); return ETask.CompletedTask; }
}

public static class ControllerExample
{
    public static async ETask RunAsync()
    {
        await F.InitializeAsync();
        var controller = await GameController.Instance.EnterAsync();
        bool active = F.ControllerManager.HasActive<GameController>();
        await controller.ExitAsync();
    }
}
```

`Controller<T>.Instance` 首次通过管理器按需获取实例并保留静态引用。无参及 1～3 参数 EnterAsync 扩展方法和 ExitAsync 扩展方法将生命周期调用交给管理器；导入 `EasyFramework` 命名空间后，业务可以直接写 `BattleController.Instance.EnterAsync(args)`。不提供公开 Destroy 或 DestroyInstance，结束本轮业务时等待 ExitAsync。

静态 `Instance` 与管理器字典分别保存引用。内部 Destroy 移除字典条目或管理器实例被替换时，当前实现不会清除静态引用；之后 `T.Instance` 仍可能指向旧对象，而泛型入口重新创建另一对象。不要假设内部销毁后 `Instance` 会自动换成新实例。

Controller 基类的事件行为如下：

| 入口 | 基类事件 |
| --- | --- |
| `X.Instance.EnterAsync(...)` | Controller 自身的进入流程末尾发送 OnEnterEvent |
| `F.ControllerManager.EnterAsync<X>(...)` | 同样执行 Controller 自身的进入流程并发送 OnEnterEvent |
| `X.Instance.ExitAsync()` / `IController.ExitAsync()` 扩展 | Controller 自身的退出流程末尾发送 OnExitEvent |
| `F.ControllerManager.ExitAsync<X>()` / `ExitAllAsync()` | 同样执行每个 Controller 的退出流程并发送 OnExitEvent |

事件不属于管理器的接口约定。自定义 IController 可以按自己的实现决定内部阶段和通知，管理器不会附加基类事件行为。

## 参数与刷新进入

管理器的公开泛型入口先按类型获取或创建实例，再转发到内部的实例进入重载；实例扩展直接转发传入对象。获取和创建实例不检查或修改管理器的操作标记；有参进入对目标实例调用 `SetParams`，无参进入对实现 `ITParams` 的实例调用 `SetParamsDefault()`。若请求到达时管理器正在处理其他进入或退出，会在设置参数前拒绝；泛型进入仍可能先创建实例并调用 OnCreate。

参数 setter 在本次进入占用操作标记之前执行，setter 本身抛错直接向调用方传播。setter 中可以完成其他生命周期操作；如果它启动的操作在 setter 返回时仍未完成，本次进入返回的 ETask 会在消费时抛出冲突异常，已经写入的参数不回滚。

相关参数较多时，推荐组成一个参数结构体，并让 Controller 实现已有的 `ITParams<TArgs>`：

```csharp
var args = new BattleEnterArgs(levelId, mode);
await BattleController.Instance.EnterAsync(args);
// 也可以使用管理器的强类型入口：
await F.ControllerManager.EnterAsync<BattleController, BattleEnterArgs>(args);
```

接口成员可自行实现，或按包内 Roslyn 生成器约定生成。顶层 partial 类型可声明为 `public`、`internal` 或省略访问修饰符，生成部分沿用原类型的访问级别；`internal` 类型可以使用程序集内部的参数类型。实例和管理器的有参入口都要求 Controller 实现与参数数量、类型和顺序匹配的 `ITParams<T1...>`，不匹配时在编译期报错。

实例的无参及有参入口都是 `IControllerExtensions.EnterAsync` 扩展方法，适用于已有的 `IController` 对象，不要求无参构造函数；有参入口仍要求对象的静态类型实现对应 `ITParams`，通常由编译器推断 Controller 和参数类型。无参进入及退出扩展可以直接用于 `IController` 类型变量；Controller<T> 的 OnExitEvent 由其退出生命周期发送。

旧代码如果显式写了 `controller.EnterAsync<TArgs>(args)`，需要改成 `controller.EnterAsync(args)`，或完整指定类型 `controller.EnterAsync<BattleController, BattleEnterArgs>(args)`。在实现对应参数接口的具体 Controller 内部调用时需要写 `this.EnterAsync(args)`。无法从参数推断目标类型时（例如传入 `null` 或派生类型而接口使用基类型），应转换为接口声明的参数类型，或完整指定泛型类型。由旧版框架编译的程序集也需要重新编译。

已经进入的实例再次 `EnterAsync` 时应用最新参数，重新执行 Enter 和 AfterEnter，并将原实例移到栈顶；不先 Exit，不重复添加栈项，也不重复绑定监听。退出后再次进入才会重新绑定监听。无参刷新同样会执行默认参数设置和进入阶段。

## 生命周期与组件

管理器通过泛型入口首次创建实例时调用 IController.OnCreate；直接传入的现有对象不由管理器创建，也不会补发 OnCreate。Controller<T> 的 OnCreate 会发现 IControllerComponent，先为全部组件注册 owner，再执行业务 OnCreate 和组件 OnCreate。因此直接传入的 Controller<T> 不会自动执行组件发现或创建回调。OnCreate 发生在本轮进入参数绑定之前，不应依赖某次进入参数。

每次进入按以下顺序执行。管理器只调用 IController 的进入接口；使用基类时，进入接口内部由基类按业务 Controller 在前、组件在后的顺序转发：

1. 检查已有操作，设置本轮参数。
2. 进入核心阶段后检查并占用操作标记，入栈或将原实例移到栈顶，更新激活状态。
3. 调用 IController.OnEnterAsync；基类在此处按需执行内部 OnAddListeners，再执行 OnEnterAsync 及组件进入。
4. 基类继续执行 OnAfterEnterAsync 及组件 AfterEnter。
5. 基类在 IController.OnEnterAsync 末尾发送 OnEnterEvent。
6. 进入接口返回后，由管理器释放本次操作标记并完成 EnterAsync。

Controller 和 ControllerComponent 不再提供预进入回调；需要在业务进入前完成的操作，应在调用 EnterAsync 前编排，或按所需顺序放入业务自身的 OnEnterAsync。

IController 不声明 OnAfterEnterAsync、OnEntered 或 OnExited。protected OnEnterAsync、OnAfterEnterAsync 和 OnExitAsync 是 Controller<T> 的业务扩展点；基类在 IController 生命周期内编排这些回调和事件，管理器不调度 AfterEnter，也不维护事件时机或通知逻辑。

原先重写 Controller<T> 或 ControllerComponent 的同步 OnEnter、OnAfterEnter 或 OnExit 时，应将逻辑迁移到对应异步回调；不需要异步等待时返回 `ETask.CompletedTask`。

保持提前入栈语义：进入回调中 IsEnter 已为 true；异步 Enter 尚未结束时，已经入栈的实例也可以接收帧更新。默认只有栈顶激活，只有实际变化的旧、新栈顶收到激活通知。

激活变化时先通知旧栈顶停用，再通知新栈顶激活。激活回调仍处于本次管理器操作中，不能在其中发起其他进入或退出操作。Controller<T> 自己保护组件帧分发和激活通知。

退出时先占用退出操作并移栈，停止该轮帧分发、更新栈顶激活，再调用 IController.OnExitAsync。Controller<T> 在该接口实现内先按需执行内部 OnRemoveListeners，再执行 OnExitAsync 及组件退出，最后发送 OnExitEvent。所有入口都执行相同的 Controller 退出生命周期；未进入实例的重复退出不会发送事件。监听绑定状态由基类维护：刷新进入不重复绑定，退出后再次进入才重新绑定；IController 和管理器均不暴露或调度 OnAddListeners / OnRemoveListeners。自定义 IController 自行选择自己的监听方式。

OnEnterEvent 和 OnExitEvent 分别在进入或退出操作尚未释放时触发，事件回调中发起其他进入或退出会因操作冲突失败。进入入口发现已有操作时同步抛出 `InvalidOperationException`；单个退出通过返回的 ETask 传播冲突异常。ExitAllAsync 遇到已有操作时只尝试记录警告并继续执行，具体行为见下方批量退出说明。需要连续操作时，在外层 await Instance.EnterAsync() 或 await Instance.ExitAsync() 完成后顺序发起下一次操作。

## 重复调用与异常

| 当前情况 | 行为 |
| --- | --- |
| 管理器空闲 | 可创建、进入或退出 Controller；已进入时再次进入会刷新 |
| 管理器正在执行一次进入或退出 | 新的进入入口同步抛出 `InvalidOperationException`；单个退出的冲突异常在消费返回的 ETask 时抛出 |
| 在已有进入或退出操作期间调用 `ExitAllAsync()` | 尝试记录警告后继续逐个退出；若栈不为空，可能重复遇到冲突并阻塞，见下文 |

操作保护覆盖整个管理器，而不是某一个 Controller。即使进入或退出请求针对不同实例、尚未创建的类型或已经退出的实例，也会失败；不自动排队或共享等待任务。实例获取、创建、只读查询和帧分发不受该保护阻止。

参数设置和生命周期回调的异常处理不同。管理器在进入或退出流程结束时释放操作标记，不自动补偿 Exit，也不设置 Faulted 来禁止后续调用：

- 创建实例或执行 OnCreate 失败：异常向调用方传播，管理器移除该次创建的字典条目。
- 参数 setter 失败：异常同步向调用方传播；本次进入尚未改变栈，setter 已写入的值不回滚。
- 入栈后的激活、Enter 或 AfterEnter 失败：后续进入阶段中断，管理器记录异常并保留已提交的栈关系；日志记录正常返回时，EnterAsync 仍返回 Controller。
- 退出清理失败：后续退出阶段中断，实例已经移栈；管理器记录异常，日志记录正常返回时 ExitAsync 正常完成。

IsEnter 表示管理器中的入栈状态，不代表全部业务回调成功。业务负责处理自身回调失败后未完成的资源清理；管理器不会据此推断业务资源是否已释放。

OnEnterEvent 或 OnExitEvent 回调抛错时，异常也由对应进入或退出流程捕获并记录，已提交的入栈或出栈结果不回滚；此前对应生命周期阶段失败则不发送事件。日志记录正常返回时，调用方不能仅凭 EnterAsync 或 ExitAsync 成功完成判断业务回调全部成功。ExitAsync 结束本轮业务但不移除实例缓存；业务没有公开销毁接口，不依赖内部清理方式。

管理器内部的同步 Destroy 直接将目标移出进入栈、更新激活状态并调用 OnDestroy，不执行 OnExitAsync、OnRemoveListeners 或 OnExitEvent。需要这些退出清理时，应先等待 ExitAsync 完成，再销毁；内部 Destroy 不检查或修改操作标记。

## 批量退出与帧分发

ExitAllAsync 反复取当前栈顶并调用 ExitAsync，直到进入栈为空；它没有为整个批次单独占用操作标记，每个 ExitAsync 分别检查和维护该标记。退出回调执行期间，其他进入或退出请求仍会遇到操作冲突。

单个退出的生命周期或 OnExitEvent 抛错时，ExitAsync 记录异常后完成；ExitAllAsync 随后继续退出其他实例。若 ExitAsync 返回的 ETask 本身抛错，ExitAllAsync 也会捕获并记录；日志记录正常返回时继续循环，而不是向调用方返回该异常。

调用 ExitAllAsync 时如果已有进入或退出尚未完成，当前实现只尝试记录警告，不会等待该操作。此时若栈不为空，ExitAsync 会持续返回冲突异常，循环可能在主线程反复记录异常而无法推进；尤其当原操作依赖 Unity 主线程继续执行时，可能造成卡住。调用前应先等待已有进入或退出操作完成。

栈变化时标记帧快照待刷新。下次 OnUpdate 捕获当前实例，OnLateUpdate 使用同一快照；管理器对快照中的每个有效实例直接分发回调。帧回调中退出或刷新进入的实例会从当前快照失效；新进入或刷新进入的实例从下一帧参与管理器更新。Controller<T> 在业务帧回调后仍会检查 UpdateEnabled；若同步刷新后该值仍为 true，本次回调中剩余组件会继续更新。

`IController` 不声明 UpdateEnabled。Controller<T> 自己通过受保护的 `UpdateEnabled` 判断是否执行自身和组件的帧回调，默认只更新已进入且激活的实例，子类可以重写；自定义 IController 自行决定如何处理回调。单个实例的帧回调抛错时，管理器记录异常并继续分发后续实例。

需要先退出其他 Controller 再进入时，由业务显式编排：

```csharp
await F.ControllerManager.ExitAllAsync();
await NextController.Instance.EnterAsync();
```

这不是事务切换：旧 Controller 已退出后，新 Controller 进入失败不会自动恢复旧栈。ExitAllAsync 正常完成也不代表所有退出回调都成功，相关异常需要查看日志。原来的 ExitOtherBeforeEnter 不再放在薄基类中。

源码：[IControllerManager.cs](../../EasyFramework/Runtime/Manager/ControllerManager/IControllerManager.cs)、[ControllerManager.cs](../../EasyFramework/Runtime/Manager/ControllerManager/ControllerManager.cs)、[IController.cs](../../EasyFramework/Runtime/Manager/ControllerManager/IController.cs)、[Controller.cs](../../EasyFramework/Runtime/Manager/ControllerManager/Controller.cs)、[IControllerExtensions.cs](../../EasyFramework/Runtime/Manager/ControllerManager/IControllerExtensions.cs)、[ControllerComponent.cs](../../EasyFramework/Runtime/Manager/ControllerManager/ControllerComponent.cs)。
