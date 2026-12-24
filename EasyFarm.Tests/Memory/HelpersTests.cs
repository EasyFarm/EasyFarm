using System;
using MemoryAPI;
using MemoryAPI.Navigation;
using Xunit;

namespace EasyFarm.Tests.Memory
{
    public class HelpersTests
    {
        [Theory]
        [InlineData(10, 0, 0)]
        [InlineData(0, 10, -Math.PI / 2)]
        [InlineData(0, -10, Math.PI / 2)]
        [InlineData(10, 10, -Math.PI / 4)]
        [InlineData(-10, 0, -Math.PI)]
        public void HeadingTo_FacesTheTarget(float x, float z, double expected)
        {
            var actual = Helpers.HeadingTo(5, 7, new Position { X = 5 + x, Z = 7 + z });

            // Compare as directions: -180 and 180 degrees are the same heading.
            Assert.Equal(Math.Cos(expected), Math.Cos(actual), 4);
            Assert.Equal(Math.Sin(expected), Math.Sin(actual), 4);
        }
    }
}
