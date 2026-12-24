using EasyFarm.Infrastructure;
using EasyFarm.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace EasyFarm.Tests.Infrastructure
{
    public class ServiceRegistrationTests
    {
        [Fact]
        public void MainWindowViewModelResolvesWithAllTabs()
        {
            using (var container = new ServiceCollection().AddEasyFarm().BuildServiceProvider())
            {
                var master = container.GetRequiredService<MasterViewModel>();
                var main = Assert.IsType<MainViewModel>(master.ViewModel);
                Assert.Equal(7, main.ViewModels.Count);
            }
        }
    }
}
