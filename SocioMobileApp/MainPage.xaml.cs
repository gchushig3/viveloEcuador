namespace SocioMobileApp;

public partial class MainPage : ContentPage
{
    readonly CatalogModel vm;
    readonly Api api;
    public MainPage(CatalogModel vm, Api api)
    { InitializeComponent(); this.vm=vm; this.api=api; BindingContext=vm; vm.Message="Cargando atracciones…"; }
    protected override void OnAppearing() { base.OnAppearing(); CatalogList.SelectedItem=null; vm.Start(); }
    protected override void OnDisappearing() { vm.Stop(); base.OnDisappearing(); }
    async void Retry(object? sender,EventArgs e) => await vm.Refresh();
    async void OpenHistory(object? sender,EventArgs e)
    {
        try { if(await LoginPage.Ensure(this,api)) await Shell.Current.GoToAsync("reservas"); }
        catch(Exception ex) { vm.Message=ex.Message; }
    }
    async void OpenDetail(object? sender,SelectionChangedEventArgs e)
    {
        if(e.CurrentSelection.FirstOrDefault() is Attraction { Id: { Length: >0 } id })
            await Shell.Current.GoToAsync("detalle", new ShellNavigationQueryParameters { ["id"]=id });
    }
}
