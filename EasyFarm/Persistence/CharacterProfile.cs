using System;
using System.IO;
using EasyFarm.Logging;
using EasyFarm.UserSettings;

namespace EasyFarm.Persistence
{
    /// <summary>
    /// The settings file of one character, which is loaded and saved without asking the user.
    /// </summary>
    public class CharacterProfile
    {
        private readonly Persister _persister = new Persister();

        public CharacterProfile(string fileName)
        {
            FileName = fileName;
        }

        public string FileName { get; }

        /// <summary>Where <see cref="TryLoad"/> keeps a copy of a file it cannot use.</summary>
        public string BackupFileName => FileName + ".bad";

        /// <summary>
        /// False when the file could be neither used nor backed up. Saving would then destroy the only copy.
        /// </summary>
        public bool CanSave { get; private set; } = true;

        /// <summary>
        /// Loads the settings, if there are any, and hands them to <paramref name="apply"/>. Never throws.
        /// </summary>
        /// <returns>False when the file exists but could not be read or applied.</returns>
        public bool TryLoad(Action<Config> apply)
        {
            if (!File.Exists(FileName)) return true;

            try
            {
                // An empty file is read as null instead of failing.
                var config = _persister.Deserialize<Config>(FileName)
                    ?? throw new InvalidDataException("The file contains no settings.");
                apply(config);
                return true;
            }
            catch (Exception ex)
            {
                Logger.Log(new LogEntry(LoggingEventType.Error, "Failed to load the character's settings", ex));
                CanSave = TryBackUp();
                return false;
            }
        }

        /// <summary>
        /// Saves the settings, unless <see cref="CanSave"/> is false. Never throws.
        /// </summary>
        public void Save(Config config)
        {
            if (!CanSave)
            {
                Logger.Log(new LogEntry(LoggingEventType.Warning, "The character's settings were not saved, to keep the unreadable file"));
                return;
            }

            try
            {
                _persister.Serialize(FileName, config);
            }
            catch (Exception ex)
            {
                Logger.Log(new LogEntry(LoggingEventType.Error, "Failed to save the character's settings", ex));
            }
        }

        private bool TryBackUp()
        {
            try
            {
                File.Copy(FileName, BackupFileName, true);
                return true;
            }
            catch (Exception ex)
            {
                Logger.Log(new LogEntry(LoggingEventType.Error, "Failed to back up the unreadable settings", ex));
                return false;
            }
        }
    }
}
