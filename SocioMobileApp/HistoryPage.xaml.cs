namespace SocioMobileApp;
public partial class HistoryPage : ContentPage
{
    readonly HistoryModel vm;
    readonly Api api;
    readonly BookingFlow flow;
    bool busy;
    public HistoryPage(HistoryModel vm, Api api, BookingFlow flow)
    {
        InitializeComponent();
        BindingContext = this.vm = vm;
        this.api = api;
        this.flow = flow;
    }

    protected override void OnAppearing() { base.OnAppearing(); vm.Start(); }
    protected override void OnDisappearing() { vm.Stop(); base.OnDisappearing(); }

    async void OpenVoucher(object? sender, EventArgs e)
    {
        if (sender is Button { BindingContext: Ticket ticket })
            await Shell.Current.GoToAsync("voucher", new ShellNavigationQueryParameters { ["id"] = ticket.Id });
    }

    async void CancelReservation(object? sender, EventArgs e)
    {
        if (busy || sender is not Button { BindingContext: Ticket ticket }) return;

        busy = true;
        try
        {
            if (!ticket.CanCancel)
            {
                await DisplayAlertAsync("Cancelar reserva", "Solo puedes cancelar reservas confirmadas con al menos 24 horas de anticipación.", "Aceptar");
                return;
            }

            var confirm = await DisplayAlertAsync("Cancelar reserva", "¿Solicitar la cancelación y el reembolso simulado?", "Sí, cancelar", "Volver");
            if (!confirm) return;

            await api.Authorized(HttpMethod.Post, $"cart/reservations/{ticket.Id}/cancel", new { }, Guid.NewGuid().ToString());

            var cancelled = false;
            for (var attempt = 0; attempt < 20; attempt++)
            {
                await Task.Delay(TimeSpan.FromMilliseconds(1500));
                var latest = Ticket.Parse(await api.Authorized(HttpMethod.Get, $"cart/reservations/{ticket.Id}"));
                if (latest.State == "CANCELLED" || latest.CancellationInProgress || string.Equals(latest.Cancellation, "CANCELLED", StringComparison.OrdinalIgnoreCase))
                {
                    cancelled = true;
                    break;
                }
            }

            await DisplayAlertAsync(
                "Reserva",
                cancelled
                    ? "Cancelación solicitada correctamente. Tu reserva está en proceso de anulación."
                    : "Solicitud enviada. La cancelación puede tardar unos segundos en reflejarse.",
                "Aceptar");

            await vm.Refresh();
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Cancelación", ex is ApiError error ? $"{error.Message} (HTTP {(int)error.Status})" : ex.Message, "Aceptar");
        }
        finally
        {
            busy = false;
        }
    }

    async void Resume(object? sender, EventArgs e)
    {
        if (busy) return;
        busy = true;
        try
        {
            if (await flow.Pending() is { } attempt)
            {
                var id = await flow.Submit(attempt.Draft);
                await Shell.Current.GoToAsync("voucher", new ShellNavigationQueryParameters { ["id"] = id });
            }
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Intento pendiente", ex.Message, "Aceptar");
        }
        finally { busy = false; }
    }

    async void Logout(object? sender, EventArgs e)
    {
        if (busy) return;
        busy = true;
        try { await api.Logout(); }
        catch (Exception ex) { await DisplayAlertAsync("Sesión", ex.Message, "Aceptar"); }
        finally { busy = false; await Shell.Current.GoToAsync("//catalogo"); }
    }
}


