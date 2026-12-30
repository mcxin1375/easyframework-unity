# HttpManager 迁移说明

从 1.0.4 起，`F.HttpManager`、`IHttpManager` 和原实现已移除。可直接使用 [HttpExample](../../Samples~/Runtime/HttpExample.cs) 中的 ETask 适配器，或使用 Unity 的 `UnityWebRequest`；DLC 的版本和资源下载继续通过 [DLCManager](DLCManager.md) 访问。

`HttpClientExtensions` 中读取文本、查询长度和下载文件的方法会在使用完毕后释放响应。传入的 HttpClient 仍由调用者持有。使用底层 SocketChannel 时，接收回调可能来自网络线程，借用缓冲区的生命周期见 `IRingBuffer`。连接状态使用 IsConnected 查询，断开后释放当前通道，新连接创建新实例。
