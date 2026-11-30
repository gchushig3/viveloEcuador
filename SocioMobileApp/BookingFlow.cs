using System.Net;
using System.Text.Json;

namespace SocioMobileApp;

public sealed class BookingFlow(Api api)
{
    readonly SemaphoreSlim gate = new(1);
    static string StorageKey(Session session) => $"purchase-{session.Owner}";
    public async Task<Attempt?> Pending()
    {
        var session = await api.Current();
        if (session is null) return null;
        var raw = await SecureStorage.Default.GetAsync(StorageKey(session));
        return raw is null ? null : JsonSerializer.Deserialize<Attempt>(raw);
    }
    public async Task<Guid> Submit(Draft draft)
    {
        await gate.WaitAsync();
        try
        {
            var session = await api.Current() ?? throw new InvalidOperationException("Inicia sesión.");
            var storageKey = StorageKey(session);
            var pending = await Pending();
            if (pending is not null && pending.Draft != draft)
                throw new InvalidOperationException("Recupera primero tu intento anterior desde Mis reservas.");
            var attempt = pending ?? new Attempt(draft, Guid.NewGuid().ToString(), "prepare");
            async Task Save(string stage)
            {
                attempt = attempt with { Stage = stage };
                await SecureStorage.Default.SetAsync(storageKey, JsonSerializer.Serialize(attempt));
            }
            if (attempt.Stage == "prepare")
            {
                await Save("prepare");
                await api.Authorized(HttpMethod.Delete, "cart");
                await Save("add");
            }
            if (attempt.Stage == "add")
            {
                try { await api.Authorized(HttpMethod.Post, "cart/items", draft, attempt.Key); }
                catch (ApiError e) when (e.Status is HttpStatusCode.BadRequest or HttpStatusCode.Conflict or HttpStatusCode.NotFound)
                {
                    SecureStorage.Default.Remove(storageKey);
                    throw;
                }
                await Save("checkout");
            }
            var result = await api.Authorized(HttpMethod.Post, "cart/checkout", new {}, attempt.Key);
            if (!Guid.TryParse(result.Field("reservationId").Text(), out var id))
                throw new InvalidDataException("Respuesta de checkout incompleta. Conservamos el intento para recuperarlo.");
            SecureStorage.Default.Remove(storageKey);
            return id;
        }
        finally { gate.Release(); }
    }
}
