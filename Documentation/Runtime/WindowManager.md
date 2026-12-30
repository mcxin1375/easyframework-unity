# F.WindowManager

`F.WindowManager` 的类型是 `IWindowManager`，负责 UI Root、UI Layer 和窗口实例的创建、打开、关闭、刷新与销毁。业务代码通过 `F.WindowManager` 访问它，不直接依赖内部的 `WindowManager` 实现类。窗口管理逻辑集中在 WindowManager，通过 IFrameworkTick 注册到 FBehaviour 的帧循环，不再添加独立的 UIWindowBehaviour 组件。

## 前置条件

调用窗口 API 前，必须先等待框架初始化完成：

```csharp
await F.InitializeAsync();
await F.WindowManager.OpenAsync<HelloWorldWindow1>();
```

UI Root、各个 `UILayer` 和窗口资源也必须已经配置。`UILayer` 当前包含 `HUD`、`Popup`、`Notice`、`Higher`、`Loading` 和组合值 `All`。

## UI 输入模块

Old 和 Both 沿用默认的 StandaloneInputModule。仅启用新版输入时，[Input System 适配程序集](../../EasyFramework.InputSystem/Runtime/InputSystemInstaller.cs) 会在 UI Root 初始化时停用标准 StandaloneInputModule，并复用或添加 InputSystemUIInputModule。已启用的自定义模块和已有 Actions 会保留。自定义 UI Root 应自行配置一个兼容的输入模块，场景中其他 EventSystem 仍会在 UI Root 创建时停用。

## URP 摄像机

安装 Universal RP 后，Unity 自动编译 `EasyFramework.URP`。当当前渲染管线为 URP、UI 渲染模式为 `UICamera` 时，创建 UI Root 会将 UI 摄像机设为 Overlay，并加入 `Camera.main` 的堆栈；无需手动设置编译符号或在业务程序集引用 `EasyFramework.URP`。主摄像机需要在 UI Root 创建前存在，使用 `MainCamera` 标签，并配置为支持摄像机堆栈的 Base Camera。该配置只在创建时执行，运行时更换主摄像机时需自行维护堆栈。`Overlay` 模式或当前使用非 URP 管线时不会配置摄像机堆栈。

运行时更换主相机时，由业务将 UI Overlay 相机加入新主相机的相机栈。框架在 UI Root 创建时配置一次，不逐帧查找 Camera.main。

默认 UI Root 的 URP 附加摄像机数据由集成程序集在运行时添加，关闭阴影并使用 UI 摄像机的剔除遮罩作为 Volume 遮罩。自定义 UI Root 如果已经配置了附加摄像机数据，会保留已有配置并设置为 Overlay。程序集通过 `AssemblyInfo.cs` 中的 `AlwaysLinkAssembly` 保留自动注册入口。

## 窗口配置

窗口类型可用 `WindowConfigAttribute` 的命名字段分别配置层级和前置窗口：`[WindowConfig(Layer = UILayer.Popup)]`。配置按窗口类型缓存；未标注时创建默认配置对象，默认层为 `HUD`、`OpenBeforeType` 为空、`DestroyTime` 为 60 秒。需要让窗口排在同层指定窗口之前时，设置 `OpenBeforeType`，例如 `[WindowConfig(OpenBeforeType = typeof(LoginWindow))]`；两个字段也可以同时设置，例如 `[WindowConfig(Layer = UILayer.Popup, OpenBeforeType = typeof(LoginWindow))]`。业务通过 `IWindow.UILayer` 获取窗口层级。

## 管理器属性

| API | 说明 |
| --- | --- |
| `UIRoot` | 当前 UI 根节点 |
| `EventSystem` | 当前 Unity UI 事件系统 |
| `Resolution` | UI 分辨率，可读写 |
| `EventSystemEnabled` | UI 事件系统开关，可读写 |

## 窗口预加载

底层 `IWindow.PreLoadAsync(UILayerBehaviour)` 负责提前创建和初始化窗口对象：执行窗口与组件的 `OnWindowLoaded`，不执行 `OnAddListeners`、`OnOpen` 和 `OnRefresh`。首次加载后对象处于隐藏状态，之后调用 `IWindow.Open` 会复用该对象并执行打开流程。对已加载窗口再次预加载不会重新创建对象，也不会改变其打开或显示状态。

业务仍通过 `F.WindowManager.OpenAsync` 打开窗口；管理器先登记窗口层并调用 `IWindow.PreLoadAsync`，加载成功后才设置打开参数，随即调用 `IWindow.Open`。管理器没有单独的预加载入口。如果自行创建并管理 `IWindow`，可以在调用 `Create` 后直接预加载，但该实例不会自动注册到管理器，也不会被 `F.WindowManager.Open<T>()` 复用；调用方需要自行完成打开、关闭和销毁。

预加载接口不设置 `ITParams` 参数，异步打开时的 `OnWindowLoaded` 不能依赖本次打开参数；同步打开在调用 `IWindow.Open` 前设置参数，首次加载发生在该调用内部，因此同步 `OnWindowLoaded` 可以看到本次参数。预加载过程中再次打开同类型窗口会被拒绝，不会修改参数。通过管理器异步打开时，加载失败会记录异常、清理实例并返回 null，可再次尝试。

如果 prefab 根对象默认激活，Unity 实例化时仍可能执行原生 `Awake` / `OnEnable`。框架会在 `OnWindowLoaded` 前隐藏预加载对象，并在打开时重新激活。

## 打开窗口

| API | 说明 |
| --- | --- |
| `Open<T>()` | 按窗口配置层同步创建并打开窗口；未配置时使用 `HUD` |
| `Open<T, T1>(value1)` | 按窗口配置层带一个参数打开窗口，窗口实现 `ITParams<T1>` |
| `Open<T, T1, T2>(value1, value2)` | 按窗口配置层带两个参数打开窗口，窗口实现 `ITParams<T1, T2>` |
| `Open<T, T1, T2, T3>(value1, value2, value3)` | 按窗口配置层带三个参数打开窗口，窗口实现 `ITParams<T1, T2, T3>` |
| `Open(Type, object[])` | 按窗口配置层和运行时类型、参数打开窗口 |
| `OpenAsync<T>()` | 按窗口配置层异步创建并打开窗口，返回 `ETask<T>` |
| `OpenAsync<T, T1..T3>(...)` | 按窗口配置层异步带参打开窗口 |
| `OpenAsync(Type, object[])` | 按窗口配置层异步按运行时类型打开窗口 |

泛型窗口需要满足 `class, IWindow, new()`。优先使用泛型 API，这样窗口类型和参数约束可以在编译期检查。`Open` 和 `OpenAsync` 的泛型参数按值传递；原调用处如果显式使用 `in`，应移除该标记并重新编译。
`IWindowManager` 不接受单次打开的层参数；新代码应让窗口通过 `WindowConfigAttribute` 声明层级。

窗口入口在 Unity 主线程调用。窗口对象在首次预加载或打开时创建，`IWindow.Create()` 是管理器创建窗口实例时的入口。`IWindow.PreLoadAsync(UILayerBehaviour)` 只负责加载和初始化，`IWindow.Open(UILayerBehaviour)` 负责打开；管理器的 `OpenAsync` 会依次执行这两步。异步加载由 IsLoading 标记保护，加载结束或抛错都会在 finally 中复位；加载中直接调用 IWindow.Open / PreLoadAsync 会抛出 InvalidOperationException，已加载对象仍可复用。管理器在修改层登记前检查 IsLoading，重叠请求记录错误并返回 null，保留首个请求及其登记。参数 setter 或打开过程抛错会记录异常、清理对应实例并返回 null；资源对象为 null 也视为加载或打开失败，后续请求可以重新创建。

强类型和非泛型参数均通过 [`TParamsObject`](TParams.md) 保存至实际打开时，完成、失败或拒绝后归还参数对象。结构体参数保存调用时的值，引用类型保存对象引用。运行时类型重载保留调用方传入的 `object[]` 引用，异步加载期间对数组内容的修改会在打开时体现；`null` 仍传给 `ITParams.SetParams(object[])`，无参泛型重载则在打开前调用 `SetParamsDefault`。`Open` 和 `OpenAsync` 在管理器内部统一记录窗口类型与层级日志，每次调用记录一次。

Window 的 Alive 初始为 true，Close 后仍为 true，Destroy 入口将其置为 false；Create 不会重新激活已销毁的实例。IWindow.Open / PreLoadAsync 在入口检查 Alive，为 false 时抛出包含窗口类型的 InvalidOperationException。通过管理器调用时，由管理器捕获并记录异常、返回 null；直接调用 IWindow 时由调用方处理异常。


## 等待窗口返回值

给顶层非泛型 partial 窗口声明 `IWindowAwaiter<T>`，随包生成器会为每个实例提供独立的 `ETask<T>`。窗口打开成功后再开始等待。同一实例一次只能有一个未完成的等待，重复等待会抛出 `InvalidOperationException`。不同实例即使结果类型相同也可以分别等待。

```csharp
public partial class ConfirmWindow : Window, IWindowAwaiter<bool>
{
    public void Confirm()
    {
        TrySetResult(true);
        Close();
    }
}
```

在业务异步方法中处理结果。

```csharp
var dialog = await F.WindowManager.OpenAsync<ConfirmWindow>();
if (dialog == null) return;
try
{
    if (await dialog.WaitResultAsync()) FDebug.Log("已确认");
}
catch (System.OperationCanceledException)
{
    // 窗口在提交结果前已关闭。
}
```

`TrySetResult` 只完成当前等待，无等待时返回 false。`Window` 关闭或销毁时自动取消尚未提交的结果。自定义 `IWindow` 的实现需要在关闭和销毁时调用 `IWindowAwaiter.CancelWait()`。旧版直接调用 `WindowAwaiter<T>` 静态方法的代码应改为调用窗口实例的方法。同步更新生成器 DLL 与运行时，避免使用旧生成代码。

## 关闭与销毁

| API | 说明 |
| --- | --- |
| `Close(IWindow)` / `Close<T>()` | 关闭指定窗口；窗口对象通常保留以便再次打开 |
| `CloseLayer(UILayer)` | 关闭指定层的窗口 |
| `CloseAll()` | 关闭全部窗口 |
| `Destroy(IWindow)` / `Destroy<T>()` | 销毁窗口实例及其 GameObject |

`Close` 和 `Destroy` 语义不同：需要暂时隐藏时关闭，需要释放实例时销毁。关闭会移除层映射及层列表登记，类型缓存仍保留实例供重新打开。WindowManager 在需要刷新时，从类型缓存建立打开窗口的 `_updateList` 和已关闭窗口的 `_closedList`；更新时跳过已经移除层映射或仍在加载的实例，关闭缓存的 `KeepAlive` 为 `false` 时经管理器销毁。关闭后自动回收时间由 `[WindowConfig(DestroyTime = 30)]` 设置，单位为秒，默认 60 秒；设为 0 时不自动回收。倒计时从窗口关闭时开始，达到时间后由 WindowManager 的更新回收窗口。

如果在 `OpenAsync` 预加载期间调用 `Close`、`CloseLayer` 或 `CloseAll`，管理器立即撤销层登记。预加载结束后释放未打开的实例，不应用参数、不执行 `OnOpen`，原请求返回 null。等待原请求结束后可重新打开。

管理器销毁前先验证类型缓存仍指向传入实例，再删除该缓存并移除层关系；旧关闭缓存不能删除同类型的新实例。Window.Destroy 先同步调用 Close，再执行窗口 OnDestroy、组件 OnDestroy 和原生对象销毁。窗口快照按需在后续 Update 刷新，本帧已无层映射的实例停止更新，回调中新开的实例从下一次快照刷新参与 Update。

窗口销毁后不能继续使用原实例；经管理器销毁后，再次通过管理器 Open 得到新实例。管理器拒绝不属于当前类型缓存的旧实例。Window.Destroy 通过 Alive 防止重复及递归执行，销毁后的 SetActive、Refresh、RefreshOrder 和 Update 直接返回。直接调用 IWindow.Destroy 不会主动撤销管理器登记；下次通过管理器打开命中该旧实例时，打开失败并清除旧缓存，返回 null。创建中调用管理器的 Destroy 会立即移除窗口。底层加载可继续，迟到的原生对象会被销毁，本次 OpenAsync 返回 null。

Destroy 用一层 try/catch 包住 Close、窗口 OnDestroy 和组件 OnDestroy。普通生命周期回调抛错后，记录原异常并停止后续业务回调，随后仍清空组件列表、销毁 GameObject 并清空 WindowObject。Alive 在回调前已经置为 false，重复 Destroy 不重试业务清理。

默认 Window 的同步和异步加载都会把自身作为 IResRequest 传入。Destroy 不主动调用资源卸载。窗口作为 IResRequest 的 Alive=false 后，不再以活跃持有者身份阻止资源回收；AssetBundleLoader 在缓存期限到期且没有其他活跃持有者时，通过后续 Tick 回收请求。关闭窗口时 Alive 仍为 true，继续保留资源供重新打开使用。

窗口帧更新由 FBehaviour 驱动，禁用 UI Root 不会停止管理器的更新和超时检查。窗口更新异常在管理器的帧入口统一记录，避免跳过宿主中后续模块；运行时层级和窗口调试信息显示在 UI Root 的 Inspector。

## 查询与刷新

| API | 说明 |
| --- | --- |
| `IsOpen<T>()` | 查询窗口是否打开 |
| `GetWindow<T>()` / `GetWindow(Type)` | 获取已创建窗口，不负责打开 |
| `GetTopWindow(UILayer)` | 获取指定层顶部窗口 |
| `GetWindows(UILayer)` | 获取指定层全部窗口 |
| `GetLayerData(UILayer)` | 获取层行为数据 |
| `GetCamera(UILayer)` / `GetCanvas(UILayer)` | 获取层对应的 Camera 或 Canvas |
| `RefreshAllWindow()` | 刷新全部窗口及其组件 |

IsOpen 查询管理器中的层登记，因此打开已登记但仍在加载时也可能为 true；需要使用原生对象时必须等待 OpenAsync 完成。GetWindows / GetTopWindow 同样依据层列表返回实例。RefreshAllWindow 使用当前更新快照，跳过已移除或加载中的窗口。刷新某个窗口出错时记录异常，继续刷新其他窗口。关闭触发的刷新异常不会销毁正在关闭的窗口。

每层由 WindowLayerInfo 保存顺序。普通 Add / Remove 只修改列表；只有正在排序时发生变更才立即嵌套重排，旧循环在当前窗口回调返回后检测 UID 并退出，finally 复位标记。打开配置了 `OpenBeforeType` 的窗口时，如果目标窗口已在同层列表中则插入到目标之前，否则按普通窗口追加。打开操作结束后管理器刷新该层排序；窗口及组件回调逐次读取 Canvas.sortingOrder。移除窗口后允许排序值留空，只要求剩余窗口相对顺序正确，不为压紧数值额外重排。

## 定义窗口

### 基础窗口

继承 `Window`，重写生命周期回调：

```csharp
using EasyFramework;
using UnityEngine;

[WindowConfig(Layer = UILayer.Popup)]
public class HelloWorldWindow1 : Window
{
    protected override void OnOpen()
    {
        FDebug.Log("HelloWorldWindow - Open");
    }

    protected override void OnClose()
    {
        FDebug.Log("HelloWorldWindow - Close");
    }

    protected override GameObject CreateWindowObject(Transform parent)
    {
        return base.CreateWindowObject(parent);
    }

    protected override ETask<GameObject> CreateWindowObjectAsync(Transform parent)
    {
        return base.CreateWindowObjectAsync(parent);
    }
}
```

`Window` 默认通过 `F.ResLoader` 加载资源对象，资源名必须与窗口类型名一致；上例中资源名为 `HelloWorldWindow1`。同步创建使用 `F.ResLoader.CreateObj(Type.Name, parent)`，异步创建使用 `F.ResLoader.CreateObjAsync(Type.Name, parent, this)`。如果默认规则满足需求，可以像上例一样直接调用基类实现；需要自定义资源来源时再重写这两个方法。

窗口对象创建后先为组件 Register 注册 owner，再执行窗口与组件的 OnWindowLoaded；打开时注册监听器、执行 OnOpen 和刷新，关闭后重新打开不会重复 OnWindowLoaded，但会重新注册监听器。关闭时移除监听器、执行 OnClose 并隐藏 GameObject。加载、打开阶段的回调抛错会中止本次操作并由管理器清理；排序回调异常由 WindowLayerInfo 记录。

### 自动绑定 UI

实现 `IWindowUI<TUI>` 后，窗口会把 UI 对象中同名字段绑定到 `TUI`：

```csharp
using EasyFramework;
using UnityEngine.UI;

public class HelloWorldWindow2UI : WindowComponent
{
    public Image TestImg;
    public Text TestText;
}

public partial class HelloWorldWindow2 : Window, IWindowUI<HelloWorldWindow2UI>
{
    protected override void OnOpen()
    {
        FDebug.Log(UI.TestText.text);
    }
}
```

此片段依赖包内 Roslyn 生成器，为 partial 窗口生成 UI 属性与 InitializeUI。顶层窗口类可以声明为 `public`、`internal` 或省略访问修饰符；生成的部分不指定访问级别，由窗口原声明决定。`internal` 窗口可以使用程序集内部的 UI 类型；`public` 窗口仍需遵守 C# 的类型可访问性规则。TUI 必须实现 IWindowComponent 并有公开无参构造函数，因此这里继承 WindowComponent。字段名必须与 UI 对象绑定名称和生成约定一致；绑定失败时不要假设 UI 成员已可用。无需生成器的完整窗口见 [基础示例](../Examples.md)。

### 带参数窗口

通过 ITParams 接收参数。下面的 partial 类型依赖包内 Roslyn 生成器生成 T1、T2、SetParams 等接口成员；生成部分的访问级别同样由原类型声明决定，`internal` 类型可以使用程序集内部的参数类型。如果不使用生成器，需要显式实现这些成员：

```csharp
using EasyFramework;

public struct HelloWorldWindow3Params
{
    public int Value1;
}

public partial class HelloWorldWindow3 : Window, ITParams<HelloWorldWindow3Params, string>
{
    protected override void OnOpen()
    {
        FDebug.Log(T1.Value1);
        FDebug.Log(T2);
    }
}
```

打开时参数顺序必须与 `ITParams<T1, T2>` 的类型顺序一致：

```csharp
await F.WindowManager.OpenAsync<HelloWorldWindow3,
    HelloWorldWindow3Params, string>(
    new HelloWorldWindow3Params { Value1 = 1 },
    "123");
```

### 指定资源路径

继承 `WindowResources` 时，默认资源路径为 `Resources/{Type.Name}`。资源位于其他路径时，重写 `ResourcePath` 指定相对于 `Resources` 的路径：

```csharp
using EasyFramework;

public class HelloWorldResourcesWindow : WindowResources
{
    protected override string ResourcePath => "Windows/HelloWorldResourcesWindow";
}
```

资源路径必须与项目资源布局一致。该用法适用于窗口类型名与资源名不一致的情况。

## 列表与页签

- UGUI 滚动列表的数据、布局参数或尺寸策略变化后调用 `Refresh()`。视口尺寸变化自动触发重排。普通滚动复用已有布局，`Refresh(false)` 只回收离开视野的项并绑定新进入视野的项。自定义动态尺寸与位置使用 `UIScrollRectBehaviour.GetItemSizeDelegate` 和 `GetItemPositionDelegate`。已移除 `UIScrollRectList` 中未被使用的同名委托和 `OnItemPress`，点击继续使用 `OnItemButtonAction`。回收列表项时主动解除计时器。
- UI Toolkit 的 `UIToolkitTabEx` 以直接子元素数量作为容量。数据超过容量会在修改前抛出 `ArgumentException`。缩短数据时保留有效选择，原下标失效时改选首项。没有数据时 `SelectIndex` 为 -1，不触发选择回调。

## 项目示例

业务异步方法中的调用方式如下（先在启动流程等待 F.InitializeAsync）：

```csharp
public static async ETask Test()
{
    await F.WindowManager.OpenAsync<HelloWorldWindow1>();
    await F.WindowManager.OpenAsync<HelloWorldWindow3,
        HelloWorldWindow3Params, string>(
        new HelloWorldWindow3Params(),
        "123");
}
```

业务层应等待 OpenAsync 完成后再访问窗口对象。完整的可导入窗口、加载中销毁与关闭清理示例见 [基础示例](../Examples.md)。

## 源码

- [IWindowManager.cs](../../EasyFramework/Runtime/Manager/WindowManager/IWindowManager.cs)
- [IWindow.cs](../../EasyFramework/Runtime/Manager/WindowManager/IWindow.cs)
- [Window.cs](../../EasyFramework/Runtime/Manager/WindowManager/Window.cs)
- [WindowLayerInfo.cs](../../EasyFramework/Runtime/Manager/WindowManager/WindowLayerInfo.cs)
- [WindowResources.cs](../../EasyFramework/Runtime/Manager/WindowManager/WindowResources.cs)
- [URPUIRoot.cs](../../EasyFramework.URP/Runtime/URPUIRoot.cs)
- [URP AssemblyInfo.cs](../../EasyFramework.URP/Runtime/AssemblyInfo.cs)
