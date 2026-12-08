using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SocioMobileApp;

public static class Fields
{
    public static JsonElement Field(this JsonElement source, string name) =>
        source.ValueKind == JsonValueKind.Object && source.TryGetProperty(name, out var value) ? value : default;

    public static string? Text(this JsonElement value) => value.ValueKind switch
    {
        JsonValueKind.String => value.GetString(),
        JsonValueKind.Number => value.GetRawText(),
        _ => null
    };

    public static decimal? Money(this JsonElement value) =>
        decimal.TryParse(value.Text(), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var number) ? number : null;

    public static JsonElement[] List(this JsonElement value) =>
        value.ValueKind == JsonValueKind.Array ? value.EnumerateArray().ToArray() : throw new InvalidDataException("Lista no valida en la respuesta del servidor.");
}

public sealed class Attraction
{
    [JsonExtensionData] public Dictionary<string, JsonElement> Fields { get; set; } = new();
    JsonElement Get(string key) => Fields.GetValueOrDefault(key);
    public string? Id => Get("id").Text();
    public string? AttractionId => Get("atr_id").Text();
    public string Name => Get("nombre").Text() ?? Get("name").Text() ?? "Sin nombre";
    public string? City => Get("city").Text();
    public string? Description => Get("description").Text() ?? Get("short_description").Text();
    JsonElement Price => Fields.ContainsKey("price") ? Get("price") : Get("precio");
    public decimal? Adult => Price.Field("adult").Money() ?? Price.Money();
    public decimal? Child => Price.Field("child").Money();
    public string? Currency => Price.Field("currency").Text();
    public string PriceText => Adult is decimal price && Currency is not null ? $"{Currency} {price:N2}" : "Precio no disponible";
    public string? Photo
    {
        get
        {
            var photos = Get("photos");
            if (photos.ValueKind != JsonValueKind.Array) return null;
            foreach (var photo in photos.EnumerateArray())
                if (Uri.TryCreate(photo.Text() ?? photo.Field("url").Text(), UriKind.Absolute, out var uri) && uri.Scheme == "https") return uri.AbsoluteUri;
            return null;
        }
    }
}

public sealed record Slot(string Time, int? Capacity, bool Available)
{
    public string Label => Capacity.HasValue ? $"{Time} - {Capacity} cupos" : $"{Time} - cupos no disponibles";
}
public sealed record Draft(string AttractionId, string Date, string TimeSlot, string SlotId, int Adults, int Children);
public sealed record Attempt(Draft Draft, string Key, string Stage);
public sealed record Session(string Owner, string Access, string Refresh);
public sealed record Ticket(Guid Id, string State, string? Checkin, string? Cancellation, string Amount, string Schedule, DateTimeOffset? FirstStart)
{
    static readonly HashSet<string> NoCancellationStatuses = new(StringComparer.OrdinalIgnoreCase)
    { "NONE", "NOT_REQUESTED", "NO_REQUEST", "N/A" };

    static readonly HashSet<string> InProgressCancellationStatuses = new(StringComparer.OrdinalIgnoreCase)
    { "CANCELLING", "CANCEL_REQUESTED", "REFUND_REQUESTED", "PENDING", "PROCESSING", "REQUESTED", "INITIATED" };

    public bool CancellationInProgress => !string.IsNullOrWhiteSpace(Cancellation)
        && InProgressCancellationStatuses.Contains(Cancellation)
        && !string.Equals(State, "CANCELLED", StringComparison.OrdinalIgnoreCase);

    public string Status => Checkin is not null
        ? "Asistencia registrada"
        : CancellationInProgress
            ? "Cancelación en proceso"
            : State switch
            {
                "CONFIRMED" => "Confirmada",
                "CANCELLED" => "Cancelada",
                "PENDING" => "Pendiente de confirmación",
                _ => State,
            };

    public bool Valid => State == "CONFIRMED" && Checkin is null;
    public bool CanCancel => Valid && !CancellationInProgress && FirstStart >= DateTimeOffset.UtcNow.AddHours(24);
    public bool CanRequestCancel => CanCancel;

    static string? ReadCancellationStatus(JsonElement json)
    {
        var cancellation = json.Field("cancellation");
        if (cancellation.ValueKind != JsonValueKind.Object) return null;

        var topLevel = cancellation.Field("status").Text();
        var refund = cancellation.Field("refund").Field("status").Text();
        var stock = cancellation.Field("stock_restoration").Field("status").Text();

        var candidate = topLevel ?? refund ?? stock;
        if (string.IsNullOrWhiteSpace(candidate)) return null;
        if (NoCancellationStatuses.Contains(candidate)) return null;
        if (string.Equals(candidate, "RESTORED", StringComparison.OrdinalIgnoreCase)
            && string.Equals(refund, "PROCESSED", StringComparison.OrdinalIgnoreCase))
            return "CANCELLED";
        return candidate;
    }

    public static Ticket Parse(JsonElement json)
    {
        var payload = json.Field("payload");
        var starts = payload.Field("lines").List().Select(line =>
        {
            var text = $"{line.Field("date").Text()}T{line.Field("timeSlot").Text()}-05:00";
            var formats = new[] { "yyyy-MM-dd'T'HH:mmzzz", "yyyy-MM-dd'T'HH:mm:sszzz" };
            return DateTimeOffset.TryParseExact(text, formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var start) ? (DateTimeOffset?)start : null;
        }).ToArray();
        var first = starts.Length > 0 && starts.All(s => s.HasValue) ? starts.Min() : null;
        var cents = payload.Field("amountCents").Money();
        return new(Guid.Parse(json.Field("reservationId").Text()!), json.Field("state").Text() ?? "Estado desconocido",
            json.Field("checkin_en").Text(), ReadCancellationStatus(json),
            cents.HasValue ? $"{payload.Field("currency").Text()} {cents / 100:N2}" : "Importe no disponible",
            string.Join(" - ", starts.Select(s => s?.ToString("dd/MM/yyyy HH:mm") ?? "Horario no disponible")), first);
    }
}



