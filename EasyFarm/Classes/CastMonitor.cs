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

        private static readonly TimeSpan FrozenAfter = TimeSpan.FromMilliseconds(500);
        private static readonly TimeSpan MaximumCastTime = TimeSpan.FromSeconds(60);

        /// <summary>Time the character needs after a cast before it can act again.</summary>
        private static readonly TimeSpan RecoveryTime = TimeSpan.FromSeconds(2);

        private readonly Func<double> _readPercent;
        private readonly Func<TimeSpan> _clock;
        private readonly Action<int> _pause;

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

            do
            {
                var current = _readPercent();
                if (current < IdlePercent && Math.Abs(current - previous) > MinimumChange) return true;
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
            var startTime = _clock();
            var startPercent = _readPercent();
            var lastTime = startTime;
            var lastPercent = startPercent;

            while (_clock() - startTime < MaximumCastTime)
            {
                _pause(PollMilliseconds);

                var now = _clock();
                var current = _readPercent();

                if (current >= IdlePercent)
                {
                    // Did the bar fill up on its own, or jump to the end?
                    var elapsed = (lastTime - startTime).TotalSeconds;
                    var speed = elapsed > 0 ? (lastPercent - startPercent) / elapsed : 0;
                    var expected = lastPercent + speed * (now - lastTime).TotalSeconds;
                    Recover(TimeSpan.Zero);
                    return expected >= IdlePercent - Tolerance;
                }

                if (Math.Abs(current - lastPercent) > MinimumChange)
                {
                    lastPercent = current;
                    lastTime = now;
                }
                else if (now - lastTime >= FrozenAfter)
                {
                    Recover(now - lastTime);
                    return true;
                }
            }

            return false;
        }

        private void Recover(TimeSpan alreadyWaited)
        {
            var remaining = RecoveryTime - alreadyWaited;
            if (remaining > TimeSpan.Zero) _pause((int)remaining.TotalMilliseconds);
        }
    }
}
