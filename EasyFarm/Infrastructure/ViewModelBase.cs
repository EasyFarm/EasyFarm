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
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using EasyFarm.Classes;
using EasyFarm.Logging;
using EasyFarm.Parsing;
using EasyFarm.Persistence;
using EasyFarm.States;
using EasyFarm.UserSettings;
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
        /// Name of the attached character, remembered so that its settings can still be saved
        /// after the game has been closed.
        /// </summary>
        private static string _characterName;

        /// <summary>
        /// Attach to a game session, replacing the current one.
        /// </summary>
        /// <param name="fface"></param>
        public static void SetSession(IMemoryAPI fface)
        {
            if (fface == null) return;

            CloseSession();

            FFACE = fface;
            _characterName = fface.Player?.Name;

            // Create a new game engine to control our character. 
            GameEngine = new GameEngine(FFACE);

            // Create path record for navigation
            PathRecorder = new PathRecorder(FFACE);

            AbilityService = new AbilityService(FFACE);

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
            PathRecorder?.Stop();
            AutoSaveSettings();

            if (hasStopped)
            {
                (FFACE as IDisposable)?.Dispose();
            }
            else
            {
                // Leaking the connection is harmless; taking it away from a running thread is not.
                Logger.Log(new LogEntry(LoggingEventType.Warning, "The bot did not stop in time; the game connection stays open"));
            }

            FFACE = null;
            PathRecorder = null;
            _characterName = null;
        }

        private static string SettingsFileName =>
            string.IsNullOrWhiteSpace(_characterName) ? null : $"{_characterName}.eup";

        private static void AutoSaveSettings()
        {
            var fileName = SettingsFileName;
            if (fileName == null) return;

            try
            {
                new Persister().Serialize(fileName, Config.Instance);
            }
            catch (Exception ex)
            {
                Logger.Log(new LogEntry(LoggingEventType.Error, "Failed to save the character's settings", ex));
            }
        }

        private static void AutoLoadSettings()
        {
            var fileName = SettingsFileName;
            if (fileName == null || !File.Exists(fileName)) return;

            try
            {
                Config.Instance = new Persister().Deserialize<Config>(fileName);
                AppServices.SendConfigLoaded();
            }
            catch (Exception ex)
            {
                // Closing the session writes this file again, so keep the unreadable original.
                File.Copy(fileName, fileName + ".bad", true);
                Logger.Log(new LogEntry(LoggingEventType.Error, "Failed to load the character's settings", ex));
                AppServices.InformUser("Failed to load settings.");
            }
        }
    }
}
