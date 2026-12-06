using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace EasyFramework.Tests
{
    internal sealed class SSHUploaderFakeFtpServer : IDisposable
    {
        private readonly TcpListener _listener;
        private readonly Task _server;
        private readonly ManualResetEventSlim _release = new ManualResetEventSlim();
        private int _uploads;

        public int Port => ((IPEndPoint)_listener.LocalEndpoint).Port;
        public int Uploads => Volatile.Read(ref _uploads);

        public SSHUploaderFakeFtpServer(bool holdCompletion = false)
        {
            if (!holdCompletion) _release.Set();
            _listener = new TcpListener(IPAddress.Loopback, 0);
            _listener.Start();
            _server = Task.Run(Serve);
        }

        public void Release() => _release.Set();

        private void Serve()
        {
            try
            {
                while (true)
                {
                    using var client = _listener.AcceptTcpClient();
                    client.ReceiveTimeout = 10000;
                    using var stream = client.GetStream();
                    using var reader = new StreamReader(stream, Encoding.UTF8, false, 1024, true);
                    using var writer = new StreamWriter(stream, new UTF8Encoding(false), 1024, true) { AutoFlush = true, NewLine = "\r\n" };
                    writer.WriteLine("220 fake ready");
                    TcpListener dataListener = null;
                    string line;
                    while ((line = reader.ReadLine()) != null)
                    {
                        var command = line.Split(' ')[0].ToUpperInvariant();
                        switch (command)
                        {
                            case "USER": writer.WriteLine("331 password required"); break;
                            case "PASS": writer.WriteLine("230 logged in"); break;
                            case "FEAT": writer.WriteLine("211-Features\r\n UTF8\r\n SIZE\r\n MDTM\r\n MFMT\r\n211 End"); break;
                            case "SYST": writer.WriteLine("215 UNIX Type: L8"); break;
                            case "PWD": writer.WriteLine("257 \"/\""); break;
                            case "SIZE":
                            case "MDTM": writer.WriteLine("550 not found"); break;
                            case "MFMT": writer.WriteLine("213 modification accepted"); break;
                            case "EPSV":
                                dataListener = new TcpListener(IPAddress.Loopback, 0);
                                dataListener.Start();
                                var port = ((IPEndPoint)dataListener.LocalEndpoint).Port;
                                writer.WriteLine($"229 Entering Extended Passive Mode (|||{port}|)");
                                break;
                            case "STOR":
                                writer.WriteLine("150 opening data");
                                using (var data = dataListener.AcceptTcpClient())
                                using (var input = data.GetStream())
                                {
                                    var buffer = new byte[32768];
                                    while (input.Read(buffer, 0, buffer.Length) > 0) { }
                                }
                                dataListener.Stop();
                                _release.Wait(TimeSpan.FromSeconds(10));
                                Interlocked.Increment(ref _uploads);
                                writer.WriteLine("226 transfer complete");
                                break;
                            case "QUIT": writer.WriteLine("221 bye"); break;
                            default: writer.WriteLine("200 ok"); break;
                        }
                        if (command == "QUIT") break;
                    }
                }
            }
            catch (SocketException) { }
            catch (IOException) { }
            catch (ObjectDisposedException) { }
        }

        public void Dispose()
        {
            _release.Set();
            _listener.Stop();
            _server.Wait(TimeSpan.FromSeconds(12));
            _release.Dispose();
        }
    }
}
