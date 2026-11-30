namespace SocioMobileApp;
public partial class VoucherPage : ContentPage,IQueryAttributable
{
    readonly VoucherModel vm;
    readonly Api api;
    bool busy;
    public VoucherPage(VoucherModel vm,Api api){ InitializeComponent(); BindingContext=this.vm=vm; this.api=api; }
    public void ApplyQueryAttributes(IDictionary<string,object> q){ if(q.TryGetValue("id",out var id)) vm.Id=(Guid)id; }
    protected override void OnAppearing(){ base.OnAppearing(); vm.Start(); }
    protected override void OnDisappearing(){ vm.Stop(); base.OnDisappearing(); }
    async void Cancel(object? sender,EventArgs e)
    {
        if(busy || vm.Ticket?.CanCancel!=true) return;
        busy=true;
        try
        {
            if(!await DisplayAlertAsync("Cancelar reserva","¿Solicitar la cancelación y el reembolso simulado?","Sí, cancelar","Volver")) return;
            vm.Stop();
            await api.Authorized(HttpMethod.Post,$"cart/reservations/{vm.Id}/cancel",new {},Guid.NewGuid().ToString());
            vm.Message="Cancelación solicitada. Verificando el estado…";
        }
        catch(Exception ex){ await DisplayAlertAsync("Cancelación",ex.Message,"Aceptar"); }
        finally { busy=false; if(Shell.Current.CurrentPage==this) vm.Start(); }
    }
}
