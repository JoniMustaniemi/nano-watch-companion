namespace NanoWatch.App;

public partial class App : System.Windows.Application
{
    public IServiceProvider Services { get; set; } = null!;
    public Microsoft.Extensions.Hosting.IHost Host { get; set; } = null!;
}