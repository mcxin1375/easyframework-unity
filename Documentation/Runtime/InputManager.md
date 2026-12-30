# F.InputManager

通过 `F.InputManager.OnInputEvent` 订阅鼠标按钮和触摸事件。业务程序集只需引用 `EasyFramework`。输入实现取决于 Player Settings 的 `Active Input Handling`，切换后按 Unity 提示重启编辑器。

| Active Input Handling | 采集方式 | 框架默认 UIRoot |
| --- | --- | --- |
| Input Manager (Old) | UnityEngine.Input | StandaloneInputModule |
| Both | 只用 UnityEngine.Input，避免重复派发 | StandaloneInputModule |
| Input System Package (New) | 安装 com.unity.inputsystem 后自动编译 EasyFramework.InputSystem | InputSystemUIInputModule |

旧版项目不需要安装 Input System。仅安装包不会切换框架输入实现。新版使用独立程序集注册，缺少适配实现时停止采集并提示检查配置。有关自定义 UI Root 和 Action 的处理见 [WindowManager](WindowManager.md#ui-输入模块)。

## 订阅与释放

```csharp
using EasyFramework;
using UnityEngine;

sealed class InputExample : MonoBehaviour
{
    private void OnEnable() => F.InputManager.OnInputEvent += OnInput;
    private void OnDisable() => F.InputManager.OnInputEvent -= OnInput;

    private void OnInput(EInputType type, int pointerId, Vector2 position)
    {
        if (type == EInputType.Down)
            Debug.Log($"指针 {pointerId} 按下，位置 {position}");
    }
}
```

在 Unity 主线程订阅。首次订阅时启动采集并注册帧循环，最后一次解绑时停止采集，丢弃待派发事件。只读取 `F.InputManager` 不会开启采集。Profiler 性能面板和显示中的错误面板也属于订阅者。

## 事件约定

- `Down` 表示按下，`Hover` 表示按住或拖动，`Up` 表示结束或取消。鼠标悬空移动不派发 Hover。
- 鼠标左、右、中键分别使用 1001、1002、1003。触摸优先，通过触摸模拟的鼠标不会再派发一份点击。
- 旧版触摸沿用 `fingerId + 1`。新版按触屏设备和原始 touchId 为同时接触的触点分配 1～1000 的 ID。一次接触期间 ID 稳定，结束后可复用。业务不要用触摸列表下标或依赖跨平台固定 ID。
- 坐标是以屏幕左下角为原点的像素位置。事件在框架 Update 内派发。
- 新版使用 EnhancedTouch，框架只释放自己取得的启用引用。按键变化和触摸状态在 Dynamic、Fixed 或 Manual 输入更新中采集，按顺序交给框架。使用 Manual 时仍由项目调用 `InputSystem.Update()`，框架不会改变项目更新模式。

源码见 [IInputManager](../../EasyFramework/Runtime/Manager/InputManager/IInputManager.cs)、[InputManager](../../EasyFramework/Runtime/Manager/InputManager/InputManager.cs)、[旧版采集](../../EasyFramework/Runtime/Manager/InputManager/LegacyInputProvider.cs) 和 [新版采集](../../EasyFramework.InputSystem/Runtime/InputSystemProvider.cs)。
