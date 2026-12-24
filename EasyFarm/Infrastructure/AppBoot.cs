using EasyFarm.Classes;
using EasyFarm.Handlers;
using EasyFarm.Views;
using Microsoft.Extensions.DependencyInjection;

namespace EasyFarm.Infrastructure
{
    public class AppBoot
    {
        public ServiceProvider Container { get; }
        private readonly App _app;

        public AppBoot(App app)
        {
            _app = app;
            Container = CreateContainer();
            _app.MainWindow = new MasterView();
        }

        public void Initialize()
        {
            SystemTray.ConfigureTray(_app.MainWindow);
        }

        public object ViewModel => _app.MainWindow?.DataContext;

        private ServiceProvider CreateContainer()
        {
            return new ServiceCollection()
                .AddEasyFarm()
                .BuildServiceProvider();
        }

        public void Navigate<TViewModel>()
        {
            NavigateViewRequestHandler handler = new NavigateViewRequestHandler(_app, Container);
            handler.Handle(typeof(TViewModel)).GetAwaiter().GetResult();
        }

        public void Show()
        {
            _app.MainWindow?.Show();
        }
    }
}