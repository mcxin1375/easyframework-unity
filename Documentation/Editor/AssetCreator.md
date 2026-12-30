# AssetCreator

`AssetCreator` 是资源生成流程的统一 Editor 入口。它当前不包含具体的资源生成算法，项目通过 `IToolEvent<AssetCreator>` 扩展接入图集、配置、表格或其他派生资源的生成逻辑。

## 菜单

`EasyFramework/Tools/AssetCreator - Execute`

## 执行模型

工具继承 `ToolBase<AssetCreator>`，因此执行时会：

1. 刷新 `IToolEvent<AssetCreator>` 扩展。
2. 按 Order 执行前置阶段。
3. 升级工具版本，再按 Order 执行主体和后置阶段。
4. 刷新 Unity AssetDatabase。

## 自定义资源生成

例如，在 Editor 程序集中放入以下扩展，准备 `Assets/Res_DLC` 下的预制体并执行工具。输出为 `Assets/Generated/Prefabs.txt`，每行一个资源路径。重复运行会覆盖清单，保留其 Unity 元文件。

```csharp
using System;
using System.IO;
using System.Linq;
using EasyFramework.Editor;
using UnityEditor;

internal sealed class PrefabListCreator : IToolEvent<AssetCreator>
{
    public int Order => 100;

    public void OnExecute()
    {
        const string source = "Assets/Res_DLC";
        if (!AssetDatabase.IsValidFolder(source))
            throw new DirectoryNotFoundException(source);

        var paths = AssetDatabase.FindAssets("t:Prefab", new[] { source })
            .Select(AssetDatabase.GUIDToAssetPath)
            .OrderBy(path => path, StringComparer.Ordinal);

        Directory.CreateDirectory("Assets/Generated");
        File.WriteAllLines("Assets/Generated/Prefabs.txt", paths);
    }
}
```

扩展应保证重复执行结果稳定，并在写入文件后依赖工具末尾的 AssetDatabase 刷新让 Unity 重新导入。需要可视化配置时，可继承 `ToolScriptableObject<AssetCreator>` 并提供 `enabled` 与 `order`。

源码：[AssetCreator.cs](../../EasyFramework/Editor/Tools/AssetCreator/AssetCreator.cs)、[ToolScriptableObject.cs](../../EasyFramework/Editor/Tools/ToolScriptableObject.cs)。
