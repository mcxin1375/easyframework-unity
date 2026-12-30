/*----------------------------------------------------------------
// author:Cookie(mcx)
// date:2026/3/2
// describe:
//----------------------------------------------------------------*/

using System;
using System.Net.Sockets;

namespace EasyFramework
{
    /// <summary>回调可能在网络线程执行。数据需要跨回调使用时请先复制，Unity 操作需切回主线程。</summary>
    public interface ISocketHandler
    {
        void OnSocketError(ESocketOperation operation, SocketError socketError);
        /// <summary>在接收缓冲内解析完整消息，按消费字节数调用 AdvanceRead，不保留借用区间。</summary>
        void OnReceive(IRingBuffer buffer);
    }

    /// <summary>通道由创建者 Dispose。断开后重新连接请创建新实例。</summary>
    public interface ISocketChannel : IDisposable
    {
        string Host { get; }
        int Port { get; }
        bool IsConnected { get; }

        IRingBuffer SendBuffer { get; }

        /// <summary>等待连接完成，返回当前连接状态。</summary>
        ETask<bool> ConnectAsync(string host, int port);
        void Disconnect();

        /// <summary>提交已写入 SendBuffer 的数据，不等待远端接收。</summary>
        void Send();
        void Send(ReadOnlySpan<byte> span);
        void Send(byte[] bytes);
        void Send(byte[] bytes, int offset, int length);
    }
}