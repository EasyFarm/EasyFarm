using System;
using System.Threading;
using EasyFarm.Infrastructure;
using EasyFarm.States;
using EasyFarm.Tests.TestTypes;
using EasyFarm.Tests.TestTypes.Mocks;
using MemoryAPI;
using Xunit;

namespace EasyFarm.Tests.States
{
    [Collection("Session")]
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
            Assert.True(sut.Stop());

            // Both must already have happened when Stop returns.
            Assert.True(interrupted.IsSet);
            Assert.False(MockEliteAPI.Navigator.IsRunning);
        }

        [Fact]
        public void StopWaitsForAStateThatSwallowsTheFirstInterrupt()
        {
            var entered = new ManualResetEventSlim();
            var state = new FakeState(pass =>
            {
                MockEliteAPI.Navigator.IsRunning = true;
                entered.Set();
                try
                {
                    Thread.Sleep(Timeout.Infinite);
                }
                catch (ThreadInterruptedException)
                {
                    Thread.Sleep(Timeout.Infinite);
                }
            });
            var sut = new FiniteStateMachine(MockEliteAPI.AsMemoryApi(), new[] { state });

            sut.Start();
            Assert.True(entered.Wait(5000));

            Assert.True(sut.Stop());
            Assert.False(MockEliteAPI.Navigator.IsRunning);
        }

        [Fact]
        public void RestartWaitsForARunThatStoppedItself()
        {
            FiniteStateMachine sut = null;
            var active = 0;
            var overlapped = false;
            var hasStoppedItself = new ManualResetEventSlim();
            var restarted = new ManualResetEventSlim();
            var state = new FakeState(pass =>
            {
                if (Interlocked.Increment(ref active) > 1) overlapped = true;
                if (pass == 1)
                {
                    Assert.False(sut.Stop());
                    hasStoppedItself.Set();
                    Thread.Sleep(200);
                }
                else
                {
                    MockEliteAPI.Navigator.IsRunning = true;
                    restarted.Set();
                }

                Interlocked.Decrement(ref active);
            });
            sut = new FiniteStateMachine(MockEliteAPI.AsMemoryApi(), new[] { state });

            sut.Start();
            Assert.True(hasStoppedItself.Wait(5000));
            Assert.True(sut.Start());

            // The old run's cleanup must not release the keys of the new one.
            Assert.True(restarted.Wait(5000));
            Thread.Sleep(300);
            Assert.True(MockEliteAPI.Navigator.IsRunning);
            Assert.False(overlapped);
            Assert.True(sut.Stop());
        }

        [Fact]
        public void NothingIsRestartedOrDetachedWhileAThreadIsStuck()
        {
            var entered = new ManualResetEventSlim();
            var isStuck = true;
            var state = new FakeState(pass =>
            {
                entered.Set();
                while (Volatile.Read(ref isStuck)) Thread.SpinWait(1000);
            });
            var memory = new DisposableMemory(MockEliteAPI);
            var sut = new FiniteStateMachine(memory, new[] { state }) { StopTimeout = TimeSpan.FromMilliseconds(600) };

            try
            {
                sut.Start();
                Assert.True(entered.Wait(5000));
                Assert.False(sut.Start());
                Assert.Equal(1, state.Passes);

                Session.Close(memory, new GameEngine(memory, sut));
                Assert.False(memory.IsDisposed);
            }
            finally
            {
                Volatile.Write(ref isStuck, false);
            }

            Assert.True(SpinWait.SpinUntil(sut.Stop, 5000));
            Session.Close(memory, new GameEngine(memory, sut));
            Assert.True(memory.IsDisposed);
        }

        private class DisposableMemory : MockEliteAPIAdapter, IDisposable
        {
            public DisposableMemory(MockEliteAPI mock) : base(mock)
            {
            }

            public bool IsDisposed { get; private set; }

            public void Dispose()
            {
                IsDisposed = true;
            }
        }

        private class Session : ViewModelBase
        {
            public static void Close(IMemoryAPI memory, GameEngine engine)
            {
                FFACE = memory;
                GameEngine = engine;
                CloseSession();
            }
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
