namespace SocioMobileApp;

public partial class MainPage : ContentPage
{
    readonly CatalogModel vm;
    readonly Api api;

    public MainPage(CatalogModel vm, Api api)
    {
        InitializeComponent();
        this.vm = vm;
        this.api = api;
        BindingContext = vm;
        vm.Message = "Cargando atracciones...";
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        CatalogList.SelectedItem = null;
        vm.Start();
        await UpdateAuthToolbar();
    }

    async Task UpdateAuthToolbar()
    {
        try
        {
            var authenticated = await api.Current() is not null;
            SetAuthToolbar(authenticated);
        }
        catch (Exception ex)
        {
            vm.Message = ex.Message;
            SetAuthToolbar(false);
        }
    }

    void SetAuthToolbar(bool authenticated)
    {
        GuestActions.IsVisible = !authenticated;
        AuthActions.IsVisible = authenticated;
    }

    protected override void OnDisappearing() { vm.Stop(); base.OnDisappearing(); }

    async void Retry(object? sender, EventArgs e) => await vm.Refresh();

    async void OpenRegistration(object? sender, EventArgs e)
    {
        try { await LoginPage.Ensure(this, api, register: true); }
        catch (Exception ex) { vm.Message = ex.Message; }
        finally { await UpdateAuthToolbar(); }
    }

    async void OpenLogin(object? sender, EventArgs e)
    {
        try { await LoginPage.Ensure(this, api); }
        catch (Exception ex) { vm.Message = ex.Message; }
        finally { await UpdateAuthToolbar(); }
    }

    async void Logout(object? sender, EventArgs e)
    {
        try { await api.Logout(); }
        catch (Exception ex) { vm.Message = ex.Message; }
        finally { await UpdateAuthToolbar(); }
    }

    async void OpenHistory(object? sender, EventArgs e)
    {
        try { if (await LoginPage.Ensure(this, api)) await Shell.Current.GoToAsync("reservas"); }
        catch (Exception ex) { vm.Message = ex.Message; }
        finally { await UpdateAuthToolbar(); }
    }

    async void OpenDetail(object? sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is Attraction { Id: { Length: > 0 } id })
            await Shell.Current.GoToAsync("detalle", new ShellNavigationQueryParameters { ["id"] = id });
    }
}
