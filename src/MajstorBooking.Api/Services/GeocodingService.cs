using System.Globalization;
using System.Text.Json;
using MajstorBooking.Api.Common;
using MajstorBooking.Api.Data;
using MajstorBooking.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace MajstorBooking.Api.Services;

/// <summary>
/// Pretvara adresu u koordinate. Javni Nominatim dozvoljava najviše jedan upit u sekundi za celu
/// aplikaciju i traži čuvanje rezultata, pa se svaka adresa traži samo jednom.
/// Pravila: https://operations.osmfoundation.org/policies/nominatim/
/// </summary>
public class GeocodingService(HttpClient http, AppDbContext db, TravelOptions options, LocalClock clock, ILogger<GeocodingService> log)
{
    private static readonly SemaphoreSlim OneAtATime = new(1, 1);
    private static readonly TimeSpan Pause = TimeSpan.FromMilliseconds(1100);
    private static DateTime _lastCallUtc = DateTime.MinValue;

    public static string Key(string address, string city) =>
        string.Join(' ', $"{Helpers.ToSearchText(address)} | {Helpers.ToSearchText(city)}"
            .Split(' ', StringSplitOptions.RemoveEmptyEntries));

    public async Task<Place> FindAsync(string address, string city)
    {
        address = address.Trim();
        city = city.Trim();
        var key = Key(address, city);
        if (await db.Places.AsNoTracking().SingleOrDefaultAsync(p => p.Query == key) is { } known)
            return known;

        var place = await LookUpAsync(address, city)
            ?? throw AppException.NotFound("Adresu nismo pronašli. Proverite naziv ulice i grada.");
        place.Query = key;
        place.CreatedAtUtc = clock.UtcNow;
        db.Places.Add(place);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Istu adresu je u međuvremenu sačuvao drugi zahtev.
            db.Entry(place).State = EntityState.Detached;
            return await db.Places.AsNoTracking().SingleAsync(p => p.Query == key);
        }
        return place;
    }

    private async Task<Place?> LookUpAsync(string address, string city)
    {
        // Nivoi 26-30 su ulica i kućni broj; sve ispod toga je naselje ili grad.
        const int streetRank = 26;
        var exact = await QueryAsync($"street={Uri.EscapeDataString(address)}&city={Uri.EscapeDataString(city)}")
            ?? await QueryAsync($"q={Uri.EscapeDataString($"{address}, {city}")}");
        if (exact is not null && exact.Value.Rank >= streetRank) return exact.Value.Place;

        var center = exact ?? await QueryAsync($"city={Uri.EscapeDataString(city)}");
        if (center is null) return null;
        center.Value.Place.IsApproximate = true;
        return center.Value.Place;
    }

    private async Task<(Place Place, int Rank)?> QueryAsync(string query)
    {
        await OneAtATime.WaitAsync();
        try
        {
            var wait = _lastCallUtc + Pause - DateTime.UtcNow;
            if (wait > TimeSpan.Zero) await Task.Delay(wait);

            using var response = await http.GetAsync(
                $"{options.GeocoderUrl.TrimEnd('/')}/search?format=jsonv2&limit=1&countrycodes={options.CountryCodes}&accept-language=sr-Latn&{query}");
            response.EnsureSuccessStatusCode();
            using var json = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
            if (json.RootElement.GetArrayLength() == 0) return null;

            var first = json.RootElement[0];
            return (new Place
            {
                Query = "",
                Latitude = double.Parse(first.GetProperty("lat").GetString()!, CultureInfo.InvariantCulture),
                Longitude = double.Parse(first.GetProperty("lon").GetString()!, CultureInfo.InvariantCulture),
                Label = ShortLabel(first.GetProperty("display_name").GetString()!)
            }, first.GetProperty("place_rank").GetInt32());
        }
        catch (Exception e) when (e is HttpRequestException or OperationCanceledException or JsonException
            or KeyNotFoundException or InvalidOperationException or FormatException)
        {
            log.LogWarning(e, "Traženje adrese nije uspelo");
            throw new AppException(StatusCodes.Status503ServiceUnavailable,
                "Servis za mape trenutno ne odgovara, pa adresu ne možemo da proverimo.", "maps-down");
        }
        finally
        {
            _lastCallUtc = DateTime.UtcNow;
            OneAtATime.Release();
        }
    }

    /// <summary>Pun naziv ide do države; prva četiri dela su dovoljna da korisnik prepozna mesto.</summary>
    private static string ShortLabel(string name)
    {
        var label = string.Join(", ", name.Split(", ").Take(4));
        return label.Length <= 200 ? label : label[..200];
    }
}
