using FFXI.Memory;
using MemoryAPI.Memory;
using Xunit;

namespace EasyFarm.Tests.Memory
{
    public class EntityCacheTests
    {
        private int _reads;
        private long _now;

        [Fact]
        public void EntityIsReadOnceUntilItExpires()
        {
            var sut = CreateSut();
            sut.Get(1);
            sut.Get(1);
            Assert.Equal(1, _reads);

            _now += 1000;
            sut.Get(1);
            Assert.Equal(2, _reads);
        }

        [Theory]
        [InlineData(-1)]
        [InlineData(EntityCache.Size)]
        public void IndexOutsideTheArrayIsAnEmptyEntity(int index)
        {
            Assert.Equal(0u, CreateSut().Get(index).WarpPointer);
            Assert.Equal(0, _reads);
        }

        private EntityCache CreateSut()
        {
            return new EntityCache(_ =>
            {
                _reads++;
                return new EliteAPI.EntityEntry();
            }, () => _now);
        }
    }
}
