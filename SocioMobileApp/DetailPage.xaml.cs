namespace SocioMobileApp;
public partial class DetailPage : ContentPage, IQueryAttributable
{
    readonly DetailModel vm;
    readonly Api api;
    bool busy;

    public DetailPage(DetailModel vm, Api api)
    {
        InitializeComponent();
        BindingContext = this.vm = vm;
        this.api = api;
        VisitDate.MinimumDate = DetailModel.Today;
    }

    public void ApplyQueryAttributes(IDictionary<string, object> q) { if (q.TryGetValue("id", out var id)) vm.Id = (string)id; }
    protected override void OnAppearing() { base.OnAppearing(); vm.Start(); }
    protected override void OnDisappearing() { vm.Stop(); base.OnDisappearing(); }
    void ChooseSlot(object? sender, EventArgs e) { if (sender is Button { BindingContext: Slot s }) vm.Selected = s; }

    async void Reserve(object? sender, EventArgs e)
    {
        if (busy) return;
        busy = true;
        try
        {
            var draft = vm.Build();
            if (!await DisplayAlertAsync("Confirmar reserva", $"{vm.Item?.Name}\n{draft.Date} · {draft.TimeSlot}\n{vm.Quote}\nContinuarás al formulario de pago simulado.", "Continuar", "Volver")) return;
            await Shell.Current.GoToAsync("checkout", new ShellNavigationQueryParameters
            {
                ["catalogId"] = vm.Id,
                ["attractionId"] = draft.AttractionId,
                ["date"] = draft.Date,
                ["timeSlot"] = draft.TimeSlot,
                ["adults"] = draft.Adults,
                ["children"] = draft.Children,
            });
        }
        catch (Exception ex) { await DisplayAlertAsync("Reserva", ex.Message, "Aceptar"); }
        finally { busy = false; }
    }
}

