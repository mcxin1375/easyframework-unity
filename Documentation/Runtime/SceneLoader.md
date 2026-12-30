# F.SceneLoader

`F.SceneLoader` 的类型是 `ISceneLoader`，管理场景加载、卸载、激活和状态查询。

| API | 说明 |
| --- | --- |
| `CurrentActiveScene` | 当前活动场景名称 |
| `LoadScene` / `LoadSceneAsync` | 加载场景，可指定 `LoadSceneMode` 和是否自动激活 |
| `UnloadSceneAsync` / `UnloadAllSceneAsync` | 卸载一个或全部已登记场景 |
| `GetLoadProgress` / `GetUnloadProgress` | 查询加载或卸载进度 |
| `IsLoaded` / `IsLoading` / `IsUnloading` | 查询场景状态 |
| `GetScene` | 获取 Unity `Scene` |
| `SetActive` | 设置活动场景 |
| `FindActiveSceneRootObj` | 在当前活动场景查找根对象 |
| `FindSceneRootObj` | 在指定场景查找根对象 |

```csharp
using UnityEngine.SceneManagement;

await F.SceneLoader.LoadSceneAsync("Main", LoadSceneMode.Additive, true);
F.SceneLoader.SetActive("Main");
```

场景名必须与资源和 Unity 场景配置一致。默认模式为 `Single`。业务组件 `SceneResLoader` 默认采用 `Additive`。`activateOnLoad` 表示加载后切换活动场景，不控制原生操作的加载暂停。卸载场景后不要继续使用该场景中的对象引用。

`LoadSceneAsync` 在等待资源时已进入 Loading，同名并发加载共享一次结果。资源缺失时，任务抛出包含场景名的异常，恢复为未加载状态并清除业务组件的登记。等待中的卸载会先等此次加载结束，加载失败时无需再次卸载。上层 `SceneLoading` 的完成仅表示没有仍在进行的加载，调用方需等待对应的 `LoadSceneAsync` 来判断成功或处理异常。

使用 Single 切换时由 Unity 替换旧场景，无需预先卸载唯一活动场景。新场景加载失败时保留旧场景登记。显式卸载在成功后释放资源持有并移除登记，卸载失败会抛出异常，调用方可以稍后重试。

源码：[ISceneLoader.cs](../../EasyFramework/Runtime/Manager/SceneLoader/ISceneLoader.cs)。
