// ///////////////////////////////////////////////////////////////////
// This file is a part of EasyFarm for Final Fantasy XI
// Copyright (C) 2013-2017 Mykezero
// 
// EasyFarm is free software: you can redistribute it and/or modify
// it under the terms of the GNU General Public License as published by
// the Free Software Foundation, either version 3 of the License, or
// (at your option) any later version.
// 
// EasyFarm is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of
// MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
// GNU General Public License for more details.
// 
// You should have received a copy of the GNU General Public License
// If not, see <http://www.gnu.org/licenses/>.
// ///////////////////////////////////////////////////////////////////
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
    public class PathRecorderTest
    {
        [Fact]
        public void AddNewPositionWithPositionWillRecordIt()
        {
            Position expected = new Position {H = 1, X = 1, Y = 1, Z = 1};
            Position result = null;

            var recorder = new PathRecorder(null);

            recorder.OnPositionAdded += (_, actual) => result = actual;
            recorder.AddNewPosition(expected);

            Assert.Equal(expected, result);
        }

        [Fact]
        public async Task StopWaitsForTheCurrentReadAndDropsItsPosition()
        {
            var player = new BlockingPlayer();
            var added = 0;
            var sut = CreateRecorder(player);
            sut.OnPositionAdded += (_, _) => Interlocked.Increment(ref added);

            sut.Start();
            Assert.True(player.IsReading.Wait(5000));

            var stop = Task.Run(sut.Stop);
            await Task.Delay(200);
            Assert.False(stop.IsCompleted);

            player.Continue.Set();
            Assert.True(await stop.WaitAsync(TimeSpan.FromSeconds(5)));
            Assert.Equal(0, Volatile.Read(ref added));
        }

        [Fact]
        public void StopReportsAReadThatDoesNotEnd()
        {
            var player = new BlockingPlayer();
            var sut = CreateRecorder(player);
            sut.StopTimeout = TimeSpan.FromMilliseconds(100);

            sut.Start();
            Assert.True(player.IsReading.Wait(5000));
            Assert.False(sut.Stop());

            player.Continue.Set();
            Assert.True(SpinWait.SpinUntil(sut.Stop, 5000));
        }

        private static PathRecorder CreateRecorder(IPlayerTools player)
        {
            var memory = new MockEliteAPIAdapter(MockEliteAPI.Create()) { Player = player };
            return new PathRecorder(memory) { Interval = 10 };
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
                    return new Position { X = 1 };
                }
            }
        }
    }
}
