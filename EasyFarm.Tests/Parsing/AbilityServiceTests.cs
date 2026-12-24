using System;
using System.Linq;
using EasyFarm.Parsing;
using EasyFarm.Tests.TestTypes.Mocks;
using FFXI.Memory;
using MemoryAPI.Resources;
using Xunit;
using AbilityType = EasyFarm.Parsing.AbilityType;

namespace EasyFarm.Tests.Parsing
{
    /// <summary>
    /// Runs against the resource data embedded in FFXI.Memory; needs no game.
    /// </summary>
    public class AbilityServiceTests : IClassFixture<AbilityServiceTests.LoadedResources>
    {
        private readonly AbilityService _sut;

        public AbilityServiceTests(LoadedResources resources)
        {
            _sut = resources.Service;
        }

        [Theory]
        [InlineData("Cure", AbilityType.Magic, "/magic")]
        [InlineData("Provoke", AbilityType.Jobability, "/jobability")]
        [InlineData("Fast Blade", AbilityType.Weaponskill, "/weaponskill")]
        [InlineData("Echo Drops", AbilityType.Item, "/item")]
        public void FindsAbilityByName(string name, AbilityType type, string prefix)
        {
            var ability = Assert.Single(_sut.GetAbilitiesWithName(name), x => x.AbilityType == type);
            Assert.StartsWith(prefix, ability.Command);
        }

        [Fact]
        public void ProvokeUsesItsRecastTimer()
        {
            Assert.Equal(5, _sut.GetAbilitiesWithName("Provoke").First().Index);
        }

        [Fact]
        public void UnusedIdsAreSkipped()
        {
            Assert.DoesNotContain(_sut.Resources, x => string.IsNullOrWhiteSpace(x.English));
        }

        public class LoadedResources
        {
            public AbilityService Service { get; }

            public LoadedResources()
            {
                var memory = new MockEliteAPI().AsMemoryApi();
                memory.Resource = new EmbeddedResources();
                Service = new AbilityService(memory);
            }
        }

        private class EmbeddedResources : IResourcesTools
        {
            private readonly EliteAPI.ResourceTools _resources = new EliteAPI.ResourceTools(IntPtr.Zero);

            public EliteAPI.ISpell GetSpell(int index) => _resources.GetSpell((uint)index);
            public EliteAPI.IAbility GetAbility(int index) => _resources.GetAbility((uint)index);
            public EliteAPI.IItem GetItem(int index) => _resources.GetItem((uint)index);
        }
    }
}
