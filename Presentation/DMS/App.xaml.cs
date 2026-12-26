using DMS.Views;

namespace DMS;

public partial class App : Application
{
    private readonly IServiceProvider _services;

    public App(IServiceProvider services)
    {
        InitializeComponent();
        _services = services;
        UserAppTheme = AppTheme.Unspecified;
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        var scope = _services.CreateScope();
        var page = scope.ServiceProvider.GetRequiredService<MainView>();
        var window = new Window(page)
        {
            Title = "DMS", Width = 1300, Height = 830,
            MinimumWidth = 1024, MinimumHeight = 620
        };
        window.Destroying += (_, _) => scope.Dispose();
        return window;
    }
}
