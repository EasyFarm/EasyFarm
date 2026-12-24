using System;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;

namespace EasyFarm.Handlers
{
    public class NavigateViewRequestHandler
    {
        private readonly App _app;
        private readonly IServiceProvider _container;

        public NavigateViewRequestHandler(App app, IServiceProvider container)
        {
            _app = app;
            _container = container;
        }

        public Task Handle(Type requestedType)
        {
            if (_app.MainWindow != null) _app.MainWindow.DataContext = _container.GetRequiredService(requestedType);
            return Task.CompletedTask;
        }
    }
}
