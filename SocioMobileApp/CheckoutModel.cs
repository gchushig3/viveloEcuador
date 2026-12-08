using CommunityToolkit.Mvvm.ComponentModel;

namespace SocioMobileApp;

public partial class CheckoutModel : ObservableObject
{
    [ObservableProperty] Attraction? item;
    [ObservableProperty] string catalogId = "";
    [ObservableProperty] string attractionId = "";
    [ObservableProperty] string date = "";
    [ObservableProperty] string timeSlot = "";
    [ObservableProperty] int adults = 1;
    [ObservableProperty] int children;

    [ObservableProperty] string documentType = "cedula";
    [ObservableProperty] string identificacion = "";
    [ObservableProperty] string telefono = "";
    [ObservableProperty] string holder = "";
    [ObservableProperty] string number = "";
    [ObservableProperty] string expiry = "";
    [ObservableProperty] string cvv = "";

    [ObservableProperty] bool reviewStep;
    [ObservableProperty] bool processing;
    [ObservableProperty] string status = "";
    [ObservableProperty] string error = "";

    public string VisitorsText => $"{Adults} adultos, {Children} niños";

    public string TotalText
    {
        get
        {
            var attraction = Item;
            if (attraction?.Adult is not decimal adult || attraction.Currency is null) return "Precio no disponible";
            var childrenTotal = attraction.Child is decimal child ? child * Children : 0;
            return $"{attraction.Currency} {(adult * Adults + childrenTotal):N2}";
        }
    }

    public bool CanSubmit => ReviewStep && !Processing;

    partial void OnItemChanged(Attraction? value) => OnPropertyChanged(nameof(TotalText));
    partial void OnAdultsChanged(int value)
    {
        OnPropertyChanged(nameof(VisitorsText));
        OnPropertyChanged(nameof(TotalText));
    }
    partial void OnChildrenChanged(int value)
    {
        OnPropertyChanged(nameof(VisitorsText));
        OnPropertyChanged(nameof(TotalText));
    }
    partial void OnReviewStepChanged(bool value) => OnPropertyChanged(nameof(CanSubmit));
    partial void OnProcessingChanged(bool value) => OnPropertyChanged(nameof(CanSubmit));

    public bool Validate(out string message)
    {
        if (string.IsNullOrWhiteSpace(CatalogId) || string.IsNullOrWhiteSpace(AttractionId))
        {
            message = "No se pudo identificar la atracción.";
            return false;
        }
        if (!DateOnly.TryParse(Date, out _))
        {
            message = "La fecha de reserva no es válida.";
            return false;
        }
        if (!TimeOnly.TryParse(TimeSlot, out _))
        {
            message = "El horario seleccionado no es válido.";
            return false;
        }
        if (Adults < 1 || Children < 0 || Adults + Children > 100)
        {
            message = "La cantidad de visitantes no es válida.";
            return false;
        }

        var idDigits = new string(Identificacion.Where(char.IsDigit).ToArray());
        if (DocumentType == "cedula" ? idDigits.Length != 10 : idDigits.Length != 13)
        {
            message = "La identificación no cumple el formato requerido.";
            return false;
        }

        if (!System.Text.RegularExpressions.Regex.IsMatch(Telefono.Trim(), @"^(?=(?:\D*\d){7})\+?[0-9 ()-]{7,30}$"))
        {
            message = "Escribe un teléfono válido.";
            return false;
        }

        if (Holder.Trim().Length < 3 || Holder.Trim().Length > 120)
        {
            message = "Escribe el nombre del titular de la tarjeta.";
            return false;
        }

        var cardDigits = new string(Number.Where(char.IsDigit).ToArray());
        if (cardDigits.Length is < 13 or > 19)
        {
            message = "El número de tarjeta debe tener entre 13 y 19 dígitos.";
            return false;
        }

        if (!System.Text.RegularExpressions.Regex.IsMatch(Expiry.Trim(), @"^(0[1-9]|1[0-2])/\d{2}$"))
        {
            message = "La fecha de expiración debe tener formato MM/YY.";
            return false;
        }
        var month = int.Parse(Expiry[..2]);
        var year = 2000 + int.Parse(Expiry.Substring(3, 2));
        var validUntil = new DateTime(year, month, 1).AddMonths(1);
        if (validUntil <= DateTime.UtcNow)
        {
            message = "La tarjeta ya está expirada.";
            return false;
        }

        if (!System.Text.RegularExpressions.Regex.IsMatch(Cvv.Trim(), @"^\d{3,4}$"))
        {
            message = "El CVV debe tener 3 o 4 dígitos.";
            return false;
        }

        message = "";
        return true;
    }
}
