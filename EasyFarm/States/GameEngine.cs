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

using EasyFarm.Classes;
using EasyFarm.UserSettings;
using MemoryAPI;

namespace EasyFarm.States
{
    /// <summary>
    ///     Controls whether or not the bot should run. Basically anything that can pause or resume the
    ///     bot's engine should be here.
    /// </summary>
    public class GameEngine
    {
        /// <summary>
        ///     Provides information about game data.
        /// </summary>
        private readonly IMemoryAPI _fface;

        private readonly PlayerMonitor _playerMonitor;

        /// <summary>
        ///     The engine that controls player actions.
        /// </summary>
        private readonly FiniteStateMachine _stateMachine;

        /// <summary>
        ///     Tells us whether the bot is working or not.
        /// </summary>
        public bool IsWorking;

        public GameEngine(IMemoryAPI fface) : this(fface, new FiniteStateMachine(fface))
        {
        }

        public GameEngine(IMemoryAPI fface, FiniteStateMachine stateMachine)
        {
            _fface = fface;
            _stateMachine = stateMachine;
            _playerMonitor = new PlayerMonitor(fface);
        }

        /// <summary>
        ///     Start the bot up
        /// </summary>
        public bool Start()
        {
            var route = Config.Instance.Route;
            var isPathReachable = !route.IsPathSet || route.IsPathUnreachable(_fface);

            if (isPathReachable)
            {
                // A run that is still ending could otherwise stop the new one.
                if (!Stop())
                {
                    AppServices.InformUser("Still stopping. Please try again in a moment.");
                    return false;
                }

                IsWorking = true;
                // The machine may stop the engine right away, which must include the monitor.
                _playerMonitor.Start();
                _stateMachine.Start();
                return true;
            }

            AppServices.InformUser("The route is not reachable");
            return false;
        }

        /// <summary>
        ///     Stop the bot from going any further and wait for its threads to end.
        /// </summary>
        /// <returns>True when nothing uses the game any more, false when a thread is still ending.</returns>
        public bool Stop()
        {
            IsWorking = false;
            var hasMachineEnded = _stateMachine.Stop();
            var hasMonitorEnded = _playerMonitor.Stop();
            return hasMachineEnded && hasMonitorEnded;
        }
    }
}