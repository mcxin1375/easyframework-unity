# HttpManager 迁移说明

从 1.0.4 起，`F.HttpManager`、`IHttpManager` 和原实现已移除。业务代码需要改用自己的 HTTP 实现或 Unity 的 `UnityWebRequest`；DLC 的版本和资源下载继续通过 [DLCManager](DLCManager.md) 访问。
