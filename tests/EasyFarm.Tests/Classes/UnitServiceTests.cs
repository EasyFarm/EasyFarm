using System.Linq;
using EasyFarm.Classes;
using EasyFarm.Tests.TestTypes.Mocks;
using MemoryAPI;
using Xunit;

namespace EasyFarm.Tests.Classes
{
    public class UnitServiceTests
    {
        /// <summary>
        /// The unit array used to be created once and kept reading the first character's client.
        /// </summary>
        [Fact]
        public void EachClientHasItsOwnUnits()
        {
            var first = new UnitService(CreateClientWithMob("Mandragora"));
            var second = new UnitService(CreateClientWithMob("Goblin"));

            Assert.Equal("Mandragora", Assert.Single(first.MobArray).Name);
            Assert.Equal("Goblin", Assert.Single(second.MobArray).Name);
        }

        [Fact]
        public void UnitsAreReusedForTheSameClient()
        {
            var client = CreateClientWithMob("Mandragora");
            Assert.Same(new UnitService(client).Units.First(), new UnitService(client).Units.First());
        }

        private static IMemoryAPI CreateClientWithMob(string name)
        {
            var client = MockEliteAPI.Create();
            client.NPC.AddOrUpdateEntity(5, new MockNPC { Name = name, NPCType = NpcType.Mob });
            return client.AsMemoryApi();
        }
    }
}
