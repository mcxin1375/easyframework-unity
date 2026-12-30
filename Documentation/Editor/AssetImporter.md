# AssetImporter

`AssetImporter` 是资源目录导入和同步工具。当前工具类负责提供标准菜单入口和生命周期，具体导入动作通过 `IToolEvent<AssetImporter>` 扩展实现。

## 菜单

`EasyFramework/Tools/AssetImporter - Execute`

## 执行流程

直接执行时，工具按 [ToolBase](ToolBase.md) 的标准生命周期刷新扩展，然后依次调用导入扩展的 `OnExecuteBefore`、`OnExecute` 和 `OnExecuteAfter`。

工具本身没有内置的目录扫描实现。资源导入规则应封装在扩展中，这样项目可以根据资源来源增加不同的同步策略。

## 内置配置对象

`ResImporterSettings` 是一个 `ToolScriptableObject<AssetImporter>`，可通过以下菜单创建：

`Create > EasyFramework > AssetImporter > ResImporterSettings`

每条 `ResImporterConfig` 包含：

| 字段 | 说明 |
| --- | --- |
| `from` | 源目录 |
| `to` | 目标目录 |
| `deleteDiff` | 同步时是否删除目标中源目录不存在的内容，默认开启 |

每个配置对象会先将全部目录转换为绝对路径，再校验所有映射。源目录必须存在。任何目标目录都不能与源目录或其他目标目录相同、互为父子。只读源目录可重复使用。任一项校验失败时，该配置对象不会开始复制或清理。名称前缀相同的同级目录（如 `Art` 与 `ArtBackup`）可以正常同步。

复制阶段保留目标独有的文件与目录。即使源目录包含同名 `.meta`，目标中现有的文件和目录元数据仍保持原样，保护已有 GUID。目标缺少的 `.meta` 可从源复制。普通 `FileHelper.CopyDirectory` 的覆盖行为不变。

开启 `deleteDiff` 后，控制台先显示清理的目标绝对路径及文件和目录总数，随后删除源中已不存在的资源、目录和孤立的 `.meta`。匹配时只移除最后一个 `.meta` 后缀，保留 `paint.metal.png.meta` 等配对元文件。关闭时跳过所有差异删除。开启清理的目标目录应专用于同步。

## 自定义扩展

```csharp
using EasyFramework.Editor;

internal sealed class GameAssetImportExtension : IToolEvent<AssetImporter>
{
    public int Order => 100;

    public void OnExecute()
    {
        // 执行项目自定义导入或转换逻辑。
    }
}
```

多个扩展按 `Order` 升序执行。需要共享配置时可以使用 `ToolScriptableObject<AssetImporter>`，而不是把项目路径硬编码到工具类中。

源码：[AssetImporter.cs](../../EasyFramework/Editor/Tools/AssetImporter/AssetImporter.cs)、[ResImporterSettings.cs](../../EasyFramework/Editor/Tools/AssetImporter/ScriptableObject/ResImporterSettings.cs)。
