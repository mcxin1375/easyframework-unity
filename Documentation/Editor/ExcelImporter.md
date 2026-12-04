# ExcelImporter

`ExcelImporter` 使用随框架提供的 `EasyFramework.Excel` 将 Excel 工作簿导出为 C# 配置类和数据文件。它是独立的 `ToolBase<ExcelImporter>` 工具，不会自动加入 AssetImporter 或 AssetBuilder 的执行链。

## 菜单与安装

- 设置：`Project Settings > EasyFramework Tools > ExcelImporter`。
- 导出：`EasyFramework/Tools/ExcelImporter - Execute`，或调用 `ExcelImporter.Instance.Execute()`。
- 导出菜单与 `AssetImporter - Execute` 位于同一组，紧跟其后；工具列表中位于 AssetImporter 与 AssetCreator 之间。
- 工具运行位置固定为 Unity 工程根目录下的 `EasyFramework.Tools`，可执行文件为 `EasyFramework.Tools/EasyFramework.Excel/EasyFramework.Excel.exe`。需要 Windows x64 和 .NET 10 Runtime。
- 如果 `EasyFramework.Tools` 目录不存在，导入前自动调用 `EasyFramework/Editor/Install Tools`，从包的 `Tool~` 安装。目录存在但 Excel 可执行文件缺失时，工具报错；可手动运行安装菜单修复，安装菜单会在覆盖已有目录前请求确认。

## 参数

路径可以是绝对路径，也可以相对于 Unity 工程根目录；输入、代码输出和数据输出目录不能相同或互相包含。

| 字段 | 说明 |
| --- | --- |
| `excelDirectory` | Excel 输入目录，默认 `../Config/Excels`；递归查找 `.xlsx`，忽略 `#` 开头的文件和目录以及 `~$` 临时文件。 |
| `codeOutputDirectory` | 生成的 C# 文件目录，默认 `Assets/Scripts/Config`。 |
| `dataOutputDirectory` | 生成的数据文件目录，默认 `Assets/Res_DLC/Config`。 |
| `useWorkbookSettings` | 默认启用，使用输入目录中的 `#_Settings.xlsx`；该文件不存在时使用安装工具自带的 `Settings/#_Settings.xlsx`。 |
| `outputFormat` | 关闭 `useWorkbookSettings` 时选择数据格式：`Json` 或 `Binary`。启用时使用工作簿中的 `OutputDataType`。 |
| `tableNamespace` | 关闭 `useWorkbookSettings` 时使用的 C# 命名空间。 |
| `classPrefix` / `classSuffix` | 关闭 `useWorkbookSettings` 时设置生成的表类名前后缀。 |
| `outputDataFileName` | 关闭 `useWorkbookSettings` 时生成的数据文件名，默认 `ConfigData.bytes`。 |
| `rowDesc` / `rowKey` / `rowType` / `rowCS` / `rowDataIndex` | 关闭 `useWorkbookSettings` 时分别设置说明、字段名、类型、客户端标记和数据起始行，行号从 1 开始。 |

关闭 `useWorkbookSettings` 时，导入器会把表格复制到临时目录并生成临时设置工作簿，不修改原始 Excel 文件。打开 `useWorkbookSettings` 时，输出格式、命名空间、类名、数据文件名和行号均使用 `#_Settings.xlsx` 中的值，面板上的对应字段不可编辑。导入器始终使用面板中的两个输出目录，因此工作簿里的 `OutputScriptPath` 和 `OutputDataPath` 不参与 Unity 导入。

例如，SlimeClimbing 的 Unity 工程在 `SlimeClimbingProject` 下时，可以将输入设为 `../Config/Excels`，代码输出设为 `Assets/Scripts/Game.Data/Config`，数据输出设为 `Assets/Res_DLC/Config`。

## 输出与失败处理

Excel 命令行工具本身会清空其输出目录。导入器将命令行输出写入临时目录，成功后只复制实际生成的文件到面板指定目录，保留已有的 `.meta` 和其他文件；旧的不同名数据文件不会自动删除。临时目录会在执行后清理。

导出器无法读取某个工作簿时可能输出 `WARN` 并跳过该文件，然后继续导出其他表格；此时需要查看 Unity Console 中的警告，确认导出内容是否完整。

参数错误、安装失败或导出器返回非零退出码时会抛出异常，并保留旧输出。复制输出时如果发生文件系统错误，已经复制成功的文件不会自动回滚。`ToolBase` 在成功后刷新 AssetDatabase 并保存工具版本，失败时不会推进版本。

源码：[ExcelImporter.cs](../../EasyFramework/Editor/Tools/ExcelImporter/ExcelImporter.cs)、[ExcelImporterSettings.cs](../../EasyFramework/Editor/Tools/ExcelImporter/ExcelImporterSettings.cs)、[ExcelImporterUtility.cs](../../EasyFramework/Editor/Tools/ExcelImporter/ExcelImporterUtility.cs)、[ExcelImporterProvider.cs](../../EasyFramework/Editor/Provider/Tools/ExcelImporterProvider.cs)。
