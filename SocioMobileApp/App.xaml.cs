using Microsoft.Extensions.DependencyInjection;

namespace SocioMobileApp;

public partial class App : Application
{
    readonly IServiceProvider services;

    public App(IServiceProvider services)
    {
        InitializeComponent();
        this.services = services;
        UserAppTheme = AppTheme.Light;
    }

    protected override Window CreateWindow(IActivationState? state) =>
        new(new AppShell(services.GetRequiredService<MainPage>()));
}
