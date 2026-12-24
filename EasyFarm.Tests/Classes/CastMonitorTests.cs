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

        private CastMonitor CreateSut(Func<double, double> percentAt)
        {
            return new CastMonitor(
                () => percentAt(_now.TotalSeconds),
                () => _now,
                milliseconds => _now += TimeSpan.FromMilliseconds(milliseconds));
        }
    }
}
