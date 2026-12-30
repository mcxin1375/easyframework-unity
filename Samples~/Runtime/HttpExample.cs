using System.Threading;
using UnityEngine.Networking;

namespace EasyFramework.Samples.Modules
{
    // 进度回调报告当前累计字节与 requestIndex；由调用方在一次下载期间持有。
    public sealed class HttpProgressExample : IHttpReceiver
    {
        public int RequestIndex { get; private set; }
        public ulong BytesReceived { get; private set; }

        public void OnProgress(int requestIndex, ulong bytesReceived)
        {
            RequestIndex = requestIndex;
            BytesReceived = bytesReceived;
        }
    }

    // URL、可写文件路径和 CancellationToken 由调用方提供并管理，下载需检查 bool 结果。
    // GET 失败返回 null。请求由框架回收，在 await 后立即读取文本。
    public static class HttpExample
    {
        public static async ETask<string> GetTextAsync(string url)
        {
            var request = await ETask.UnityWebRequest(url);
            return request?.result == UnityWebRequest.Result.Success ? request.downloadHandler.text : null;
        }

        public static ETask<bool> DownloadAsync(string url, string filePath, CancellationToken cancellationToken)
            => DownloadWithProgressAsync(url, filePath, -1, null, cancellationToken);

        // 调用方持有取消源，需要取消时调用 Cancel()；这里仅接收令牌。
        public static async ETask<bool> DownloadWithProgressAsync(
            string url, string filePath, int requestIndex, IHttpReceiver receiver, CancellationToken cancellationToken)
        {
            var request = await ETask.UnityWebRequestDownload(url, filePath, receiver, cancellationToken, requestIndex);
            return request?.result == UnityWebRequest.Result.Success;
        }
    }
}
