using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Globalization;

namespace SocioMobileApp;

public abstract partial class LiveModel : ObservableObject
{
    CancellationTokenSource? visible;
    readonly SemaphoreSlim read = new(1);
    [ObservableProperty] string message = "";
    [ObservableProperty] bool refreshing;

    public void Start()
    {
        Stop();
        visible = new();
        _ = Poll(visible.Token);
    }

    public void Stop() { visible?.Cancel(); visible = null; }

    async Task Poll(CancellationToken token)
    {
        try
        {
            while (!token.IsCancellationRequested)
            {
                await Load(token);
                await Task.Delay(TimeSpan.FromSeconds(12), token);
            }
        }
        catch (OperationCanceledException) { }
    }

    [RelayCommand]
    public async Task Refresh()
    {
        try { if (visible is { } lifetime) await Load(lifetime.Token); }
        catch (OperationCanceledException) { }
        finally { Refreshing = false; }
    }

    protected abstract Task Fetch(CancellationToken ct);

    async Task Load(CancellationToken ct)
    {
        await read.WaitAsync(ct);
        try { await Fetch(ct); }
        catch (Exception ex) when (!ct.IsCancellationRequested) { Message = ex.Message; }
        finally { read.Release(); }
    }
}

public partial class CatalogModel(Api api) : LiveModel
{
    [ObservableProperty] List<Attraction> items = [];
    [ObservableProperty] string destination = "";
    [ObservableProperty] bool useDateFilter;
    [ObservableProperty] DateTime dateFilter = DetailModel.Today;
    [ObservableProperty] bool searching;

    string? DateAsApiValue => UseDateFilter ? DateFilter.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : null;

    [RelayCommand]
    public async Task SearchCatalog()
    {
        if (Searching) return;
        Searching = true;
        try { await Refresh(); }
        finally { Searching = false; }
    }

    protected override async Task Fetch(CancellationToken ct)
    {
        List<Attraction> result;
        try
        {
            var destination = Destination?.Trim();
            if (string.IsNullOrWhiteSpace(destination) && !UseDateFilter)
                result = await api.Catalog(ct);
            else
                result = await api.SearchCatalog(destination, DateAsApiValue, ct);
        }
        catch (Exception error) when (error is IOException or ApiError)
        {
            Message = $"No se pudo actualizar el catálogo. {error.Message}";
            return;
        }

        ct.ThrowIfCancellationRequested();
        Items = result;
        Message = result.Count == 0 ? "No hay servicios disponibles" : "";
    }
}

public partial class DetailModel(Api api) : LiveModel
{
    public string Id { get; set; } = "";
    [ObservableProperty] Attraction? item;
    [ObservableProperty] List<Slot> slots = [];
    [ObservableProperty] Slot? selected;
    [ObservableProperty] DateTime? date = Today;
    [ObservableProperty] double adults = 1;
    [ObservableProperty] double children;

    public static DateTime Today => DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(-5)).Date;

    public string Quote => Item?.Adult is decimal adult && (Children == 0 || Item.Child.HasValue)
        && Item.Currency is not null ? $"{Item.Currency} {adult * (int)Adults + (Item.Child ?? 0) * (int)Children:N2}" : "Precio no disponible";

    [ObservableProperty] bool verified;

    public bool Bookable => Verified && Item?.AttractionId is not null && Selected is { Available: true } s && s.Capacity >= Adults + Children && Quote != "Precio no disponible";

    partial void OnAdultsChanged(double value) => UpdateQuote();
    partial void OnChildrenChanged(double value) => UpdateQuote();
    partial void OnItemChanged(Attraction? value) => UpdateQuote();
    partial void OnSelectedChanged(Slot? value) => OnPropertyChanged(nameof(Bookable));
    partial void OnVerifiedChanged(bool value) => OnPropertyChanged(nameof(Bookable));

    void UpdateQuote() { OnPropertyChanged(nameof(Quote)); OnPropertyChanged(nameof(Bookable)); }

    partial void OnDateChanged(DateTime? value) { Verified = false; Slots = []; Selected = null; _ = Refresh(); }

    protected override async Task Fetch(CancellationToken ct)
    {
        var date = Date;
        if (date is null || Id.Length == 0) return;
        try
        {
            var item = await api.Detail(Id, ct);
            var persons = Math.Max(1, (int)Math.Ceiling(Adults + Children));
            var slots = await api.Slots(Id, date.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), persons, ct);
            ct.ThrowIfCancellationRequested();
            if (date != Date) return;
            var time = Selected?.Time;
            Item = item;
            Slots = slots;
            Selected = slots.FirstOrDefault(s => s.Time == time && s.Available && s.Capacity > 0);
            Verified = true;
            Message = slots.Count == 0 ? "Sin turnos para esta fecha." : "";
        }
        catch { if (!ct.IsCancellationRequested) Verified = false; throw; }
    }

    public Draft Build()
    {
        if (!Bookable || Date is null || Selected is null || Item?.AttractionId is null)
            throw new InvalidOperationException("Selecciona un turno con suficientes cupos.");
        var date = Date.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        if (!TimeOnly.TryParse(Selected.Time, CultureInfo.InvariantCulture, out var hour))
            throw new InvalidDataException("Hora de turno no válida.");
        return new(Item.AttractionId, date, hour.ToString("HH:mm:ss", CultureInfo.InvariantCulture),
            $"slot-{date.Replace("-", "")}-{hour.ToString("HHmm", CultureInfo.InvariantCulture)}", (int)Adults, (int)Children);
    }
}

public partial class HistoryModel(Api api, BookingFlow flow) : LiveModel
{
    [ObservableProperty] List<Ticket> items = [];
    [ObservableProperty] bool canResume;

    protected override async Task Fetch(CancellationToken ct)
    {
        var pending = await flow.Pending();
        var items = await api.History(ct);
        ct.ThrowIfCancellationRequested();
        CanResume = pending is not null;
        Items = items;
        Message = items.Count == 0 ? "Aún no tienes reservas." : "";
    }
}

public partial class VoucherModel(Api api) : LiveModel
{
    public Guid Id { get; set; }
    [ObservableProperty] Ticket? ticket;
    [ObservableProperty] ImageSource? qr;

    protected override async Task Fetch(CancellationToken ct)
    {
        var item = Ticket.Parse(await api.Authorized(HttpMethod.Get, $"cart/reservations/{Id}", ct: ct));
        ct.ThrowIfCancellationRequested();
        if (item.Valid && Qr is null)
        {
            using var data = QRCoder.QRCodeGenerator.GenerateQrCode(item.Id.ToString(), QRCoder.QRCodeGenerator.ECCLevel.Q);
            using var png = new QRCoder.PngByteQRCode(data);
            var bytes = png.GetGraphic(10);
            Qr = ImageSource.FromStream(() => new MemoryStream(bytes));
        }
        if (!item.Valid) Qr = null;
        Ticket = item;
        Message = item.State == "PENDING" ? "Estamos verificando el pago y los cupos." : "";
    }
}
