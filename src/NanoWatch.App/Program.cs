using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NanoWatch.App.Composition;
using NanoWatch.App.Services;
using Application = System.Windows.Application;

namespace NanoWatch.App;

public static class Program
{
    [STAThread]
    public static void Main()
    {
        using var host = AppServiceCollectionExtensions.BuildNanoWatchHost();
        host.Start();

        var app = new App();
        app.InitializeComponent();
        app.Services = host.Services;
        app.Host = host;

        var coordinator = host.Services.GetRequiredService<TrayApplicationCoordinator>();
        coordinator.Initialize(app);

        app.Run();
        host.StopAsync().GetAwaiter().GetResult();
    }
}