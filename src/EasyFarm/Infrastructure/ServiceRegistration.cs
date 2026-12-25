using System.Linq;
using EasyFarm.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace EasyFarm.Infrastructure
{
    public static class ServiceRegistration
    {
        /// <summary>
        /// Registers the application's services and every view model in this assembly.
        /// </summary>
        public static IServiceCollection AddEasyFarm(this IServiceCollection services)
        {
            services.AddTransient<TabViewModels>();
            services.AddTransient<IPersister, Persister>();

            var viewModels = typeof(ServiceRegistration).Assembly.GetTypes()
                .Where(x => x.IsClass && !x.IsAbstract && x.Name.EndsWith("ViewModel"));

            foreach (var viewModel in viewModels) services.AddTransient(viewModel);

            return services;
        }
    }
}
