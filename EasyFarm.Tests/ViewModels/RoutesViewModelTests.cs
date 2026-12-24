using System;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Windows.Threading;
using EasyFarm.Classes;
using EasyFarm.Tests.TestTypes.Mocks;
using EasyFarm.UserSettings;
using EasyFarm.ViewModels;
using MemoryAPI;
using MemoryAPI.Navigation;
using Xunit;

namespace EasyFarm.Tests.ViewModels
{
    [Collection("Session")]
    public class RoutesViewModelTests
    {
        [Fact]
        public void RecordedPositionsAreAddedToTheRoute()
        {
            RunOnUiThread(() =>
            {
                var sut = new TestRoutes();
                var player = new WalkingPlayer();
                sut.Attach(new DisposableMemory(player));
                sut.RecordCommand.Execute(null);

                player.WaitForReads(3);
                Pump();

                Assert.NotEmpty(sut.Route);
            });
        }

        [Fact]
        public void PositionsWaitingForTheUiThreadAreNotAddedToTheNextRoute()
        {
            RunOnUiThread(() =>
            {
                var sut = new TestRoutes();
                var player = new WalkingPlayer();
                sut.Attach(new DisposableMemory(player));
                sut.RecordCommand.Execute(null);

                // The UI thread is busy here, so the first positions are still waiting for it.
                player.WaitForReads(3);
                TestRoutes.CloseSession();
                sut.Attach(new DisposableMemory(new WalkingPlayer()));
                sut.RecordCommand.Execute(null);
                TestRoutes.Recorder.Interval = 60000;
                Pump();

                Assert.Empty(sut.Route);
            });
        }

        [Fact]
        public void TheGameIsNotDetachedWhileAPositionIsBeingRead()
        {
            RunOnUiThread(() =>
            {
                var sut = new TestRoutes();
                var player = new WalkingPlayer();
                var memory = new DisposableMemory(player);
                sut.Attach(memory);
                player.Continue.Reset();
                sut.RecordCommand.Execute(null);
                player.WaitForReads(1);

                TestRoutes.Recorder.StopTimeout = TimeSpan.FromMilliseconds(100);
                TestRoutes.CloseSession();
                var wasDisposed = memory.IsDisposed;
                player.Continue.Set();

                Assert.False(wasDisposed);
            });
        }

        private static void Pump()
        {
            Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
        }

        private static void RunOnUiThread(Action test)
        {
            ExceptionDispatchInfo failure = null;
            var thread = new Thread(() =>
            {
                var zone = Config.Instance.Route.Zone;
                try
                {
                    Config.Instance.Route.Waypoints.Clear();
                    test();
                }
                catch (Exception ex)
                {
                    failure = ExceptionDispatchInfo.Capture(ex);
                }
                finally
                {
                    TestRoutes.CloseSession();
                    Config.Instance.Route.Waypoints.Clear();
                    Config.Instance.Route.Zone = zone;
                    Dispatcher.CurrentDispatcher.InvokeShutdown();
                }
            }) { IsBackground = true };
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();

            Assert.True(thread.Join(30000), "The UI thread is deadlocked.");
            failure?.Throw();
        }

        private class TestRoutes : RoutesViewModel
        {
            public TestRoutes()
            {
                var dispatcher = Dispatcher.CurrentDispatcher;
                DispatcherFactory = () => dispatcher;
            }

            public static PathRecorder Recorder => PathRecorder;

            public void Attach(IMemoryAPI memory)
            {
                FFACE = memory;
                PathRecorder = new PathRecorder(memory) { Interval = 10 };
            }
        }

        private class DisposableMemory : MockEliteAPIAdapter, IDisposable
        {
            public DisposableMemory(IPlayerTools player) : base(MockEliteAPI.Create())
            {
                Player = player;
            }

            public bool IsDisposed { get; private set; }

            public void Dispose()
            {
                IsDisposed = true;
            }
        }

        private class WalkingPlayer : MockPlayerTools, IPlayerTools
        {
            private int _reads;

            public ManualResetEventSlim Continue { get; } = new ManualResetEventSlim(true);

            Position IPlayerTools.Position
            {
                get
                {
                    var read = Interlocked.Increment(ref _reads);
                    Continue.Wait();
                    return new Position { X = read };
                }
            }

            public void WaitForReads(int count)
            {
                Assert.True(SpinWait.SpinUntil(() => Volatile.Read(ref _reads) >= count, 5000));
            }
        }
    }
}
