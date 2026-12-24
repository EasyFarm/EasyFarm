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
using CommunityToolkit.Mvvm.ComponentModel;
using EasyFarm.Classes;
using EasyFarm.Logging;
using EasyFarm.Parsing;
using EasyFarm.Persistence;
using EasyFarm.States;
using EasyFarm.UserSettings;
using EasyFarm.ViewModels;
using MemoryAPI;

namespace EasyFarm.Infrastructure
{
    public class ViewModelBase : ObservableObject, IViewModel
    {
        /// <summary>
        ///     Global game engine controlling the player.
        /// </summary>
        protected static GameEngine GameEngine { get; set; }

        /// <summary>
        ///     Solo game instance for current player.
        /// </summary>
        public static IMemoryAPI FFACE { get; set; }

        /// <summary>
        ///     View Model name for header in tab control item.
        /// </summary>
        public string ViewName { get; set; }

        /// <summary>
        /// Path record to let users record waypoint paths
        /// </summary>
        protected static PathRecorder PathRecorder { get; set; }

        public static AbilityService AbilityService { get; set; } = new AbilityService(null);

        /// <summary>
        /// Settings file of the attached character, remembered so that it can still be saved after the
        /// game has been closed. Null when the character's name is unknown.
        /// </summary>
        private static CharacterProfile _profile;

        /// <summary>
        /// Attach to a game session, replacing the current one.
        /// </summary>
        /// <param name="fface"></param>
        public static void SetSession(IMemoryAPI fface)
        {
            if (fface == null) return;

            CloseSession();

            FFACE = fface;

            // Not earlier: closing a session of the same client would disconnect this one.
            FFACE.Connect();

            // Create a new game engine to control our character. 
            GameEngine = new GameEngine(FFACE);

            // Create path record for navigation
            PathRecorder = new PathRecorder(FFACE);

            AbilityService = new AbilityService(FFACE);

            // Not before this point: closing the session saves to the profile, even if it was never loaded.
            var name = FFACE.Player?.Name;
            _profile = string.IsNullOrWhiteSpace(name) ? null : new CharacterProfile($"{name}.eup");
            AutoLoadSettings();
            AppServices.SendSessionChanged();
        }

        /// <summary>
        /// Stop controlling the current character, save its settings and detach from the game.
        /// </summary>
        public static void CloseSession()
        {
            if (FFACE == null) return;

            var engine = GameEngine;
            GameEngine = null;

            var wasWorking = engine?.IsWorking == true;
            var hasStopped = engine?.Stop() ?? true;
            if (wasWorking) AppServices.SendPauseEvent();
            hasStopped &= PathRecorder?.Stop() ?? true;
            _profile?.Save(Config.Instance);

            if (hasStopped)
            {
                (FFACE as IDisposable)?.Dispose();
            }
            else
            {
                // Leaking the connection is harmless; taking it away from a running thread is not.
                Logger.Log(new LogEntry(LoggingEventType.Warning, "The bot or the route recorder did not stop in time; the game connection stays open"));
            }

            FFACE = null;
            PathRecorder = null;
            _profile = null;
        }

        private static void AutoLoadSettings()
        {
            if (_profile == null) return;

            var previous = Config.Instance;
            var isUsable = _profile.TryLoad(config =>
            {
                Config.Instance = config;
                AppServices.SendConfigLoaded();
            });

            if (isUsable) return;

            if (Config.Instance != previous)
            {
                Config.Instance = previous;
                AppServices.SendConfigLoaded();
            }

            AppServices.InformUser("Failed to load settings.");
            LogViewModel.Write(_profile.CanSave
                ? $"Could not read {_profile.FileName}. A copy was kept as {_profile.BackupFileName}."
                : $"Could not read or back up {_profile.FileName}. Settings will not be saved automatically for this character.");
        }
    }
}
