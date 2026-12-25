namespace MajstorBooking.Api.Services;

/// <summary>Podešavanja iz odeljka "Travel" u appsettings.json.</summary>
public class TravelOptions
{
    /// <summary>Pretvara adresu u koordinate (Nominatim).</summary>
    public string GeocoderUrl { get; set; } = "https://nominatim.openstreetmap.org";
    /// <summary>Računa vreme vožnje (OSRM).</summary>
    public string RouterUrl { get; set; } = "https://router.project-osrm.org";
    /// <summary>Email ili adresa sajta. Pravila servisa traže da se aplikacija predstavi.</summary>
    public string Contact { get; set; } = "";
    public string CountryCodes { get; set; } = "rs";
    /// <summary>Servis računa praznu cestu; ovim se dodaje gužva.</summary>
    public double TrafficFactor { get; set; } = 1.2;
    /// <summary>Koliko se računa kad lokacija nije poznata.</summary>
    public int DefaultMinutes { get; set; } = 30;

    public string UserAgent => $"MajstorBooking/1.0 ({(Contact.Length > 0 ? Contact : "razvojna verzija")})";
}
