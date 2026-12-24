using System;
using System.IO;
using EasyFarm.Persistence;
using EasyFarm.UserSettings;
using Xunit;

namespace EasyFarm.Tests.Classes
{
    public sealed class CharacterProfileTests : IDisposable
    {
        private const string Unreadable = "{ not json";

        private readonly string _directory = Directory.CreateTempSubdirectory("EasyFarm").FullName;
        private readonly CharacterProfile _sut;

        public CharacterProfileTests()
        {
            _sut = new CharacterProfile(Path.Combine(_directory, "Character.eup"));
        }

        [Fact]
        public void SavedSettingsAreLoaded()
        {
            _sut.Save(new Config { GlobalCooldown = 1234 });

            Config loaded = null;
            Assert.True(_sut.TryLoad(config => loaded = config));
            Assert.Equal(1234, loaded.GlobalCooldown);
        }

        [Fact]
        public void MissingFileIsNotAFailure()
        {
            Assert.True(_sut.TryLoad(_ => throw new InvalidOperationException()));
            Assert.True(_sut.CanSave);
        }

        [Theory]
        [InlineData(Unreadable)]
        [InlineData("")]
        public void UnreadableFileIsBackedUpBeforeSaving(string content)
        {
            File.WriteAllText(_sut.FileName, content);

            Assert.False(_sut.TryLoad(_ => { }));
            _sut.Save(new Config());

            Assert.Equal(content, File.ReadAllText(_sut.BackupFileName));
            Assert.NotEqual(content, File.ReadAllText(_sut.FileName));
        }

        [Fact]
        public void SettingsThatCannotBeAppliedAreBackedUp()
        {
            _sut.Save(new Config());

            Assert.False(_sut.TryLoad(_ => throw new NullReferenceException()));
            Assert.True(File.Exists(_sut.BackupFileName));
        }

        [Fact]
        public void OriginalIsKeptWhenTheBackupIsReadOnly()
        {
            File.WriteAllText(_sut.FileName, Unreadable);
            File.WriteAllText(_sut.BackupFileName, "older");
            File.SetAttributes(_sut.BackupFileName, FileAttributes.ReadOnly);

            Assert.False(_sut.TryLoad(_ => { }));
            Assert.False(_sut.CanSave);
            _sut.Save(new Config());

            Assert.Equal(Unreadable, File.ReadAllText(_sut.FileName));
            Assert.Equal("older", File.ReadAllText(_sut.BackupFileName));
        }

        [Fact]
        public void OriginalIsKeptWhenItWasLockedWhileLoading()
        {
            _sut.Save(new Config { GlobalCooldown = 1234 });
            var content = File.ReadAllText(_sut.FileName);

            using (new FileStream(_sut.FileName, FileMode.Open, FileAccess.Read, FileShare.None))
            {
                Assert.False(_sut.TryLoad(_ => { }));
            }

            _sut.Save(new Config());
            Assert.Equal(content, File.ReadAllText(_sut.FileName));
        }

        public void Dispose()
        {
            if (File.Exists(_sut.BackupFileName)) File.SetAttributes(_sut.BackupFileName, FileAttributes.Normal);
            Directory.Delete(_directory, true);
        }
    }
}
