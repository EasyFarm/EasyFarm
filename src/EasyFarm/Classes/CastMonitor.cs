using System;
using System.Diagnostics;

namespace EasyFarm.Classes
{
    /// <summary>
    /// Follows a cast through the client's cast bar.
    /// </summary>
    /// <remarks>
    /// The bar reads 100 when idle and fills from 0 at the spell's base cast time. A cast
    /// shortened by fast cast finishes early, which leaves the bar frozen part way; an
    /// interrupted cast makes it jump straight to 100.
    /// </remarks>
    public class CastMonitor
    {
        private const double IdlePercent = 99.5;
        private const double Tolerance = 5;
        private const double MinimumChange = 0.01;
        private const int PollMilliseconds = 50;

        /// <summary>Percent per second. The shortest base cast time of any spell is half a second.</summary>
        private const double MaximumSpeed = 200;

        /// <summary>The bar moves once per game frame, so its speed cannot be measured over less than this.</summary>
        private static readonly TimeSpan MinimumSampleTime = TimeSpan.FromMilliseconds(200);

        private static readonly TimeSpan FrozenAfter = TimeSpan.FromMilliseconds(500);
        private static readonly TimeSpan MaximumCastTime = TimeSpan.FromSeconds(60);

        /// <summary>Time the character needs after a cast before it can act again.</summary>
        private static readonly TimeSpan RecoveryTime = TimeSpan.FromSeconds(2);

        private readonly Func<double> _readPercent;
        private readonly Func<TimeSpan> _clock;
        private readonly Action<int> _pause;

        private Sample _start;

        public CastMonitor(Func<double> readPercent, Func<TimeSpan> clock = null, Action<int> pause = null)
        {
            var stopwatch = Stopwatch.StartNew();
            _readPercent = readPercent;
            _clock = clock ?? (() => stopwatch.Elapsed);
            _pause = pause ?? TimeWaiter.Pause;
        }

        /// <summary>
        /// Waits for the bar to start filling.
        /// </summary>
        /// <param name="previous">Reading taken before the command was sent; may be a bar still
        /// frozen by the previous cast.</param>
        /// <param name="timeout"></param>
        public bool WaitForStart(double previous, TimeSpan timeout)
        {
            var deadline = _clock() + timeout;
            _start = null;

            do
            {
                var current = TakeSample();
                if (current.Percent < IdlePercent && Math.Abs(current.Percent - previous) > MinimumChange)
                {
                    _start = current;
                    return true;
                }

                _pause(PollMilliseconds);
            } while (_clock() < deadline);

            return false;
        }

        /// <summary>
        /// Waits for a started cast to end and for the character to recover from it.
        /// </summary>
        /// <returns>True when the cast completed, false when it was interrupted.</returns>
        public bool WaitForEnd()
        {
            // The bar may already have ended, so start from the reading that showed the cast.
            var start = _start ?? TakeSample();
            var last = start;

            while (_clock() - start.Time < MaximumCastTime)
            {
                _pause(PollMilliseconds);

                var current = TakeSample();

                if (current.Percent >= IdlePercent)
                {
                    Recover(TimeSpan.Zero);
                    return CouldHaveFilled(start, last, current.Time);
                }

                if (Math.Abs(current.Percent - last.Percent) > MinimumChange)
                {
                    last = current;
                }
                else if (current.Time - last.Time >= FrozenAfter)
                {
                    Recover(current.Time - last.Time);
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Tells a bar that filled up on its own from one that jumped to the end. Without enough readings to
        /// measure the speed, only a jump that no spell is fast enough for counts as an interruption.
        /// </summary>
        private static bool CouldHaveFilled(Sample start, Sample last, TimeSpan end)
        {
            var measured = last.Time - start.Time;
            var speed = measured >= MinimumSampleTime
                ? (last.Percent - start.Percent) / measured.TotalSeconds
                : MaximumSpeed;
            var expected = last.Percent + speed * (end - last.Time).TotalSeconds;
            return expected >= IdlePercent - Tolerance;
        }

        private Sample TakeSample()
        {
            var percent = _readPercent();
            return new Sample(percent, _clock());
        }

        private void Recover(TimeSpan alreadyWaited)
        {
            var remaining = RecoveryTime - alreadyWaited;
            if (remaining > TimeSpan.Zero) _pause((int)remaining.TotalMilliseconds);
        }

        private sealed class Sample
        {
            public Sample(double percent, TimeSpan time)
            {
                Percent = percent;
                Time = time;
            }

            public double Percent { get; }

            public TimeSpan Time { get; }
        }
    }
}
