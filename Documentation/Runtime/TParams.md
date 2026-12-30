# TParamsObject

`TParamsObject` 临时保存参数，可以在租用时绑定 `ITParams` 目标，再在后续时机应用参数。它使用 `ObjectPool<T>.Shared`，不依赖 Scene 或其他业务模块；租用时不会调用目标对象的参数 setter。

```csharp
using EasyFramework;

static void Apply<T>(ITParams<T> target, in T value)
{
    var parameters = TParamsObject<T>.Rent(in value, target);
    try
    {
        ITParamsObject requestParameters = parameters;
        requestParameters.ApplyTo();
    }
    finally
    {
        parameters.Return();
    }
}
```

支持 `TParamsObject<T1>`、`TParamsObject<T1, T2>` 和 `TParamsObject<T1, T2, T3>`，其 `Rent` 按顺序接收对应数量的 `in` 参数，最后一个可选参数 `target` 接收与参数类型和顺序完全匹配的 `ITParams<T...>`。目标会被缓存，供无参 `ApplyTo()` 使用；未传入目标或目标为 `null` 时，`ApplyTo()` 不执行任何操作。

非泛型版本提供两种入口：`TParamsObject.Rent(object[] values, ITParams target = null)` 在应用时调用 `target.SetParams(values)`；`TParamsObject.RentDefault(ITParams target = null)` 在应用时调用 `target.SetParamsDefault()`。前者即使传入 `null` 也调用数组重载，不会转成默认参数。参数数组保留调用方引用，不复制数组或其中的对象。

租用后可以通过 `ITParamsObject` 持有。`TryApplyTo(ITParams target)` 对传入的对象立即尝试设置参数：泛型版本在目标类型匹配时返回 `true`，目标为 `null` 或类型不匹配时返回 `false`；非泛型版本接受任意非空 `ITParams` 目标。它不会改变租用时缓存的目标；目标 setter 自身抛出的异常会继续向调用方传播。

`ApplyTo` 和 `TryApplyTo` 不会自动归还，持有者应在成功、异常或取消时调用一次 `Return`，归还后不再使用该对象。值类型在租用时复制到参数对象，引用类型保存对象引用，不深拷贝。归还时会清除绑定目标及保存的值和引用，包括结构体中的引用。

预热后，在对象池容量足够且目标 setter 不分配的情况下，租用、应用和归还参数对象不会新增闭包分配，泛型版本也不会因结构体参数装箱。非泛型版本接收已有的 `object[]`，调用方将值类型放入数组时仍会装箱；首次创建对象、池容量不足以及目标 setter 的行为也可能产生分配。

## 参数的自动实现

顶层非泛型 `partial class` 直接实现 `ITParams<T...>` 即可生成字段、强类型参数设置和数组入口。生成的 `SetParamsDefault()` 会把字段重置为默认值，避免缓存窗口、场景和流程保留上一次的业务引用。已自行实现 `SetParamsDefault()` 时保留项目逻辑。完全手写的参数接收类继续自行定义重置规则。

```csharp
public partial class ProfileWindow : Window, ITParams<int>, ITParams<int, string>
{
    protected override void OnOpen() => FDebug.Log($"用户 {T1}，分组 {T2}");
}
```

同一类可同时声明多个参数数量。对应位置的类型必须一致，自动生成的较短重载会清空尾部参数。上例先设置 `(42, "A")` 再设置 `(7)`，第二次读取的 `T2` 为 null。动态数组入口会按位置转换，缺少的项取默认值，数组本身不会被复制。

### 保留手写成员

生成器只补齐缺少的重载。手写属性可用表达式体直接引用本类可写的实例字段，生成的其他重载会写入同一字段。也可直接声明类型匹配的 `T1RW` 等字段，由生成器补齐引用属性。

```csharp
public partial class ProfileArgs : ITParams<int>, ITParams<int, string>
{
    private int _id;
    public ref readonly int T1 => ref _id;
    public void SetParams(in int id)
    {
        _id = id;
        T2RW = default;
    }
}
```

上例保留一参设置方法，生成二参设置、数组设置和默认值重置方法。手写设置方法负责清空未使用的参数。已实现的数组设置和默认值方法同样保留。混合生成时，显式接口属性、数组元素、只读字段和复杂 getter 无法作为共享的可写字段，生成器报告 EFGEN001。此时可改用 `public ref readonly int T1 => ref _id;`，或手写整组接收接口。

生成器以完整类型名区分不同命名空间的同名类，并按声明类型合并 partial 文件。需要不同位置类型、不兼容的参数重载或嵌套、泛型声明时，请手写整组接口实现，或改为一个业务参数类型。诊断 EFGEN001 会指出不支持的自动生成组合。

源码：[ITParams.cs](../../EasyFramework/Runtime/Core/TParams/ITParams.cs)、[TParams.cs](../../EasyFramework/Runtime/Core/TParams/TParams.cs)、[ObjectPool.cs](../../EasyFramework/Runtime/Core/ObjectPool/ObjectPool.cs)。
