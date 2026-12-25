using System;
using EasyFarm.Classes;
using Xunit;

namespace EasyFarm.Tests.Classes
{
    public class CastMonitorTests
    {
        private TimeSpan _now = TimeSpan.Zero;

        [Fact]
        public void CastThatFillsTheBarCompletes()
        {
            var sut = CreateSut(seconds => seconds < 2 ? seconds * 50 : 100);
            Assert.True(sut.WaitForEnd());
        }

        [Fact]
        public void CastShortenedByFastCastCompletes()
        {
            // Finishes after one of two seconds and leaves the bar frozen at 50%.
            var sut = CreateSut(seconds => Math.Min(seconds, 1) * 50);
            Assert.True(sut.WaitForEnd());
        }

        [Fact]
        public void CastWhoseBarJumpsToTheEndWasInterrupted()
        {
            var sut = CreateSut(seconds => seconds < 1 ? seconds * 25 : 100);
            Assert.False(sut.WaitForEnd());
        }

        [Fact]
        public void SlowCastIsNotMistakenForAFrozenBar()
        {
            var sut = CreateSut(seconds => seconds < 20 ? seconds * 5 : 100);
            Assert.True(sut.WaitForEnd());
            Assert.True(_now >= TimeSpan.FromSeconds(20));
        }

        [Fact]
        public void IdleBarIsNotAStart()
        {
            Assert.False(CreateSut(_ => 100).WaitForStart(100, TimeSpan.FromMilliseconds(500)));
        }

        [Fact]
        public void FrozenBarOfPreviousCastIsNotAStart()
        {
            Assert.False(CreateSut(_ => 25).WaitForStart(25, TimeSpan.FromMilliseconds(500)));
        }

        [Fact]
        public void FrozenBarReturningToIdleIsNotAStart()
        {
            Assert.False(CreateSut(_ => 100).WaitForStart(25, TimeSpan.FromMilliseconds(500)));
        }

        [Fact]
        public void BarThatDropsIsAStart()
        {
            var sut = CreateSut(seconds => seconds < 0.3 ? 100 : 4);
            Assert.True(sut.WaitForStart(100, TimeSpan.FromMilliseconds(500)));
        }

        [Fact]
        public void CastThatEndsOnTheFirstPollCompletes()
        {
            // 90% when noticed, full at the next reading.
            var sut = CreateSut(seconds => seconds < 0.05 ? 90 : 100);
            Assert.True(sut.WaitForStart(100, TimeSpan.FromMilliseconds(500)));
            Assert.True(sut.WaitForEnd());
        }

        [Fact]
        public void CastThatEndsDuringADelayedPollCompletes()
        {
            // A two second cast noticed at 60%; the next reading comes a second late.
            _now = TimeSpan.FromSeconds(1.2);
            var sut = CreateSut(seconds => Math.Min(seconds * 50, 100), delay: 1000);
            Assert.True(sut.WaitForStart(100, TimeSpan.FromMilliseconds(500)));
            Assert.True(sut.WaitForEnd());
        }

        [Fact]
        public void CastThatEndsBeforeWaitForEndIsJudgedFromItsStart()
        {
            var sut = CreateSut(seconds => seconds < 0.1 ? 5 : 100);
            Assert.True(sut.WaitForStart(100, TimeSpan.FromMilliseconds(500)));
            _now = TimeSpan.FromMilliseconds(100);
            Assert.False(sut.WaitForEnd());
        }

        [Fact]
        public void CastInterruptedOnTheFirstPollIsInterrupted()
        {
            var sut = CreateSut(seconds => seconds < 0.05 ? 5 : 100);
            Assert.True(sut.WaitForStart(100, TimeSpan.FromMilliseconds(500)));
            Assert.False(sut.WaitForEnd());
        }

        [Fact]
        public void UnevenFirstReadingsDoNotMakeACastInterrupted()
        {
            // The bar moved one frame between two polls, which makes it look slower than it is.
            var sut = CreateSut(seconds => seconds < 0.05 ? 80 : seconds < 0.1 ? 81.7 : 100, delay: 320, delayAfter: 0.05);
            Assert.True(sut.WaitForStart(100, TimeSpan.FromMilliseconds(500)));
            Assert.True(sut.WaitForEnd());
        }

        [Fact]
        public void AStartIsNotReusedForTheNextCast()
        {
            var percent = 5.0;
            var sut = CreateSut(_ => percent);
            Assert.True(sut.WaitForStart(100, TimeSpan.FromMilliseconds(500)));
            percent = 100;
            Assert.False(sut.WaitForStart(5, TimeSpan.FromMilliseconds(500)));
            Assert.True(sut.WaitForEnd());
        }

        /// <param name="percentAt">Bar reading at a time in seconds.</param>
        /// <param name="delay">Extra milliseconds every pause takes, as when the computer is busy.</param>
        /// <param name="delayAfter">Time in seconds from which pauses take longer.</param>
        private CastMonitor CreateSut(Func<double, double> percentAt, int delay = 0, double delayAfter = 0)
        {
            return new CastMonitor(
                () => percentAt(_now.TotalSeconds),
                () => _now,
                milliseconds => _now += TimeSpan.FromMilliseconds(
                    milliseconds + (_now.TotalSeconds >= delayAfter ? delay : 0)));
        }
    }
}
