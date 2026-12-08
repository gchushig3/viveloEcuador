namespace SocioMobileApp;

public partial class CheckoutPage : ContentPage, IQueryAttributable
{
    readonly CheckoutModel vm;
    readonly Api api;
    readonly BookingFlow flow;
    bool busy;
    bool formattingIdentity;

    public CheckoutPage(CheckoutModel vm, Api api, BookingFlow flow)
    {
        InitializeComponent();
        this.vm = vm;
        this.api = api;
        this.flow = flow;
        BindingContext = vm;
        vm.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(CheckoutModel.ReviewStep))
                UpdateReviewButtons();
        };
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        vm.CatalogId = query.TryGetValue("catalogId", out var catalog) ? (catalog?.ToString() ?? "") : "";
        vm.AttractionId = query.TryGetValue("attractionId", out var attraction) ? (attraction?.ToString() ?? "") : "";
        vm.Date = query.TryGetValue("date", out var date) ? (date?.ToString() ?? "") : "";
        vm.TimeSlot = query.TryGetValue("timeSlot", out var time) ? (time?.ToString() ?? "") : "";
        vm.Adults = query.TryGetValue("adults", out var adults) && int.TryParse(adults?.ToString(), out var a) ? a : 1;
        vm.Children = query.TryGetValue("children", out var children) && int.TryParse(children?.ToString(), out var c) ? c : 0;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        UpdateIdentityLength();
        UpdateReviewButtons();
        if (vm.Item is not null) return;

        try
        {
            if (string.IsNullOrWhiteSpace(vm.CatalogId))
            {
                vm.Error = "No se recibieron datos de la atracción.";
                return;
            }
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(20));
            vm.Item = await api.Detail(vm.CatalogId, timeout.Token);
        }
        catch (Exception ex)
        {
            vm.Error = ex.Message;
        }
    }

    void UpdateIdentityLength() => IdentityInput.MaxLength = vm.DocumentType == "cedula" ? 10 : 13;

    void DocumentTypeChanged(object? sender, EventArgs e)
    {
        UpdateIdentityLength();
        FormatIdentity(this, new TextChangedEventArgs(vm.Identificacion, vm.Identificacion));
    }

    void UpdateReviewButtons()
    {
        ReviewButton.IsVisible = !vm.ReviewStep;
        PayButton.IsVisible = EditButton.IsVisible = vm.ReviewStep;
    }

    void FormatIdentity(object? sender, TextChangedEventArgs e)
    {
        if (formattingIdentity) return;
        var digits = new string((e.NewTextValue ?? "").Where(char.IsDigit).ToArray());
        var maxLength = vm.DocumentType == "cedula" ? 10 : 13;
        var normalized = digits.Length > maxLength ? digits[..maxLength] : digits;

        if (vm.Identificacion == normalized)
        {
            UpdateIdentityLength();
            return;
        }

        formattingIdentity = true;
        vm.Identificacion = normalized;
        formattingIdentity = false;
        UpdateIdentityLength();
    }

    void NormalizePaymentInputs()
    {
        var cardDigits = new string((vm.Number ?? string.Empty).Where(char.IsDigit).Take(19).ToArray());
        vm.Number = string.Join(" ", Enumerable.Range(0, (cardDigits.Length + 3) / 4)
            .Select(i => cardDigits.Substring(i * 4, Math.Min(4, cardDigits.Length - i * 4))));

        var expiryDigits = new string((vm.Expiry ?? string.Empty).Where(char.IsDigit).Take(4).ToArray());
        vm.Expiry = expiryDigits.Length > 2 ? $"{expiryDigits[..2]}/{expiryDigits[2..]}" : expiryDigits;
    }


    static string NormalizeSlotTime(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return string.Empty;
        if (TimeOnly.TryParse(value, out var parsed)) return parsed.ToString("HH:mm");
        var digits = new string(value.Where(char.IsDigit).ToArray());
        if (digits.Length >= 4) return $"{digits[..2]}:{digits.Substring(2, 2)}";
        return value.Trim();
    }
    void Review(object? sender, EventArgs e)
    {
        vm.Error = "";
        NormalizePaymentInputs();
        if (!vm.Validate(out var error))
        {
            vm.Error = error;
            return;
        }
        vm.ReviewStep = true;
        vm.Status = "Verifica los datos antes de confirmar el pago simulado.";
    }

    void Edit(object? sender, EventArgs e)
    {
        vm.ReviewStep = false;
        vm.Status = "";
    }

    async Task<(string Name, string Email)> CurrentIdentity(CancellationToken ct)
    {
        var me = await api.Authorized(HttpMethod.Get, "auth/me", ct: ct);
        var user = me.Field("user");
        var firstName = user.Field("first_name").Text() ?? "";
        var lastName = user.Field("last_name").Text() ?? "";
        var email = user.Field("email").Text() ?? "";
        var name = $"{firstName} {lastName}".Trim();
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(email))
            throw new InvalidDataException("No se pudo cargar tu perfil para registrar la compra.");
        return (name, email);
    }

    async void Pay(object? sender, EventArgs e)
    {
        string validationError = "";
        NormalizePaymentInputs();
        if (busy || !vm.Validate(out validationError))
        {
            if (!string.IsNullOrWhiteSpace(validationError)) vm.Error = validationError;
            return;
        }

        busy = true;
        vm.Processing = true;
        vm.Error = "";
        vm.Status = "Revalidando cupos...";

        try
        {
            if (!await LoginPage.Ensure(this, api)) return;
            var totalVisitors = vm.Adults + vm.Children;
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(45));

            var slots = await api.Slots(vm.CatalogId, vm.Date, totalVisitors, timeout.Token);
            var timeToMatch = NormalizeSlotTime(vm.TimeSlot);
            var selected = slots.FirstOrDefault(slot => NormalizeSlotTime(slot.Time) == timeToMatch);

            // Alineado con la web: solo bloqueamos si el mismo horario existe y viene explícitamente sin cupos.
            // Si el backend rechaza por stock durante checkout, ese mensaje se muestra como fuente de verdad.
            if (selected is not null && (!selected.Available || selected.Capacity < totalVisitors))
                throw new InvalidOperationException("El turno ya no tiene cupos suficientes. Cambia el horario antes de pagar.");

            vm.Status = "Registrando tus datos...";
            var (name, email) = await CurrentIdentity(timeout.Token);
            await api.RegisterClientWeb(name, email, vm.Identificacion.Trim(), vm.Telefono.Trim(), timeout.Token);

            vm.Status = "Procesando pago simulado...";
            var slotPart = TimeOnly.TryParse(vm.TimeSlot, out var time)
                ? time.ToString("HHmm")
                : new string((vm.TimeSlot ?? string.Empty).Where(char.IsDigit).Take(4).ToArray()).PadRight(4, '0');

            var draft = new Draft(vm.AttractionId, vm.Date, vm.TimeSlot, $"slot-{vm.Date.Replace("-", "")}-{slotPart}", vm.Adults, vm.Children);
            var reservationId = await flow.Submit(draft);
            await Shell.Current.GoToAsync("voucher", new ShellNavigationQueryParameters { ["id"] = reservationId });
        }
        catch (ApiError ex)
        {
            vm.Error = ex.Message;
        }
        catch (Exception ex)
        {
            vm.Error = ex.Message;
        }
        finally
        {
            vm.Processing = false;
            busy = false;
        }
    }
}

