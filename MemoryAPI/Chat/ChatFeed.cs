using System;
using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using FFXI.Memory;
using MemoryAPI.Memory;

namespace MemoryAPI.Chat
{
    /// <summary>
    /// Receives chat lines from the EasyFarm Windower addon over loopback UDP.
    /// </summary>
    /// <remarks>
    /// Each feed picks a free port and a random token and hands both to its own client's addon,
    /// so several EasyFarm instances can run side by side and stray datagrams are ignored.
    /// Without the addon everything except chat-triggered behavior still works.
    /// </remarks>
    public sealed class ChatFeed : IChatTools, IDisposable
    {
        private const int MaxEntries = 500;
        private const int ConnectAttempts = 5;
        private const string Protocol = "EF1";

        private static readonly TimeSpan ConnectInterval = TimeSpan.FromSeconds(2);

        private readonly GameInput _input;
        private readonly UdpClient _listener;
        private readonly CancellationTokenSource _cancellation = new CancellationTokenSource();
        private volatile bool _isConnected;

        static ChatFeed()
        {
            // The game writes Shift-JIS; .NET only ships the legacy code pages on request.
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        }

        public ChatFeed(GameInput input)
        {
            _input = input;
            _listener = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
        }

        public ConcurrentQueue<ChatEntry> ChatEntries { get; } = new ConcurrentQueue<ChatEntry>();

        /// <summary>True once the addon has answered.</summary>
        public bool IsConnected => _isConnected;

        public int Port => ((IPEndPoint)_listener.Client.LocalEndPoint).Port;

        public string Token { get; } = Convert.ToHexString(RandomNumberGenerator.GetBytes(16));

        /// <summary>Starts listening and asks the client to load the addon.</summary>
        /// <returns>Why the client cannot receive commands, or null when it can.</returns>
        public string Start()
        {
            _ = Task.Run(ReceiveAsync);
            if (_input == null) return null;

            var isSent = _input.TrySendString("//lua load EasyFarm", out var error);
            _ = Task.Run(ConnectAsync);
            return isSent ? null : error ?? "The command channel is unavailable.";
        }

        private async Task ConnectAsync()
        {
            try
            {
                for (var i = 0; i < ConnectAttempts && !_isConnected; i++)
                {
                    await Task.Delay(ConnectInterval, _cancellation.Token);
                    _input.TrySendString($"//easyfarm connect {Port} {Token}", out _);
                }
            }
            catch (OperationCanceledException)
            {
            }
        }

        private async Task ReceiveAsync()
        {
            while (!_cancellation.IsCancellationRequested)
            {
                try
                {
                    var datagram = await _listener.ReceiveAsync(_cancellation.Token);
                    Handle(datagram.Buffer);
                }
                catch (OperationCanceledException)
                {
                    return;
                }
                catch (ObjectDisposedException)
                {
                    return;
                }
                catch (SocketException)
                {
                    // Affects a single datagram only.
                }
            }
        }

        /// <summary>Handles one "EF1|token|kind|text" datagram.</summary>
        private void Handle(byte[] datagram)
        {
            var fields = Encoding.GetEncoding(1252).GetString(datagram).Split('|', 4);
            if (fields.Length != 4 || fields[0] != Protocol || fields[1] != Token) return;

            _isConnected = true;
            if (fields[2] != "C") return;

            ChatEntries.Enqueue(new ChatEntry
            {
                Text = EliteAPI.ChatTools.CleanChatLine(fields[3]),
                Timestamp = DateTime.Now
            });

            while (ChatEntries.Count > MaxEntries) ChatEntries.TryDequeue(out _);
        }

        public void Dispose()
        {
            if (_cancellation.IsCancellationRequested) return;
            _cancellation.Cancel();
            if (_isConnected) _input?.TrySendString("//easyfarm disconnect", out _);
            _listener.Dispose();
        }
    }
}
