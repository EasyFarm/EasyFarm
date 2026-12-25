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
using EasyFarm.Infrastructure;
using EasyFarm.Logging;
using EasyFarm.Persistence;
using EasyFarm.UserSettings;
using CommunityToolkit.Mvvm.Input;
using System;
using System.Threading.Tasks;
using System.Windows.Input;
using EasyFarm.Handlers;
using MahApps.Metro.Controls;
using Application = System.Windows.Application;

namespace EasyFarm.ViewModels
{
    /// <summary>
    ///     The view model for the main window.
    /// </summary>
    public class MasterViewModel : ViewModelBase
    {
        /// <summary>
        ///     Saves and loads settings from file.
        /// </summary>
        private readonly SettingsManager _settingsManager;

        /// <summary>
        ///     The text displayed on the start / pause button.
        /// </summary>
        private string _startStopHeader = "St_art";

        /// <summary>
        /// The view's main body content.
        /// </summary>
        public IViewModel ViewModel { get; set; }

        public MasterViewModel(
            MainViewModel mainViewModel)
        {
            ViewModel = mainViewModel;

            _settingsManager = new SettingsManager("eup", "EasyFarm User Preference");

            AppServices.RegisterEvent<Events.TitleEvent>(this, e => MainWindowTitle = e.Message);
            AppServices.RegisterEvent<Events.StatusBarEvent>(this, e => StatusBarText = e.Message);
            AppServices.RegisterEvent<Events.PauseEvent>(this, x => StopEngine());
            AppServices.RegisterEvent<Events.ResumeEvent>(this, x => StartEngine());
            AppServices.RegisterEvent<Events.ConfigLoadedEvent>(this, x => OnPropertyChanged(nameof(MinimizeToTray)));

            StartCommand = new RelayCommand(Start);
            ExitCommand = new RelayCommand(Exit);
            SaveCommand = new RelayCommand(Save);
            LoadCommand = new RelayCommand(Load);
            SelectProcessCommand = new AsyncRelayCommand(SelectProcess);
        }

        private string _mainWindowTitle = "EasyFarm";

        public string MainWindowTitle
        {
            get { return _mainWindowTitle; }
            set { SetProperty(ref _mainWindowTitle, value); }
        }

        private string _statusBarText = "";

        public string StatusBarText
        {
            get { return _statusBarText; }
            set { SetProperty(ref _statusBarText, value); }
        }

        /// <summary>
        ///     Tells whether the bot is working or not.
        /// </summary>
        public bool IsWorking
        {
            get { return GameEngine?.IsWorking ?? false; }
        }

        /// <summary>
        ///     Binding for File -> Start/Pause text.
        /// </summary>
        public string StartPauseHeader
        {
            get { return _startStopHeader; }
            set { SetProperty(ref _startStopHeader, value); }
        }

        public bool MinimizeToTray
        {
            get { return Config.Instance.MinimizeToTray; }
            set
            {
                Config.Instance.MinimizeToTray = value;
                OnPropertyChanged();
            }
        }

        /// <summary>
        ///     Command to start the bot.
        /// </summary>
        public ICommand StartCommand { get; set; }

        /// <summary>
        ///     Command to shut down the program.
        /// </summary>
        public ICommand ExitCommand { get; set; }

        /// <summary>
        ///     Command to save the user's settings.
        /// </summary>
        public RelayCommand SaveCommand { get; set; }

        /// <summary>
        ///     Command to load the user's settings.
        /// </summary>
        public RelayCommand LoadCommand { get; set; }

        /// <summary>
        ///     Binding for selecting a PlayOnline process.
        /// </summary>
        public IAsyncRelayCommand SelectProcessCommand { get; set; }

        /// <summary>
        ///     Tells the program to start farming.
        /// </summary>
        public void Start()
        {
            // Return when the user has not selected a process.
            if (FFACE == null)
            {
                AppServices.InformUser("No process has been selected.");
                return;
            }

            if (GameEngine.IsWorking)
            {
                StopEngine();
            }
            else
            {
                StartEngine();
            }
        }

        private void StartEngine()
        {
            var isStarted = GameEngine?.Start() ?? false;
            if (!isStarted) return;
            LogViewModel.Write("Bot now running");
            AppServices.InformUser("Program running.");
            StartPauseHeader = "P_ause";
        }

        private void StopEngine()
        {
            LogViewModel.Write("Bot now paused");
            AppServices.InformUser("Program paused.");
            StartPauseHeader = "St_art";
            GameEngine?.Stop();
        }

        /// <summary>
        ///     Saves the player's data to file.
        /// </summary>
        private void Save()
        {
            try
            {
                if (!_settingsManager.TrySave(Config.Instance))
                {
                    AppServices.InformUser("Failed to save settings.");
                    return;
                }

                AppServices.InformUser("Settings have been saved.");
                LogViewModel.Write("Settings saved");
            }
            catch (InvalidOperationException ex)
            {
                AppServices.InformUser("Failed to save settings.");
                Logger.Log(new LogEntry(LoggingEventType.Error, $"{GetType()}.{nameof(Save)} : Failure on save settings", ex));
            }
        }

        /// <summary>
        ///     Loads easyfarm settings from file.
        /// </summary>
        private void Load()
        {
            try
            {
                // Load the settings.
                var settings = _settingsManager.TryLoad<Config>();

                // Did we fail to load the settings?
                if (settings == null)
                {
                    AppServices.InformUser("Failed to load settings.");
                    return;
                }

                // Inform the user of our success.
                Config.Instance = settings;
                AppServices.SendConfigLoaded();
                AppServices.InformUser("Settings have been loaded.");
                LogViewModel.Write("Settings loaded");
            }
            catch (InvalidOperationException ex)
            {
                AppServices.InformUser("Failed to load settings.");
                Logger.Log(new LogEntry(LoggingEventType.Error, $"{GetType()}.{nameof(Load)} : Failed to load settings", ex));
            }
        }

        /// <summary>
        ///     Selects a process to user for this application.
        /// </summary>
        private async Task SelectProcess()
        {
            MetroWindow window = (MetroWindow)Application.Current.MainWindow;
            SelectCharacterRequestHandler handler = new SelectCharacterRequestHandler(window);
            await handler.Handle();
        }

        /// <summary>
        ///     Shutsdown the program.
        /// </summary>
        private void Exit()
        {
            Application.Current.Shutdown();
        }
    }
}
