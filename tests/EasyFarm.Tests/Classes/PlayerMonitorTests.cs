using System;
using System.Threading;
using System.Threading.Tasks;
using EasyFarm.Classes;
using EasyFarm.Tests.TestTypes.Mocks;
using MemoryAPI;
using MemoryAPI.Navigation;
using Xunit;

namespace EasyFarm.Tests.Classes
{
    public class PlayerMonitorTests
    {
        [Fact]
        public async Task StopWaitsForTheCurrentRead()
        {
            var mock = MockEliteAPI.Create();
            var player = new BlockingPlayer();
            var memory = new MockEliteAPIAdapter(mock) { Player = player };
            var sut = new PlayerMonitor(memory);

            sut.Start();
            Assert.True(player.IsReading.Wait(5000));

            var stop = Task.Run(sut.Stop);
            await Task.Delay(200);
            Assert.False(stop.IsCompleted);

            player.Continue.Set();
            Assert.True(await stop.WaitAsync(TimeSpan.FromSeconds(5)));
        }

        private class BlockingPlayer : MockPlayerTools, IPlayerTools
        {
            public ManualResetEventSlim IsReading { get; } = new ManualResetEventSlim();

            public ManualResetEventSlim Continue { get; } = new ManualResetEventSlim();

            Position IPlayerTools.Position
            {
                get
                {
                    IsReading.Set();
                    Continue.Wait();
                    return new Position();
                }
            }
        }
    }
}
