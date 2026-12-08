using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace SocioMobileApp;

public sealed class ApiError(HttpStatusCode status, string message) : Exception(message)
{
    public HttpStatusCode Status { get; } = status;
}

public sealed class Api
{
    readonly HttpClient http = new() { BaseAddress = new("https://api-gateway.yellowsky-d7d7b363.brazilsouth.azurecontainerapps.io/api/v1/"), Timeout = Timeout.InfiniteTimeSpan };
    readonly SemaphoreSlim refresh = new(1);
    static readonly JsonSerializerOptions json = new(JsonSerializerDefaults.Web);

    public async Task<Session?> Current()
    {
        var raw = await SecureStorage.Default.GetAsync("session");
        return raw is null ? null : JsonSerializer.Deserialize<Session>(raw);
    }

    async Task<JsonElement> Send(HttpMethod method, string path, object? body, string? key, string? token, CancellationToken ct)
    {
        using var message = new HttpRequestMessage(method, path);
        message.Headers.Accept.Add(new("application/json"));
        message.Headers.Add("X-Correlation-Id", Guid.NewGuid().ToString());
        if (key is not null) message.Headers.Add("Idempotency-Key", key);
        if (token is not null) message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (body is not null) message.Content = JsonContent.Create(body, options: json);
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
        deadline.CancelAfter(TimeSpan.FromSeconds(method == HttpMethod.Get ? 20 : 45));
        try
        {
            using var response = await http.SendAsync(message, deadline.Token);
            var text = await response.Content.ReadAsStringAsync(deadline.Token);
            JsonElement data = default;
            if (!string.IsNullOrWhiteSpace(text))
            {
                try { data = JsonSerializer.Deserialize<JsonElement>(text); }
                catch (JsonException) when (!response.IsSuccessStatusCode) { }
            }
            if (!response.IsSuccessStatusCode)
                throw new ApiError(response.StatusCode, data.Field("detail").Text() ?? data.Field("message").Text() ?? $"El servidor respondió HTTP {(int)response.StatusCode}.");
            return data;
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            throw new IOException(method == HttpMethod.Get ? "El servidor tardó demasiado en responder. Vuelve a intentarlo." : "Tiempo de espera agotado. Revisa el estado de tu intento.");
        }
        catch (HttpRequestException e)
        {
            throw new IOException("No se pudo conectar con el servidor.", e);
        }
    }

    static string Required(JsonElement obj, string name) => obj.Field(name).Text() ?? throw new InvalidDataException("Respuesta de sesión incompleta.");

    public Task Register(string firstName, string lastName, string email, string password) =>
        Send(HttpMethod.Post, "auth/register", new { first_name = firstName, last_name = lastName, email, password }, null, null, default);

    public async Task Login(string email, string password)
    {
        var data = await Send(HttpMethod.Post, "auth/login", new { email, password }, null, null, default);
        var access = Required(data, "access_token");
        var me = await Send(HttpMethod.Get, "auth/me", null, null, access, default);
        await Store(new(Required(me.Field("user"), "id"), access, Required(data, "refresh_token")));
    }

    static Task Store(Session s) => SecureStorage.Default.SetAsync("session", JsonSerializer.Serialize(s));

    public async Task Logout()
    {
        var s = await Current();
        try { if (s is not null) await Send(HttpMethod.Post, "auth/logout", new { }, null, s.Access, default); }
        finally { SecureStorage.Default.Remove("session"); }
    }

    public async Task<JsonElement> Authorized(HttpMethod method, string path, object? body = null, string? key = null, CancellationToken ct = default)
    {
        var s = await Current() ?? throw new ApiError(HttpStatusCode.Unauthorized, "Inicia sesión para continuar.");
        try { return await Send(method, path, body, key, s.Access, ct); }
        catch (ApiError e) when (e.Status == HttpStatusCode.Unauthorized)
        {
            await refresh.WaitAsync(ct);
            try
            {
                var current = await Current();
                if (current?.Owner != s.Owner) throw;
                if (s.Access == current.Access)
                {
                    JsonElement pair;
                    try { pair = await Send(HttpMethod.Post, "auth/refresh", new { refresh_token = s.Refresh }, null, null, ct); }
                    catch (ApiError failure) when (failure.Status == HttpStatusCode.Unauthorized) { SecureStorage.Default.Remove("session"); throw; }
                    current = s with { Access = Required(pair, "access_token"), Refresh = Required(pair, "refresh_token") };
                    await Store(current);
                }
                s = current;
            }
            finally { refresh.Release(); }
            return await Send(method, path, body, key, s.Access, ct);
        }
    }

    public async Task<List<Attraction>> Catalog(CancellationToken ct)
    {
        List<Attraction> items = [];
        for (var page = 1; ; page++)
        {
            var result = await Send(HttpMethod.Get, $"catalog/atracciones?page={page}&limit=20", null, null, null, ct);
            var list = result.ValueKind == JsonValueKind.Array ? result : result.Field("data");
            foreach (var item in list.List())
                if (item.ValueKind == JsonValueKind.Object && item.Deserialize<Attraction>() is { } attraction) items.Add(attraction);
            if (!result.Field("metadata").Field("total_pages").TryNumber(out var pages) || page >= pages) return items;
        }
    }

    public async Task<List<Attraction>> SearchCatalog(string? destination, string? date, CancellationToken ct)
    {
        List<Attraction> items = [];
        for (var page = 1; ; page++)
        {
            var body = new Dictionary<string, object?>
            {
                ["page"] = page,
                ["limit"] = 50,
                ["sort"] = "POPULARITY",
            };
            if (!string.IsNullOrWhiteSpace(destination)) body["query"] = destination.Trim();
            if (!string.IsNullOrWhiteSpace(date))
            {
                body["fecha_inicio"] = date;
                body["adult_count"] = 1;
            }

            var result = await Send(HttpMethod.Post, "catalog/atracciones/search", body, null, null, ct);
            var list = result.Field("data");
            foreach (var item in list.List())
                if (item.ValueKind == JsonValueKind.Object && item.Deserialize<Attraction>() is { } attraction) items.Add(attraction);
            if (!result.Field("metadata").Field("total_pages").TryNumber(out var pages) || page >= pages) return items;
        }
    }

    public async Task<Attraction> Detail(string id, CancellationToken ct) =>
        (await Send(HttpMethod.Get, $"catalog/atracciones/{Uri.EscapeDataString(id)}", null, null, null, ct)).Deserialize<Attraction>() ?? throw new InvalidDataException("Detalle no disponible.");

    public async Task RegisterClientWeb(string nombre, string email, string identificacion, string telefono, CancellationToken ct)
    {
        await Authorized(HttpMethod.Post, "clients/web/register", new
        {
            nombre,
            email,
            identificacion,
            telefono,
        }, ct: ct);
    }

    public async Task<List<Slot>> Slots(string id, string date, int persons, CancellationToken ct)
    {
        var path = new StringBuilder();
        path.Append("catalog/atracciones/").Append(Uri.EscapeDataString(id)).Append("/disponibilidad?fecha=")
            .Append(Uri.EscapeDataString(date)).Append("&personas=")
            .Append(Math.Max(1, persons));
        var data = await Send(HttpMethod.Get, path.ToString(), null, null, null, ct);
        return data.Field("horarios").List().Select(s =>
        {
            var capacity = s.Field("available_spots").TryNumber(out var n) && n >= 0 ? (int?)n : null;
            var available = capacity > 0 && s.Field("disponible").ValueKind == JsonValueKind.True
                && s.Field("status").Text() != "AGOTADO";
            return new Slot(s.Field("hora").Text() ?? "", capacity, available);
        }).Where(s => s.Time.Length >= 5).ToList();
    }

    public async Task<List<Ticket>> History(CancellationToken ct) =>
        (await Authorized(HttpMethod.Get, "cart/reservations", ct: ct)).List().Select(Ticket.Parse).ToList();
}

static class Numbers
{
    public static bool TryNumber(this JsonElement e, out int n) => int.TryParse(e.Text(), out n);
}
