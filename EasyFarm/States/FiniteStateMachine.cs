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
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using EasyFarm.Classes;
using EasyFarm.Logging;
using EasyFarm.UserSettings;
using EasyFarm.ViewModels;
using MemoryAPI;

namespace EasyFarm.States
{
    public class FiniteStateMachine
    {
        /// <summary>
        /// How many passes in a row may fail before the machine gives up. A single failure is
        /// normal: the user can edit a list in the UI while a state is reading it.
        /// </summary>
        private const int MaxConsecutiveFailures = 10;

        private readonly TypeCache<bool> _cache = new TypeCache<bool>();
        private readonly IMemoryAPI _fface;
        private readonly List<IState> _states = new List<IState>();
        private CancellationTokenSource _cancellation;
        private Thread _thread;

        /// <summary>Guards <see cref="_isEnding"/>, so that no interrupt is sent once cleanup has begun.</summary>
        private readonly object _interruptLock = new object();
        private bool _isEnding;

        /// <summary>
        /// How long <see cref="Stop"/> waits. An interrupt cannot end a call into the game, which itself gives up
        /// after five seconds, so this has to be longer.
        /// </summary>
        public TimeSpan StopTimeout { get; set; } = TimeSpan.FromSeconds(10);

        /// <summary>
        /// Creates a state machine which runs only the given states.
        /// </summary>
        public FiniteStateMachine(IMemoryAPI fface, IEnumerable<IState> states)
        {
            _fface = fface;
            _states.AddRange(states);
        }

        public FiniteStateMachine(IMemoryAPI fface)
        {
            _fface = fface;
            var stateMemory = new StateMemory(fface);

            //Create the states
            AddState(new DeadState(stateMemory) {Priority = 7});
            AddState(new ZoneState(stateMemory) {Priority = 7});
            AddState(new SetTargetState(stateMemory) {Priority = 7});
            AddState(new SetFightingState(stateMemory) {Priority = 7});
            AddState(new FollowState(stateMemory) {Priority = 5});
            AddState(new RestState(stateMemory) {Priority = 2});
            AddState(new SummonTrustsState(stateMemory) {Priority = 6});
            AddState(new ApproachState(stateMemory) {Priority = 0});
            AddState(new BattleState(stateMemory) {Priority = 3});
            AddState(new WeaponskillState(stateMemory) {Priority = 2});
            AddState(new PullState(stateMemory) {Priority = 4});
            AddState(new StartState(stateMemory) {Priority = 5});
            AddState(new TravelState(stateMemory) {Priority = 1});
            AddState(new HealingState(stateMemory) {Priority = 2});
            AddState(new EndState(stateMemory) {Priority = 3});
            AddState(new StartEngineState(stateMemory) {Priority = Constants.MaxPriority});

            _states.ForEach(x => x.Enabled = true);
        }

        private void AddState(IState component)
        {
            _states.Add(component);
        }

        /// <summary>
        /// Starts the machine once the previous run has ended.
        /// </summary>
        /// <returns>False when the previous run is still going, in which case nothing is started.</returns>
        public bool Start()
        {
            if (!Stop()) return false;
            ReEnableStartState();
            _isEnding = false;

            _cancellation = new CancellationTokenSource();
            var token = _cancellation.Token;
            _thread = new Thread(() => Run(token)) { IsBackground = true, Name = "EasyFarm state machine" };
            _thread.Start();
            return true;
        }

        private void ReEnableStartState()
        {
            var startEngineState = _states.FirstOrDefault(x => x.GetType() == typeof(StartEngineState));
            if (startEngineState != null) startEngineState.Enabled = true;
        }

        /// <summary>
        /// Stops the machine and waits until its thread has released the keys and ended.
        /// </summary>
        /// <returns>
        /// True when the thread has ended. False when it did not end in time, or when a state stops the machine it
        /// runs on; the game must not be detached from until a later call returns true.
        /// </returns>
        public bool Stop()
        {
            var thread = _thread;
            if (thread == null) return true;

            _cancellation.Cancel();

            // A state may stop the machine itself (see DeadState). It then ends with the current pass.
            if (thread == Thread.CurrentThread) return false;

            var waited = Stopwatch.StartNew();
            var hasEnded = thread.Join(500);
            while (!hasEnded && waited.Elapsed < StopTimeout)
            {
                // Movement and casting block for seconds; do not wait for them.
                Interrupt(thread);
                hasEnded = thread.Join(100);
            }

            if (!hasEnded)
            {
                Logger.Log(new LogEntry(LoggingEventType.Warning, "FSM thread did not stop in time"));
                return false;
            }

            _thread = null;
            return true;
        }

        private void Interrupt(Thread thread)
        {
            lock (_interruptLock)
            {
                if (!_isEnding) thread.Interrupt();
            }
        }

        /// <summary>
        /// Shields the cleanup from interrupts: none are sent any more, and one still pending is used up.
        /// </summary>
        private void BeginCleanup()
        {
            var isShielded = false;
            while (!isShielded)
            {
                try
                {
                    lock (_interruptLock) _isEnding = true;
                    Thread.Sleep(1);
                    isShielded = true;
                }
                catch (ThreadInterruptedException)
                {
                    // Go round again.
                }
            }
        }

        private void Run(CancellationToken token)
        {
            try
            {
                try
                {
                    RunStateMachine(token);
                }
                finally
                {
                    BeginCleanup();
                }
            }
            catch (ThreadInterruptedException ex)
            {
                Logger.Log(new LogEntry(LoggingEventType.Information, "FSM thread interrupted", ex));
            }
            catch (OperationCanceledException ex)
            {
                Logger.Log(new LogEntry(LoggingEventType.Information, "FSM thread cancelled", ex));
            }
            catch (Exception ex) when (token.IsCancellationRequested)
            {
                // Already stopped, so there is nothing to pause.
                Logger.Log(new LogEntry(LoggingEventType.Information, "FSM thread failed while stopping", ex));
            }
            catch (Exception ex)
            {
                Logger.Log(new LogEntry(LoggingEventType.Error, "FSM error", ex));
                AppServices.SendPauseEvent();
                LogViewModel.Write("An error has occurred: please check the log file for more information");
                AppServices.InformUser("An error occurred!");
            }
            finally
            {
                // Release the movement keys.
                _fface.Navigator.Reset();
            }
        }

        private void RunStateMachine(CancellationToken token)
        {
            var failures = 0;
            string reportedReason = null;

            while (true)
            {
                try
                {
                    RunStates(token);
                    failures = 0;
                    reportedReason = null;
                }
                catch (GameStateUnavailableException ex)
                {
                    if (ex.Message != reportedReason) LogViewModel.Write("Waiting: " + ex.Message);
                    reportedReason = ex.Message;

                    // Zoning or logging in: stand still until the game is readable again.
                    _fface.Navigator.Reset();
                }
                catch (InvalidOperationException ex) when (++failures < MaxConsecutiveFailures)
                {
                    _fface.Navigator.Reset();
                    Logger.Log(new LogEntry(LoggingEventType.Warning, "FSM pass failed; retrying", ex));
                }

                token.ThrowIfCancellationRequested();
                TimeWaiter.Pause(250);
            }

            // ReSharper disable once FunctionNeverReturns
        }

        private void RunStates(CancellationToken token)
        {
            // Sort the List, States may have updated Priorities.
            _states.Sort();

            // Find a State that says it needs to run.
            foreach (var mc in _states.Where(x => x.Enabled).ToList())
            {
                token.ThrowIfCancellationRequested();

                var isRunnable = mc.Check();

                // Run last state's exits method.
                if (_cache[mc] != isRunnable)
                {
                    if (isRunnable) mc.Enter();
                    else mc.Exit();
                    _cache[mc] = isRunnable;
                }

                if (isRunnable) mc.Run();
            }
        }
    }
}
