# ExcelImporter

Excel Viewer 可直接读取 `IExcelViewer.DrawObject` 的数组字段，也支持生成的 TableLoader 中每个表对象的公开 `Items` 数组。接入时只需返回已经加载完成的 TableLoader 实例。

`ExcelImporter` 使用随框架提供的 `EasyFramework.Excel` 将 Excel 工作簿导出为 C# 配置类和数据文件。它是独立的 `ToolBase<ExcelImporter>` 工具，不会自动加入 AssetImporter 或 AssetBuilder 的执行链。

## 安装与运行

- 选择 `EasyFramework > Editor > Install Tools~`，按包内 `Tool~` 第一层目录安装缺失文件；版本或内容不同的可执行文件会更新，现有配置和其他文件会保留。
- 发布目录中的 `EasyFramework.Excel.exe`、`EasyFramework.Excel.Config.json` 和 `#Template.xlsx` 位于同一目录。默认配置的输入、代码输出和数据输出分别为配置文件旁的 `Excels`、`Code`、`Data` 目录；使用前请创建输入目录、放入工作簿并按需修改配置。
- 更新框架包后再次运行安装菜单，即可更新 Excel 可执行文件；现有 JSON 配置和工作簿不会覆盖。
- 命令行直接运行可执行文件时读取同级的默认配置；也可以用唯一参数指定其他配置：

```text
EasyFramework.Excel.exe
EasyFramework.Excel.exe --config <配置文件路径>
```

- Unity 中打开 `Project Settings > EasyFramework Tools > ExcelImporter`。未安装 Excel 可执行文件时，提示框保持 Unity 默认高度，右侧显示 `Install` 按钮；按钮只安装 Excel 工具，不会覆盖已有配置和其他文件。
- Project Settings 的 Provider 在注册时无需提前初始化绘制样式，样式在实际使用时创建。
- 设置面板的 `configFilePath`，默认指向已安装工具的配置。路径可以是绝对路径，也可以相对于 Unity 工程根目录。面板在路径字段下按所选 JSON 的字段绘制参数，修改后直接保存到该文件；再次绘制时读取文件当前内容，导出也使用同一份文件。
- 通过 `EasyFramework/Tools/ExcelImporter - Execute` 或 `ExcelImporter.Instance.Execute()` 导出。Unity 导入前自动安装或更新包内 Excel 程序，保留已有配置和工作簿。直接运行命令行前可通过安装菜单更新。

## JSON 配置

配置文件是输入、输出和导出选项的唯一来源。下列三个目录可以使用绝对路径或相对于配置文件所在目录的路径；三个目录不能相同或互相包含。

面板支持编辑 JSON 字符串、整数和布尔值；`OutputDataType` 可选择 `json` 或 `binary`。其他结构会显示其 JSON 内容。配置不存在或无法解析时，面板显示错误，不会创建或覆盖该配置。

| 字段 | 说明 |
| --- | --- |
| `InputExcelPath` | Excel 输入目录。递归查找 `.xlsx`，忽略 `#` 开头的文件和目录以及 `~$` 临时文件。 |
| `OutputScriptPath` | 生成的 C# 文件目录。 |
| `OutputDataPath` | 生成的数据文件目录。 |
| `Namespace` | 生成代码的 C# 命名空间，默认 `Game`。 |
| `ClassPrefix` / `ClassSuffix` | 表类名前后缀，默认为空。 |
| `OutputDataFileName` | 数据文件名，不需要后缀，默认 `ConfigData`。 |
| `OutputDataType` | 数据格式，`json` 或 `binary`，默认 `json`；分别输出 `.json` 和 `.bytes`。 |
| `RowDesc` / `RowKey` / `RowType` / `RowCS` / `RowDataIndex` | 分别为说明、字段名、类型、客户端标记和数据起始行，行号从 1 开始，必须大于 0。 |

例如，配置文件位于 Unity 工程根目录时，可以将输入设为 `../Config/Excels`、代码输出设为 `Assets/Scripts/Game.Data/Config`，数据输出设为 `Assets/Res_DLC/Config`。

数据后缀由格式决定，例如 `OutputDataFileName` 为 `ConfigData` 或旧配置中的 `ConfigData.bytes` 时，JSON 都导出为 `ConfigData.json`，binary 都导出为 `ConfigData.bytes`。`.bytes` 是 Unity 识别二进制 `TextAsset` 使用的后缀。旧配置中的 `.json`、`.bytes` 或 `.bin` 后缀会被替换，名称中的其他点会保留：例如 `ConfigData.v1` 导出为 `ConfigData.v1.json` 或 `ConfigData.v1.bytes`。

## 加载导出的表

生成的 `TableLoader` 提供两个公开的静态加载方法，每次调用都返回一个新的对象，由业务代码持有和管理：

```csharp
using Game; // 与导出配置的 Namespace 一致

TableLoader tables = TableLoader.LoadFromFile(dataFilePath);
// 已经取得 JSON 文本时，也可以使用：
// TableLoader tables = TableLoader.LoadFromText(jsonText);
```

`LoadFromFile` 支持导出的 JSON 和 binary 数据文件，`LoadFromText` 接受 JSON 文本；JSON 文本开头可以带 UTF-8 BOM。通过返回对象上的表字段读取数据；多次加载得到的对象互不替换。

重新导出后，原先使用 `TableLoader.LoadInstanceFromFile`、`LoadInstanceFromText` 和 `TableLoader.Instance` 的代码需要改为调用上述方法并自行保存返回值。

## 输出与失败处理

Excel 命令行工具只覆盖本次生成的文件，不清空代码和数据输出目录，也不会删除其他文件、子目录或 `.meta`。Unity 导入器从配置读取相同的输入与目标路径，先导出到临时目录，成功后只复制实际生成的文件到目标目录。原始配置文件不会被修改，临时目录会在执行后清理。

生成的代码文件为 `Table.Class.g.cs`、`Table.Enum.g.cs` 和 `Table.Loader.g.cs`。升级后，旧的 `TableLoader.g.cs` 不会自动删除；如果它仍在编译目录中，请先迁移或移除旧文件及其 `.meta`，避免与新的 `Table.Loader.g.cs` 重复定义类型。

从旧版工具升级或切换格式后，检查输出目录并移除不再使用的旧数据文件及其 `.meta`；例如，JSON 从 `ConfigData.bytes` 改为 `ConfigData.json` 后，两个同名资源同时存在可能影响按 `ConfigData` 加载或资源打包。确认项目没有依赖旧文件及其 GUID 后再移除；需要保留 GUID 时，请在 Unity 中迁移资源。

参与导出的任一工作簿无法读取时，导出器会在写文件前以非零退出码停止并注明工作簿路径，保留已有数据和代码。需要排除的工作簿请使用 `#` 前缀。

配置错误、安装失败或导出器返回非零退出码时会抛出异常，并保留旧输出。复制输出时如果发生文件系统错误，已经复制成功的文件不会自动回滚。`ToolBase` 在成功后刷新 AssetDatabase 并保存工具版本，失败时不会推进版本。

源码：[ExcelImporter.cs](../../EasyFramework/Editor/Tools/ExcelImporter/ExcelImporter.cs)、[ExcelImporterSettings.cs](../../EasyFramework/Editor/Tools/ExcelImporter/ExcelImporterSettings.cs)、[ExcelImporterUtility.cs](../../EasyFramework/Editor/Tools/ExcelImporter/ExcelImporterUtility.cs)、[ExcelImporterProvider.cs](../../EasyFramework/Editor/Provider/Tools/ExcelImporterProvider.cs)。

生成的 Table.Loader.g.cs 会显式启用可空引用类型注解。使用 TableLoader.LoadFromText 读取整个数据对象，通过对应表的 Items 遍历行，或通过 Get 查询指定键，查询不存在时返回 null。
