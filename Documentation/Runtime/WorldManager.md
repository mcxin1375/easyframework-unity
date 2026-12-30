# ECS

ECS 是框架的可选功能。框架不会默认创建 ECS World、ECS 界面或 ECS 宿主，也不会自动更新或销毁 World；项目直接创建 `FWorld`，并自行持有、更新和销毁。ECS 不依赖 `F` 或 `F.InitializeAsync()`。

## 使用

```csharp
using EasyFramework;
using UnityEngine;

public struct Position
{
    public float X;
}

public struct Velocity
{
    public float X;
}

public sealed class MovementSystem : FSystem
{
    protected override void OnUpdate()
    {
        float deltaTime = Time.deltaTime;
        foreach (var item in World.EntityManager.Query<Position, Velocity>())
        {
            ref var position = ref item.Component1;
            ref var velocity = ref item.Component2;
            position.X += velocity.X * deltaTime;
        }
    }
}

// 下面的调用由业务自己的生命周期管理。
var world = new FWorld(entityCapacity: 1024);
var entities = world.EntityManager;
entities.ReserveComponents<Position>(1024);
entities.ReserveComponents<Velocity>(1024);
world.CreateSystem<MovementSystem>();

var entity = entities.Create();
entities.AddComponent(entity, new Position { X = 0 });
entities.AddComponent(entity, new Velocity { X = 5 });

// 每帧调用，或者由项目自行接入 F.Behaviour 的 IFrameworkTick。
world.Update();

// 不再使用时调用。
entities.Destroy(entity);
world.Destroy();
```

这是用法片段。完整的可导入示例见 [WorldExample.cs](../../Samples~/Runtime/WorldExample.cs)。

## World 与 System

- `new FWorld()` 创建一个独立 World；`entityCapacity` 默认 128，须为非负数。可同时创建多个 World。
- `world.CreateSystem<T>()` 创建或返回同类型的已有 System；System 按注册顺序更新，应在初始化或两次 `Update()` 之间注册。
- `FSystem` 可重写 `OnCreate`、`OnUpdate`、`OnDestroy`，并通过 `World` 访问所属 World。创建前已注入 World。
- System 创建回调异常会被记录，此次创建返回 `null`；更新回调异常向调用方传播。
- `world.Destroy()` 是终态：先逐个调用 System 的 `OnDestroy`，再清理实体和组件；单个销毁回调异常会被记录，后续 System 仍会清理。销毁回调期间仍可读取 EntityManager 数据。重复销毁和销毁后更新无操作，销毁后创建 System 返回 `null`。
- 这些接口按单线程使用；项目应在遍历结束后再销毁 World。

## Entity 和组件

`FEntity` 是只读结构体，包含所属 World、编号和版本。销毁后编号可复用，旧句柄不会指向新实体；`default(FEntity)` 无效。不要把一个 World 的 Entity 传给另一个 World 使用。

| 方法 | 行为 |
| --- | --- |
| `Create()` | 创建 Entity；World 已销毁时抛出异常 |
| `Destroy(entity)` | 移除其全部组件并回收编号；无效、已销毁或其他 World 的 Entity 返回 `false` |
| `IsAlive(entity)` | 判断 Entity 是否在当前 World 中有效 |
| `AddComponent<T>(entity, value)` | 添加结构体组件；无效 Entity 或重复添加时抛出异常 |
| `GetComponent<T>(entity)` | 以 `ref T` 返回原始数据；无效 Entity 或组件不存在时抛出异常 |
| `HasComponent<T>(entity)` | 判断组件是否存在；无效 Entity 返回 `false` |
| `RemoveComponent<T>(entity)` | 移除组件；组件不存在返回 `false`，Entity 无效时抛出异常 |
| `ReserveComponents<T>(capacity)` | 预留组件容量；`capacity` 必须非负 |

Component 是普通 `struct`，无需继承基类或实现接口；同一 Entity 的同一种组件最多一个。组件不再提供添加和移除回调，初始化和清理由业务流程或 System 负责。

每种类型的有效组件连续保存在该类型的 `T[]` 中。删除组件时，末尾组件会移动到空位，**遍历顺序不保证稳定**。每个类型还保存 Entity 与数组下标的映射；销毁 Entity 时需要检查已创建的各类型组件池。

## 遍历

`GetComponents<T>()` 返回该类型有效数据的 `Span<T>`，可直接修改：

```csharp
var positions = entities.GetComponents<Position>();
for (int i = 0; i < positions.Length; i++)
    positions[i].X += 1;
```

`GetEntities<T>()` 返回对应的 `ReadOnlySpan<FEntity>`，与同一时刻取得的组件 Span 下标一一对应；不存在该类型时两者均为空。

`Query<T1, T2>()`、`Query<T1, T2, T3>()` 和 `Query<T1, T2, T3, T4>()` 只遍历同时具有全部所列组件的 Entity。查询选择数量最少的组件池作为遍历入口，再按 Entity Id 查找其他组件；不同类型的数组下标不保证相同。结果中的 `Entity` 是当前实体，`Component1` 至 `Component4` 按泛型参数顺序以 `ref` 返回组件。需要第五种组件时可通过 `item.Entity` 查询。

查询结果、Span 和 `ref` 仅供当前同步遍历使用。**持有它们时不要创建或销毁 Entity、增删组件、预留容量或销毁 World**；结构修改可能移动数据或更换数组。若需要删除，先将 Entity 记入复用列表，在遍历结束后处理。框架不对这一调用约定增加运行时拦截。

### 遍历时删除实体

查询迭代器、Span 和 ref 指向当前组件存储。遍历时先记录要移除的实体，离开循环后逐个调用 `EntityManager.Destroy`。组件池可能交换尾部元素或扩容，结构变化后重新获取查询和引用。

## 内存与性能

Entity 是值类型，不为每个 Entity 分配独立托管对象。预先创建组件池、预留足够的 Entity 与组件容量并完成预热后，Entity 创建和销毁、单组件遍历及多组件查询本身不需要逐实体托管分配；World/System 创建、首次创建组件池、数组扩容及业务代码仍可能分配。对实际项目的分配和耗时应在目标运行环境中测量。

`T : struct` 允许组件包含托管引用：结构体本身连续，引用指向的对象不属于该连续数组；托管数组也可能随 GC 整体移动。本实现不提供 Burst、Job System、Archetype 或多类型 Chunk。

## 从旧 ECS 迁移

旧版 `FEntity` 的 `Guid`、`Alive` 和组件操作迁移到 `FEntityManager`；类组件、`IEntityComponent`、`FEntityComponent` 及组件回调不再使用。System 改为继承 `FSystem` 并由项目显式注册，旧的 `ISystem`、`FSystemOrderAttribute`、程序集扫描和按 Order 排序已移除。

源码：[FWorld.cs](../../EasyFramework/Runtime/Core/ECS/FWorld.cs)、[FEntityManager.cs](../../EasyFramework/Runtime/Core/ECS/FEntityManager.cs)、[FQuery.cs](../../EasyFramework/Runtime/Core/ECS/FQuery.cs)。
