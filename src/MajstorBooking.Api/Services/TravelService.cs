using System.Globalization;
using System.Text.Json;
using MajstorBooking.Api.Data;
using MajstorBooking.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace MajstorBooking.Api.Services;

public record Leg(int Minutes, double Km);

/// <summary>
/// Vreme vožnje između mesta. Putanje se čuvaju u bazi. Ako servis ne radi, vreme se procenjuje
/// po vazdušnoj liniji, pa zakazivanje nikad ne staje zbog mapa.
/// </summary>
public class TravelService(HttpClient http, IServiceScopeFactory scopes, TravelOptions options, ILogger<TravelService> log)
{
    private const int MaxPlacesPerCall = 40;
    private static readonly TimeSpan RetryAfter = TimeSpan.FromMinutes(1);
    private static long _pausedUntilTicks;

    /// <summary>Vraća traženi put za svaki par mesta.</summary>
    public async Task<Dictionary<(int From, int To), Leg>> GetLegsAsync(
        IEnumerable<Place> places, IEnumerable<(int From, int To)> pairs)
    {
        var byId = places.DistinctBy(p => p.Id).ToDictionary(p => p.Id);
        var wanted = pairs.Where(p => p.From != p.To).Distinct().ToList();
        var result = new Dictionary<(int, int), Leg>();
        if (wanted.Count == 0) return result;

        // Poseban DbContext: čuvanje putanja ne sme da upiše i nedovršene izmene zahteva.
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var ids = byId.Keys.ToList();
        var known = await db.TravelTimes.AsNoTracking()
            .Where(t => ids.Contains(t.FromPlaceId) && ids.Contains(t.ToPlaceId))
            .ToDictionaryAsync(t => (t.FromPlaceId, t.ToPlaceId));

        var missing = wanted.Where(p => !known.ContainsKey(p)).ToList();
        while (missing.Count > 0)
        {
            // Jedan poziv vraća sve kombinacije, pa krećemo od mesta kojem fali najviše putanja.
            var hub = missing.SelectMany(p => new[] { p.From, p.To }).GroupBy(id => id).MaxBy(g => g.Count())!.Key;
            var batch = missing.Where(p => p.From == hub || p.To == hub).SelectMany(p => new[] { p.From, p.To })
                .Distinct().Where(id => id != hub).Take(MaxPlacesPerCall - 1).Prepend(hub).ToHashSet();
            missing.RemoveAll(p => batch.Contains(p.From) && batch.Contains(p.To));
            var fetched = await FetchAsync(batch.Select(id => byId[id]).ToList());
            foreach (var t in fetched.Where(t => known.TryAdd((t.FromPlaceId, t.ToPlaceId), t)))
                db.TravelTimes.Add(t);
        }
        if (db.ChangeTracker.HasChanges())
        {
            try { await db.SaveChangesAsync(); }
            catch (DbUpdateException) { /* iste putanje je upravo sačuvao drugi zahtev */ }
        }

        foreach (var pair in wanted)
            result[pair] = known.TryGetValue(pair, out var t)
                ? new Leg((int)Math.Ceiling(t.Seconds * options.TrafficFactor / 60), Math.Round(t.Meters / 1000.0, 1))
                : Guess(byId[pair.From], byId[pair.To]);
        return result;
    }

    private async Task<List<TravelTime>> FetchAsync(List<Place> places)
    {
        if (DateTime.UtcNow.Ticks < Interlocked.Read(ref _pausedUntilTicks)) return [];
        try
        {
            var coordinates = string.Join(';', places.Select(p =>
                string.Create(CultureInfo.InvariantCulture, $"{p.Longitude:F6},{p.Latitude:F6}")));
            using var response = await http.GetAsync(
                $"{options.RouterUrl.TrimEnd('/')}/table/v1/driving/{coordinates}?annotations=duration,distance");
            response.EnsureSuccessStatusCode();
            using var json = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
            var durations = json.RootElement.GetProperty("durations");
            var distances = json.RootElement.GetProperty("distances");

            var result = new List<TravelTime>();
            for (var i = 0; i < places.Count; i++)
            for (var j = 0; j < places.Count; j++)
            {
                // null znači da put ne postoji (npr. pogrešno postavljena tačka).
                if (i == j || durations[i][j].ValueKind != JsonValueKind.Number || distances[i][j].ValueKind != JsonValueKind.Number)
                    continue;
                result.Add(new TravelTime
                {
                    FromPlaceId = places[i].Id, ToPlaceId = places[j].Id,
                    Seconds = (int)durations[i][j].GetDouble(), Meters = (int)distances[i][j].GetDouble()
                });
            }
            return result;
        }
        catch (Exception e) when (e is HttpRequestException or OperationCanceledException or JsonException
            or KeyNotFoundException or InvalidOperationException or IndexOutOfRangeException)
        {
            log.LogWarning(e, "Računanje putanje nije uspelo; sledeći minut se koristi procena");
            Interlocked.Exchange(ref _pausedUntilTicks, (DateTime.UtcNow + RetryAfter).Ticks);
            return [];
        }
    }

    /// <summary>Procena bez servisa: put je oko 40% duži od vazdušne linije, a brzina zavisi od daljine.</summary>
    private static Leg Guess(Place a, Place b)
    {
        static double Rad(double d) => d * Math.PI / 180;
        var h = Math.Pow(Math.Sin(Rad(b.Latitude - a.Latitude) / 2), 2)
            + Math.Cos(Rad(a.Latitude)) * Math.Cos(Rad(b.Latitude)) * Math.Pow(Math.Sin(Rad(b.Longitude - a.Longitude) / 2), 2);
        var km = 2 * 6371 * Math.Asin(Math.Sqrt(h)) * 1.4;
        var minutes = Math.Min(km, 10) / 25 * 60 + Math.Max(km - 10, 0) / 65 * 60;
        return new Leg((int)Math.Ceiling(minutes), Math.Round(km, 1));
    }
}
