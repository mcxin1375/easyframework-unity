# HybridCLRBuilder

`HybridCLRBuilder` 在启用 `EF_HYBRIDCLR` 编译符号并安装 HybridCLR 后可用。它负责生成 HybridCLR 热更新程序集和裁剪后元数据文件，并实现 `IToolEvent<AssetBuilder>`，因此会在 `AssetBuilder` 执行时自动触发。

框架使用 HybridCLR 9.x 的 Editor API，不再兼容 HybridCLR 8.x 及更早版本。安装后 Unity 自动编译 `EasyFramework.HybridCLR`，编辑器工具通过版本定义启用 `EF_HYBRIDCLR`，无需手动添加编译符号；升级 HybridCLR 后仍需按其安装流程更新对应的运行时和构建环境。

## 菜单

| 菜单 | 作用 |
| --- | --- |
| `EasyFramework/Tools/HybridCLRBuilder - Execute` | 生成 HybridCLR 输出 |
| `... - Execute (HybridCLR-CompileDllActiveBuildTarget)` | 先编译当前平台 DLL，再生成输出 |
| `... - Execute (HybridCLR-GenerateAll)` | 先执行 HybridCLR `GenerateAll`，再生成输出 |

直接菜单和 AssetBuilder 触发均会走完整 ToolBase.Execute()。OnSelfExecute 调用 BuildBySettings；HybridCLR 启用时该方法先执行 GenerateAll，再复制程序集输出。专用菜单可额外先执行 CompileDllActiveBuildTarget 或 GenerateAll；执行前应确认当前平台与 HybridCLR 设置。

## 配置

配置位于 `Project Settings > EasyFramework Tools > HybridCLRBuilder`：

| 字段 | 说明 |
| --- | --- |
| `loadAll` | 运行时是否将所有热更新程序集列为加载程序集，默认开启 |
| `customLoadDlls` | `loadAll` 关闭时自定义需要加载的程序集 |
| `stripDlls` | 需要补充元数据的裁剪程序集 |
| `hybridClrGenerateAll` | PlayerBuilder 前置阶段是否执行 HybridCLR `GenerateAll`，默认开启 |

热更新程序集来自 HybridCLR 的 `hotUpdateAssemblies` 和 `hotUpdateAssemblyDefinitions` 配置。

## 输出

Utility 先暂存当前平台的 `HybridCLRBuilder` 工具输出，全部文件复制成功后才替换旧目录；本次替换失败时恢复旧目录。发布完成后，后续工具失败不回退这里的产物。此前 `GenerateAll` 对工程的写入不自动恢复：

- 热更新 DLL 输出为 `<程序集名>.bytes`。
- PDB 输出为 `<程序集名>.pdb.bytes`。
- 裁剪程序集输出为 `<程序集名>.bytes`，用于补充元数据。
- 写入 `HybridCLRBuilderVersion.json`，记录程序集列表、加载列表和工具版本。

HybridCLR 已启用时，输出目录会被 `DLCBuilder` 作为 DLC 来源之一收集；禁用时不收集旧目录。构建前应确保 HybridCLR 已完成安装、当前平台配置有效，并确认程序集文件确实生成。

源码：[HybridCLRBuilder.cs](../../EasyFramework/Editor/Tools/HybridCLRBuilder/HybridCLRBuilder.cs)、[HybridCLRBuilderSettings.cs](../../EasyFramework/Editor/Tools/HybridCLRBuilder/HybridCLRBuilderSettings.cs)、[HybridCLRBuilderUtility.cs](../../EasyFramework/Editor/Tools/HybridCLRBuilder/HybridCLRBuilderUtility.cs)。
