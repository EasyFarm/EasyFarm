using System;
using System.Threading;
using EasyFarm.States;
using EasyFarm.Tests.TestTypes;
using MemoryAPI;
using Xunit;

namespace EasyFarm.Tests.States
{
    public class FiniteStateMachineTests : AbstractTestBase
    {
        [Fact]
        public void KeepsRunningWhileTheGameIsUnreadable()
        {
            var passes = Run(pass => { if (pass <= 50) throw new GameStateUnavailableException("zoning"); }, until: 60);
            Assert.True(passes >= 60);
        }

        [Fact]
        public void SurvivesACollectionEditedDuringAPass()
        {
            var passes = Run(pass => { if (pass % 2 == 0) throw new InvalidOperationException("modified"); }, until: 60);
            Assert.True(passes >= 60);
        }

        [Fact]
        public void GivesUpWhenEveryPassFails()
        {
            var passes = Run(pass => throw new InvalidOperationException("broken"), until: 60);
            Assert.Equal(10, passes);
        }

        [Fact]
        public void StateCanStopTheMachineItRunsOn()
        {
            FiniteStateMachine sut = null;
            var state = new FakeState(pass => sut.Stop());
            sut = new FiniteStateMachine(MockEliteAPI.AsMemoryApi(), new[] { state });

            sut.Start();

            Assert.True(SpinWait.SpinUntil(() => state.Passes == 1, 5000));
            Thread.Sleep(100);
            Assert.Equal(1, state.Passes);
        }

        [Fact]
        public void StopInterruptsABlockedStateAndReleasesTheKeys()
        {
            var entered = new ManualResetEventSlim();
            var interrupted = new ManualResetEventSlim();
            var state = new FakeState(pass =>
            {
                MockEliteAPI.Navigator.IsRunning = true;
                entered.Set();
                try
                {
                    Thread.Sleep(Timeout.Infinite);
                }
                finally
                {
                    interrupted.Set();
                }
            });
            var sut = new FiniteStateMachine(MockEliteAPI.AsMemoryApi(), new[] { state });

            sut.Start();
            Assert.True(entered.Wait(5000));
            sut.Stop();

            Assert.True(interrupted.Wait(5000));
            Assert.True(SpinWait.SpinUntil(() => !MockEliteAPI.Navigator.IsRunning, 5000));
        }

        private int Run(Action<int> onPass, int until)
        {
            var state = new FakeState(onPass);
            var sut = new FiniteStateMachine(MockEliteAPI.AsMemoryApi(), new[] { state });
            sut.Start();
            SpinWait.SpinUntil(() => state.Passes >= until, 1000);
            sut.Stop();
            return state.Passes;
        }

        private class FakeState : BaseState
        {
            private readonly Action<int> _onPass;
            private int _passes;

            public FakeState(Action<int> onPass)
            {
                _onPass = onPass;
                Enabled = true;
            }

            public int Passes => Volatile.Read(ref _passes);

            public override bool Check()
            {
                _onPass(Interlocked.Increment(ref _passes));
                return false;
            }
        }
    }
}
