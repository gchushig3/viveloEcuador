namespace SocioMobileApp;
public partial class DetailPage : ContentPage,IQueryAttributable
{
    readonly DetailModel vm;
    readonly Api api;
    readonly BookingFlow flow;
    bool busy;
    public DetailPage(DetailModel vm,Api api,BookingFlow flow)
    { InitializeComponent(); BindingContext=this.vm=vm; this.api=api; this.flow=flow; VisitDate.MinimumDate=DetailModel.Today; }
    public void ApplyQueryAttributes(IDictionary<string,object> q) { if(q.TryGetValue("id",out var id)) vm.Id=(string)id; }
    protected override void OnAppearing(){ base.OnAppearing(); vm.Start(); }
    protected override void OnDisappearing(){ vm.Stop(); base.OnDisappearing(); }
    void ChooseSlot(object? sender,EventArgs e) { if(sender is Button { BindingContext: Slot s }) vm.Selected=s; }
    async void Reserve(object? sender,EventArgs e)
    {
        if(busy) return;
        busy=true;
        try
        {
            if(!await LoginPage.Ensure(this,api)) return;
            var draft=vm.Build();
            if(!await DisplayAlertAsync("Confirmar reserva",$"{vm.Item?.Name}\n{draft.Date} · {draft.TimeSlot}\n{vm.Quote}\nSe reservará esta selección y se reemplazará el carrito abierto de tu cuenta.","Reservar","Volver")) return;
            var id=await flow.Submit(draft);
            await Shell.Current.GoToAsync("voucher",new ShellNavigationQueryParameters { ["id"]=id });
        }
        catch(Exception ex){ await DisplayAlertAsync("Reserva",ex.Message,"Aceptar"); }
        finally { busy=false; }
    }
}
