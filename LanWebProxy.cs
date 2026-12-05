using Serilog;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace QocastPlayer
{
    // Accept LAN HTTP connections without requiring an HTTP.sys URL reservation.
    // Every connection is forwarded to the existing loopback-only web server.
    internal sealed class LanWebProxy : IDisposable
    {
        public const int Port = 47323;
        private readonly List<TcpListener> _listeners = new List<TcpListener>();
        private readonly CancellationTokenSource _stop = new CancellationTokenSource();
        public readonly List<string> Addresses = new List<string>();

        public void Start()
        {
            var addresses = NetworkInterface.GetAllNetworkInterfaces()
                .Where(n => n.OperationalStatus == OperationalStatus.Up)
                .SelectMany(n => n.GetIPProperties().UnicastAddresses)
                .Select(a => a.Address).Where(IsPrivateV4).Distinct();
            foreach (var address in addresses)
            {
                try
                {
                    var listener = new TcpListener(address, Port);
                    listener.Start();
                    _listeners.Add(listener);
                    Addresses.Add("http://" + address + ":" + Port + "/");
                    Task.Run(() => AcceptLoop(listener));
                    Log.Information("Local network page: http://{Address}:{Port}/", address, Port);
                }
                catch (SocketException ex) { Log.Warning(ex, "Cannot open network page on {Address}:{Port}", address, Port); }
            }
        }
        private static bool IsPrivateV4(IPAddress a)
        {
            if (a.AddressFamily != AddressFamily.InterNetwork) return false;
            byte[] b = a.GetAddressBytes();
            return b[0] == 10 || (b[0] == 172 && b[1] >= 16 && b[1] <= 31) || (b[0] == 192 && b[1] == 168);
        }
        private async Task AcceptLoop(TcpListener listener)
        {
            while (!_stop.IsCancellationRequested)
            {
                try { var client = await listener.AcceptTcpClientAsync(); _ = Task.Run(() => Forward(client)); }
                catch (ObjectDisposedException) { break; }
                catch (SocketException ex) { if (!_stop.IsCancellationRequested) Log.Warning(ex, "Network page listener stopped"); break; }
            }
        }
        private async Task Forward(TcpClient client)
        {
            using (client)
            using (var upstream = new TcpClient())
            {
                try
                {
                    var remote = client.Client.RemoteEndPoint as IPEndPoint;
                    if (remote == null || (!IPAddress.IsLoopback(remote.Address) && !IsPrivateV4(remote.Address))) return;
                    client.ReceiveTimeout = 10000;
                    var input = client.GetStream();
                    var header = new MemoryStream();
                    int state = 0;
                    // Read through CRLF CRLF, without consuming any request body.
                    while (header.Length < 32768 && state < 4)
                    {
                        int c = input.ReadByte(); if (c < 0) return;
                        header.WriteByte((byte)c);
                        state = (state == 0 && c == 13) ? 1 : (state == 1 && c == 10) ? 2 : (state == 2 && c == 13) ? 3 : (state == 3 && c == 10) ? 4 : c == 13 ? 1 : 0;
                    }
                    if (state != 4) return;
                    string request = Encoding.ASCII.GetString(header.ToArray());
                    var lines = request.Split(new[] { "\r\n" }, StringSplitOptions.None).ToList();
                    lines.RemoveAll(line => line.StartsWith("Host:", StringComparison.OrdinalIgnoreCase) || line.StartsWith("Connection:", StringComparison.OrdinalIgnoreCase));
                    lines.Insert(1, "Host: 127.0.0.1:47322");
                    lines.Insert(2, "Connection: close");
                    await upstream.ConnectAsync(IPAddress.Loopback, 47322);
                    var output = upstream.GetStream();
                    byte[] bytes = Encoding.ASCII.GetBytes(String.Join("\r\n", lines));
                    await output.WriteAsync(bytes, 0, bytes.Length);
                    _ = input.CopyToAsync(output);
                    await output.CopyToAsync(input);
                    // Disposing the sockets terminates the other direction.
                }
                catch (Exception ex) when (ex is IOException || ex is SocketException || ex is ObjectDisposedException)
                { Log.Debug("Network page connection closed: {Reason}", ex.Message); }
            }
        }
        public void Dispose()
        {
            _stop.Cancel();
            foreach (var listener in _listeners) listener.Stop();
        }
    }
}
