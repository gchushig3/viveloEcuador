namespace SocioMobileApp;

public partial class App : Application
{
    readonly MainPage catalog;
    public App(MainPage catalog) { InitializeComponent(); this.catalog=catalog; }
    protected override Window CreateWindow(IActivationState? state) => new(new AppShell(catalog));
}
