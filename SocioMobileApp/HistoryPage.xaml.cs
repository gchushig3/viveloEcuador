namespace SocioMobileApp;
public partial class HistoryPage : ContentPage
{
    readonly HistoryModel vm;
    readonly Api api;
    readonly BookingFlow flow;
    bool busy;
    public HistoryPage(HistoryModel vm, Api api,BookingFlow flow)
    { InitializeComponent(); BindingContext=this.vm=vm; this.api=api; this.flow=flow; }
    protected override void OnAppearing(){ base.OnAppearing(); vm.Start(); }
    protected override void OnDisappearing(){ vm.Stop(); base.OnDisappearing(); }
    async void OpenVoucher(object? sender,EventArgs e)
    { if(sender is Button { BindingContext: Ticket ticket }) await Shell.Current.GoToAsync("voucher",new ShellNavigationQueryParameters { ["id"]=ticket.Id }); }
    async void Resume(object? sender,EventArgs e)
    {
        if(busy) return;
        busy=true;
        try
        {
            if(await flow.Pending() is {} attempt)
            {
                var id=await flow.Submit(attempt.Draft);
                await Shell.Current.GoToAsync("voucher",new ShellNavigationQueryParameters { ["id"]=id });
            }
        }
        catch(Exception ex){ await DisplayAlertAsync("Intento pendiente",ex.Message,"Aceptar"); }
        finally { busy=false; }
    }
    async void Logout(object? sender,EventArgs e)
    {
        if(busy) return;
        busy=true;
        try { await api.Logout(); }
        catch(Exception ex){ await DisplayAlertAsync("Sesión",ex.Message,"Aceptar"); }
        finally { busy=false; await Shell.Current.GoToAsync("//catalogo"); }
    }
}
