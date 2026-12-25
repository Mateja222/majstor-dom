namespace MajstorBooking.Api.Common;

/// <summary>
/// Termini i radno vreme se čuvaju kao lokalno vreme (podrazumevano Europe/Belgrade),
/// jer "ponedeljak u 9" mora ostati 9 sati i posle pomeranja sata.
/// </summary>
public class LocalClock(IConfiguration config, TimeProvider time)
{
    private readonly TimeZoneInfo _zone =
        TimeZoneInfo.FindSystemTimeZoneById(config["TimeZone"] ?? "Europe/Belgrade");

    public DateTime UtcNow => time.GetUtcNow().UtcDateTime;

    public DateTime Now => TimeZoneInfo.ConvertTimeFromUtc(UtcNow, _zone);

    /// <summary>Prihvata i "2027-01-11T09:00:00" (lokalno) i vreme sa zonom ("...Z", "+01:00").</summary>
    public DateTime ToLocal(DateTime value)
    {
        var local = value.Kind == DateTimeKind.Unspecified
            ? value
            : TimeZoneInfo.ConvertTimeFromUtc(value.ToUniversalTime(), _zone);
        // Sekunde nemaju smisla za zakazivanje.
        return new DateTime(local.Year, local.Month, local.Day, local.Hour, local.Minute, 0);
    }
}
