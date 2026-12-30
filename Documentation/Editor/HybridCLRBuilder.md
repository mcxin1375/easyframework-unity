# HybridCLRBuilder

`HybridCLRBuilder` 随 HybridCLR 9.x 安装后可用，继承 `ToolBase` 并实现 `IToolEvent<AssetBuilder>`。在 `AssetBuilder` 事件链中，它位于 AssetBundleBuilder 前、DLCBuilder 前。

安装 HybridCLR 后 Unity 会编译 `EasyFramework.HybridCLR` 与 `EasyFramework.HybridCLR.Editor`。当前使用 HybridCLR 9.x Editor API，不兼容 8.x 及更早版本。

## 菜单

| 菜单 | 作用 |
| --- | --- |
| `EasyFramework/Tools/HybridCLRBuilder - Execute` | 运行 `GenerateAll` 并打包输出 |

通过 AssetBuilder 或独立菜单执行时，Builder 的 Before 阶段都会运行一次 `GenerateAll`，随后打包输出。执行前应启用 HybridCLR 并确认 Build Target。

## 配置

配置位于 `Project Settings > EasyFramework Tools > HybridCLRBuilder`：

| 字段 | 说明 |
| --- | --- |
| `customLoadDlls` | 启动时加载的程序集。留空加载全部热更新程序集。指定的每个名称都必须在实际打包列表中，否则构建会提示缺失程序集并停止。 |
| `stripDlls` | 要输出为元数据补充文件的裁剪程序集 |
| `enterType` | 热更新入口类型，默认 `HotUpdate` |
| `enterMethod` | 热更新入口方法，默认 `Enter` |

## 输出

输出目录为 `HybridCLRBuilder.ProjectPlatformPath`。Builder 总是打包全部热更新 DLL 和存在的 PDB；`customLoadDlls` 只决定启动时加载列表。Builder 还会输出指定的裁剪 DLL，并在打包结束后生成 `HybridCLRLoadConfig.json`。`allDlls` 记录全部已打包程序集，`loadDlls` 记录启动加载列表。Builder 通过 `IDLCBuilderExtension.DataPath` 向 DLCBuilder 提供该目录：

- 热更新 DLL 输出为 `<程序集名>.bytes`。
- PDB 输出为 `<程序集名>.pdb.bytes`。
- 裁剪 DLL 输出为 `<程序集名>.bytes`，可用于补充元数据。

Builder 不生成旧版 HybridCLRBuilder 版本 JSON。运行时可通过 `LoadAssemblyAsync` 按需加载 `allDlls` 中的其他程序集。

源码：[HybridCLRBuilder.cs](../../EasyFramework.HybridCLR/Editor/HybridCLRBuilder.cs)、[HybridCLRBuilderUtility.cs](../../EasyFramework.HybridCLR/Editor/HybridCLRBuilderUtility.cs)。
