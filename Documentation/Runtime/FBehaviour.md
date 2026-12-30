# F.Behaviour

`F.Behaviour` 是继承 MonoBehaviour 的生命周期宿主。首次访问时创建名为 `[EasyFramework]` 的 GameObject，通过 DontDestroyOnLoad 跨场景保留。

## 帧循环

宿主通过 `Add(IFrameworkTick)` 和 `Remove(IFrameworkTick)` 管理订阅者。Update 刷新注册列表并调用 OnUpdate，LateUpdate 调用 OnLateUpdate。SceneManager、WindowManager 在创建时注册。InputManager 在首次订阅时注册，最后一次解绑时移除。WindowManager 直接承担窗口更新和超时销毁，不再依赖独立的 UIWindowBehaviour 组件。

```csharp
using EasyFramework;

public sealed class GameTick : IFrameworkTick
{
    public void OnUpdate() { }
    public void OnLateUpdate() { }
    public void OnDestroy() { }
}
```

初始化后调用 `F.Behaviour.Add(tick)`，停止使用时传同一个实例调用 Remove。注册列表在下一次 Update 刷新；不要同时手动驱动已注册对象。ETask 使用自己的 PlayerLoop 驱动。

`FDebug` 的对象重载只在对应级别开启时将消息转成文本。字符串插值会在进入日志方法前求值，热路径中应避免频繁构造日志。

宿主不会逐订阅者捕获异常，模块自行决定回调的异常隔离范围。SceneManager 在逐实例范围记录帧资格求值及 Update / LateUpdate 回调异常，WindowManager 在窗口帧入口统一记录异常；具体范围见 [SceneManager](SceneManager.md)。不要将这些模块和 ETask / Ticker 的异常隔离等同于宿主全部订阅者的隔离。

## 编辑器调试

[RuntimeWindow](../Editor/RuntimeWindow.md) 的 Debug 页和 FBehaviour Inspector 只显示已创建的 SceneManager、SceneLoader 和 SpriteLoader 等信息，不会为绘制面板创建这些模块或 FBehaviour。RuntimeWindow 还包含 AssetBundle 与 AssetBundleLoader 页。编辑模式下打开窗口不会在场景中创建宿主；进入运行模式并由业务初始化对应模块后，窗口显示其当前数据。

## 销毁

宿主销毁时输出 `[EasyFramework] OnDestroy`，并通知当前活动列表中的 IFrameworkTick.OnDestroy。移除订阅不会调用该回调，业务需要自行清理移除对象。

在同一轮 Play 中，宿主销毁后不会自动重建，也不会统一销毁所有单例或 ECS World。不要手动销毁宿主后继续使用框架。启动流程放在业务组件中并等待 F.InitializeAsync()。

源码：[FBehaviour.cs](../../EasyFramework/Runtime/FBehaviour.cs)。

### 编辑器连续运行

关闭 Domain Reload 并保留 Scene Reload 时，编辑器每次进入 Play 会重置框架管理器、事件订阅、旧任务调度和 Unity 对象池，再把 ETask 注册到本轮 PlayerLoop。每轮仍由业务显式初始化。项目本身的静态字段、第三方静态事件和自建 World 由业务管理。此行为不改变 Player 中的退出策略。
