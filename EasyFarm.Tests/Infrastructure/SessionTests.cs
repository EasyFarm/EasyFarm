using System;
using System.Collections.Generic;
using EasyFarm.Infrastructure;
using EasyFarm.Parsing;
using EasyFarm.Tests.TestTypes.Mocks;
using FFXI.Memory;
using MemoryAPI.Resources;
using Xunit;

namespace EasyFarm.Tests.Infrastructure
{
    [Collection("Session")]
    public class SessionTests
    {
        [Fact]
        public void ReplacementConnectsAfterTheOldSessionIsClosed()
        {
            var calls = new List<string>();

            try
            {
                // Both are attached before the old one is closed, as when reselecting a client.
                var first = new RecordingMemory("first", calls);
                var second = new RecordingMemory("second", calls);
                ViewModelBase.SetSession(first);
                ViewModelBase.SetSession(second);

                Assert.Equal(new[] { "first connects", "first closes", "second connects" }, calls);
            }
            finally
            {
                ViewModelBase.CloseSession();
                ViewModelBase.AbilityService = new AbilityService(null);
            }
        }

        private class RecordingMemory : MockEliteAPIAdapter, IDisposable
        {
            private readonly string _name;
            private readonly List<string> _calls;

            public RecordingMemory(string name, List<string> calls) : base(MockEliteAPI.Create())
            {
                // Without a character name no profile is read or written.
                Player = new MockPlayerTools { Name = null };
                Resource = new EmptyResources();
                _name = name;
                _calls = calls;
            }

            public override void Connect()
            {
                _calls.Add(_name + " connects");
            }

            public void Dispose()
            {
                _calls.Add(_name + " closes");
            }
        }

        private class EmptyResources : IResourcesTools
        {
            public EliteAPI.ISpell GetSpell(int index) => null;

            public EliteAPI.IAbility GetAbility(int index) => null;

            public EliteAPI.IItem GetItem(int index) => null;
        }
    }
}
