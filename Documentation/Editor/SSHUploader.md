# SSHUploader

`SSHUploader` 调用独立的 `EasyFramework.SSH`，通过 SFTP 或 FTP 将本地目录和文件上传到服务器。它是独立的 `ToolBase<SSHUploader>` 工具，不会自动加入 AssetBuilder 或 CIBuilder。

## 安装和运行

- 在 Unity 中选择 `EasyFramework > Editor > Install Tools~`，或者打开 `Project Settings > EasyFramework Tools > SSHUploader` 并点击 `Install`。工具安装在 Unity 工程根目录的 `EasyFramework.Tools/EasyFramework.SSH`。再次安装会更新版本或内容不同的 `.exe`，保留已有配置和其他文件。
- 包内提供 Windows x64 单文件程序，运行需要 [.NET 10 Runtime](https://dotnet.microsoft.com/download/dotnet/10.0)。
- 在设置面板选择 `configFilePath`，默认指向安装目录中的 `EasyFramework.SSH.Config.json`。配置文件路径可为绝对路径或相对于 Unity 工程根目录。面板可编辑连接参数，增删目录和文件映射，并保存到所选 JSON；点击 `Execute` 或选择 `EasyFramework/Tools/SSHUploader - Execute` 开始上传，也可调用 `SSHUploader.Instance.Execute()`。执行前会安装或更新包内工具程序，保留已有配置。
- 执行后会打开独立命令行窗口，Unity 不等待上传结束。窗口先列出每组 `LocalPath` 和 `RemotePath`，再用一行 `[已处理/总数]` 进度条显示整体百分比，包含上传和跳过的文件；成功或失败后按任意键关闭窗口。启动失败会直接在 Unity 中报错，上传过程中的错误请查看命令行窗口。
- 命令行也可直接运行：

```text
EasyFramework.SSH.exe
EasyFramework.SSH.exe --config <配置文件路径>
EasyFramework.SSH.exe --config <配置文件路径> --pause
```

不指定参数时读取可执行文件同级的 `EasyFramework.SSH.Config.json`。参数错误返回退出码 2；配置、连接或上传失败返回 1；成功返回 0。`--pause` 放在最后，仅在交互式命令行中等待按键；Unity 启动时会自动添加此参数。

## 配置

工具安装目录包含两份带中文说明的配置：

- `EasyFramework.SSH.Config.json`：默认使用的配置，服务器信息和上传映射为空，需先填写。
- `EasyFramework.SSH.Config.example.json`：填写了示例地址、账号及目录、文件映射的参考配置。示例值不是实际服务器信息，使用前要替换；可将内容参考填写到默认配置，也可复制一份后在面板中选用。

已安装旧版本时，再次运行 `Install Tools~` 会补充缺失的示例文件，原有配置不会被覆盖。

按以下步骤填写：

1. `Protocol` 选择 `SFTP` 或 `FTP`，`Host` 填服务器 IP 或域名，`Port` 填服务器端口（填 `0` 使用默认端口）。
2. 在 `Username` 和 `Password` 填服务器登录账号、密码。
3. 在 `Directories` 添加要上传的目录，或在 `Files` 添加要上传的单个文件；不需要的一项保留空数组 `[]`。在 Unity 面板中使用 `Add Directories` 或 `Add Files` 添加映射。
4. 每条映射的 `LocalPath` 填本机路径，`RemotePath` 填服务器上的目标路径。目录映射保留子目录结构；文件映射的目标路径必须包含文件名。

例如，默认配置位于工程的 `EasyFramework.Tools/EasyFramework.SSH/` 时，`../../Build/DLC` 表示工程根目录下的 `Build/DLC`；映射到 `/uploads/DLC` 后，其中的 `Android/a.ab` 将上传为服务器上的 `/uploads/DLC/Android/a.ab`。

`LocalPath` 可使用绝对路径，或相对于配置文件所在目录；远程路径使用 `/`，可为服务器允许的绝对或相对路径。目录映射递归上传其中的文件（包括隐藏文件）；空目录不单独创建。

配置支持 `//` 行注释和 `/* ... */` 块注释。Unity 面板保存时保留 JSON 对象之前的注释；对象内部的注释会被移除，因此建议把需要保留的说明写在文件开头。

| 字段 | 说明 |
| --- | --- |
| `Protocol` | `SFTP` 或 `FTP`。SFTP 使用 SSH，FTP 使用普通 FTP。 |
| `Host` / `Port` | 服务器地址及端口；端口为 0 时分别使用 SFTP 22 或 FTP 21。 |
| `Username` / `Password` | 用户名和密码。密码存储在 JSON 中，面板仅隐藏显示；请保护配置文件。FTP 本身不加密连接。 |
| `Directories` | 目录映射数组，每项填写 `LocalPath` 和 `RemotePath`。 |
| `Files` | 文件映射数组，每项填写 `LocalPath` 和 `RemotePath`。 |

使用密码认证。工具不校验固定的 SSH 主机密钥指纹；请在可信网络和服务器环境中使用。

## 差异判断和失败处理

上传前先验证全部本地路径，再连接服务器。每个文件按大小和 UTC 修改时间（精确到秒）与远端比较；不同或远端不存在时上传，并将远端修改时间设为本地值。相同大小、同一秒修改时间的内容变化无法识别。FTP 服务器需要支持读取大小、读取和设置修改时间，才能可靠地跳过未变化文件。进度按文件数计算，当前文件上传时按其已传输字节更新；重定向到文件或管道时只输出最终进度。

窗口输出示例：

```text
LocalPath : D:/Project/Build/DLC
RemotePath: /uploads/DLC
[12/30] [########------------]  40%
```

工具不删除远端多余文件。上传过程中断时已上传或正在覆盖的文件不会回滚；修复问题后可再次运行，已完成且信息一致的文件会跳过。Unity 的 `ToolBase` 版本记录代表启动成功，不代表上传成功；实际结果以命令行窗口为准。

源码：[SSHUploader.cs](../../EasyFramework/Editor/Tools/SSHUploader/SSHUploader.cs)、[SSHUploaderUtility.cs](../../EasyFramework/Editor/Tools/SSHUploader/SSHUploaderUtility.cs)、[SSHUploaderProvider.cs](../../EasyFramework/Editor/Provider/Tools/SSHUploaderProvider.cs)。
