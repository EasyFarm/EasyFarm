using System;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using MemoryAPI.Chat;
using Xunit;

namespace EasyFarm.Tests.Memory
{
    public class ChatFeedTests : IDisposable
    {
        private readonly ChatFeed _sut = new ChatFeed(null);
        private readonly UdpClient _addon = new UdpClient();

        public ChatFeedTests()
        {
            _sut.Start();
        }

        [Fact]
        public void ChatLineFromAddonIsQueued()
        {
            Send($"EF1|{_sut.Token}|C|Unable to see the Mandragora | really.");

            Assert.True(SpinWait.SpinUntil(() => _sut.ChatEntries.Count == 1, 5000));
            var entry = _sut.ChatEntries.Single();
            Assert.Equal("Unable to see the Mandragora | really.", entry.Text);
            Assert.True(DateTime.Now - entry.Timestamp < TimeSpan.FromSeconds(10));
            Assert.True(_sut.IsConnected);
        }

        [Fact]
        public void InvalidDatagramsAreIgnored()
        {
            Send("");
            Send("garbage");
            Send("EF1|wrong token|C|spoofed");
            Send($"XX1|{_sut.Token}|C|other protocol");
            Send($"EF1|{_sut.Token}|H|");
            Send($"EF1|{_sut.Token}|C|valid");

            Assert.True(SpinWait.SpinUntil(() => _sut.ChatEntries.Count > 0, 5000));
            Assert.Equal("valid", Assert.Single(_sut.ChatEntries).Text);
        }

        [Fact]
        public void OnlyTheNewestLinesAreKept()
        {
            for (var i = 0; i < 600; i++)
            {
                Send($"EF1|{_sut.Token}|C|{i}");
                if (i % 20 == 0) Thread.Sleep(1);
            }

            Assert.True(SpinWait.SpinUntil(() => _sut.ChatEntries.LastOrDefault()?.Text == "599", 5000));
            Assert.InRange(_sut.ChatEntries.Count, 1, 500);
        }

        private void Send(string datagram)
        {
            var bytes = Encoding.ASCII.GetBytes(datagram);
            _addon.Send(bytes, bytes.Length, new IPEndPoint(IPAddress.Loopback, _sut.Port));
        }

        public void Dispose()
        {
            _sut.Dispose();
            _addon.Dispose();
        }
    }
}
