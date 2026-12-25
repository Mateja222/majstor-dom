namespace MajstorBooking.Api.Domain;

public enum UserRole { Client, Craftsman, Admin }

/// <summary>Jedinica po kojoj se obračunavaju cena i vreme.</summary>
public enum PricingUnit { SquareMeter, Meter, Piece }

public enum RequestStatus
{
    /// <summary>Klijent je poslao zahtev, majstor još nije reagovao.</summary>
    Pending,
    /// <summary>Majstor je otvorio razgovor ili predložio drugi termin.</summary>
    InDiscussion,
    /// <summary>Termin je potvrđen i zauzima kalendar.</summary>
    Approved,
    Rejected,
    Cancelled,
    Completed
}

public class User
{
    public int Id { get; set; }
    public required string Email { get; set; }
    public string PasswordHash { get; set; } = "";
    public required string FullName { get; set; }
    public required string Phone { get; set; }
    public UserRole Role { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    /// <summary>Blokiran korisnik ne može da se prijavi, a majstor se ne vidi na sajtu.</summary>
    public DateTime? BlockedAtUtc { get; set; }
    public string? BlockReason { get; set; }

    public CraftsmanProfile? Craftsman { get; set; }
}

public class Profession
{
    public int Id { get; set; }
    public required string Name { get; set; }
}

public class CraftsmanProfile
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public int ProfessionId { get; set; }
    public Profession Profession { get; set; } = null!;
    public required string City { get; set; }
    /// <summary>Grad malim slovima i bez kvačica, da "nis" pronađe "Niš".</summary>
    public required string CitySearch { get; set; }
    public string? Bio { get; set; }
    public int YearsOfExperience { get; set; }
    /// <summary>Gde sve dolazi, npr. "Niš i okolina do 30 km".</summary>
    public string? ServiceArea { get; set; }
    public string? Warranty { get; set; }
    /// <summary>Naziv fajla u folderu sa slikama.</summary>
    public string? AvatarFile { get; set; }
    /// <summary>Neaktivan majstor se ne vidi u pretrazi i ne prima nove zahteve.</summary>
    public bool IsActive { get; set; } = true;
    /// <summary>Administrator je proverio ko je majstor.</summary>
    public bool IsVerified { get; set; }

    /// <summary>Odakle majstor kreće. Vidi je samo on.</summary>
    public string? BaseAddress { get; set; }
    public string? BaseCity { get; set; }
    public int? BasePlaceId { get; set; }
    public Place? BasePlace { get; set; }
    public int? MaxDistanceKm { get; set; }
    /// <summary>Parkiranje i iznošenje alata, dodaje se na svaku vožnju između poslova.</summary>
    public int TravelBufferMinutes { get; set; } = 10;

    /// <summary>
    /// Menja se pri svakoj promeni zauzetosti. Ako dva zahteva istovremeno pokušaju
    /// da zauzmu kalendar, drugi upis pada umesto da nastane dupli termin.
    /// </summary>
    public Guid CalendarVersion { get; set; } = Guid.NewGuid();

    public List<CraftsmanService> Services { get; set; } = [];
    public List<WorkingHours> WorkingHours { get; set; } = [];
    public List<TimeOff> TimeOffs { get; set; } = [];
    public List<WorkPhoto> Photos { get; set; } = [];
    /// <summary>Gradovi sa spiska u kojima radi; matični grad se podrazumeva.</summary>
    public List<City> Cities { get; set; } = [];
    public List<Review> Reviews { get; set; } = [];
}

public class City
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public required string Search { get; set; }
}

public class Review
{
    public int Id { get; set; }
    public int BookingRequestId { get; set; }
    public BookingRequest BookingRequest { get; set; } = null!;
    public int CraftsmanId { get; set; }
    public CraftsmanProfile Craftsman { get; set; } = null!;
    /// <summary>1-5</summary>
    public int Rating { get; set; }
    public string? Comment { get; set; }
    public string? Reply { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public List<ReviewReport> Reports { get; set; } = [];
}

/// <summary>Prijava neprimerene recenzije. Isti korisnik prijavljuje jednu recenziju jednom.</summary>
public class ReviewReport
{
    public int Id { get; set; }
    public int ReviewId { get; set; }
    public Review Review { get; set; } = null!;
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public required string Reason { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    /// <summary>Administrator je pregledao prijavu i ostavio recenziju.</summary>
    public bool IsResolved { get; set; }
}

/// <summary>Slika izvedenog rada u galeriji majstora.</summary>
public class WorkPhoto
{
    public int Id { get; set; }
    public int CraftsmanId { get; set; }
    public required string File { get; set; }
    public string? Caption { get; set; }
}

public class CraftsmanService
{
    public int Id { get; set; }
    public int CraftsmanId { get; set; }
    public CraftsmanProfile Craftsman { get; set; } = null!;
    public required string Name { get; set; }
    public string? Description { get; set; }
    /// <summary>Okvirno trajanje usluge. Kod obračuna po jedinici: priprema, bez obzira na količinu.</summary>
    public int DurationMinutes { get; set; }
    /// <summary>Početna cena. Kod obračuna po jedinici: deo koji se ne menja sa količinom.</summary>
    public decimal? PriceFrom { get; set; }
    /// <summary>null = cela usluga ima jednu cenu i trajanje.</summary>
    public PricingUnit? Unit { get; set; }
    public decimal? PricePerUnit { get; set; }
    public decimal? MinutesPerUnit { get; set; }
    /// <summary>Šta klijent treba da izmeri, npr. "površina zidova".</summary>
    public string? QuantityHint { get; set; }
    /// <summary>Ako posao ne stane u radni dan, nastavlja se sledećeg.</summary>
    public bool CanSplit { get; set; }
    public bool IsActive { get; set; } = true;
}

/// <summary>Jedan radni interval. Više intervala istog dana = pauza između njih.</summary>
public class WorkingHours
{
    public int Id { get; set; }
    public int CraftsmanId { get; set; }
    public DayOfWeek Day { get; set; }
    public TimeOnly Start { get; set; }
    public TimeOnly End { get; set; }
}

/// <summary>Period kada majstor ne radi (odmor, bolovanje, privatne obaveze).</summary>
public class TimeOff
{
    public int Id { get; set; }
    public int CraftsmanId { get; set; }
    public DateTime StartsAt { get; set; }
    public DateTime EndsAt { get; set; }
    public string? Reason { get; set; }
}

public class BookingRequest
{
    public int Id { get; set; }
    public int ClientId { get; set; }
    public User Client { get; set; } = null!;
    public int CraftsmanId { get; set; }
    public CraftsmanProfile Craftsman { get; set; } = null!;
    /// <summary>null = posao nije u ponudi, nego ga je klijent opisao.</summary>
    public int? ServiceId { get; set; }
    public CraftsmanService? Service { get; set; }
    /// <summary>Kratak naziv posla kog nema u ponudi.</summary>
    public string? CustomTitle { get; set; }

    /// <summary>Za posao bez usluge, dok se ne dogovori ponuda, ovo je samo željeni dan (bez delova u kalendaru).</summary>
    public DateTime StartsAt { get; set; }
    public DateTime EndsAt { get; set; }
    /// <summary>Drugi termin koji je majstor predložio, dok ga klijent ne prihvati.</summary>
    public DateTime? ProposedStartsAt { get; set; }
    public DateTime? ProposedEndsAt { get; set; }
    public decimal? ProposedPrice { get; set; }

    /// <summary>Kada se tačno radi. Posao kroz više dana ima više delova.</summary>
    public List<WorkSegment> Segments { get; set; } = [];

    /// <summary>Količina i cena u trenutku slanja; kasnija promena cenovnika ih ne menja.</summary>
    public decimal? Quantity { get; set; }
    public PricingUnit? Unit { get; set; }
    public decimal? EstimatedPrice { get; set; }
    /// <summary>Cenu je ponudio majstor, a klijent prihvatio; nije više samo procena iz cenovnika.</summary>
    public bool IsPriceAgreed { get; set; }

    /// <summary>null = adresa nije mogla da se proveri na mapi.</summary>
    public int? PlaceId { get; set; }
    public Place? Place { get; set; }
    /// <summary>Majstor je potvrdio da stiže iako procena puta kaže drugačije.</summary>
    public bool IgnoreTravel { get; set; }

    public required string Address { get; set; }
    public required string Description { get; set; }
    public RequestStatus Status { get; set; } = RequestStatus.Pending;
    /// <summary>Razlog odbijanja ili otkazivanja.</summary>
    public string? StatusReason { get; set; }
    public DateTime CreatedAtUtc { get; set; }

    /// <summary>Štiti od istovremene izmene istog zahteva (npr. odobravanje i otkazivanje).</summary>
    public Guid Version { get; set; } = Guid.NewGuid();

    public List<Message> Messages { get; set; } = [];
    public List<RequestPhoto> Photos { get; set; } = [];
    public Review? Review { get; set; }
    /// <summary>Administrator je uklonio recenziju, pa se za ovaj posao ne može napisati nova.</summary>
    public bool IsReviewRemoved { get; set; }
}

/// <summary>Slika kvara ili prostora. Vide je samo klijent i majstor iz tog zahteva.</summary>
public class RequestPhoto
{
    public int Id { get; set; }
    public int BookingRequestId { get; set; }
    public BookingRequest BookingRequest { get; set; } = null!;
    public required string File { get; set; }
}

/// <summary>Neprekidan deo posla u kalendaru.</summary>
public class WorkSegment
{
    public int Id { get; set; }
    public int BookingRequestId { get; set; }
    public BookingRequest BookingRequest { get; set; } = null!;
    public DateTime StartsAt { get; set; }
    public DateTime EndsAt { get; set; }
    /// <summary>Pripada predlogu majstora koji klijent još nije prihvatio.</summary>
    public bool IsProposed { get; set; }
}

/// <summary>Adresa pronađena na mapi. Čuva se da se isti upit ne bi ponavljao.</summary>
public class Place
{
    public int Id { get; set; }
    public required string Query { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public required string Label { get; set; }
    /// <summary>Ulica nije pronađena, pa se računa od centra mesta.</summary>
    public bool IsApproximate { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}

public class TravelTime
{
    public int FromPlaceId { get; set; }
    public int ToPlaceId { get; set; }
    public int Seconds { get; set; }
    public int Meters { get; set; }
}

public class Message
{
    public int Id { get; set; }
    public int BookingRequestId { get; set; }
    public BookingRequest BookingRequest { get; set; } = null!;
    public int SenderId { get; set; }
    public User Sender { get; set; } = null!;
    public required string Text { get; set; }
    public DateTime SentAtUtc { get; set; }
    public DateTime? ReadAtUtc { get; set; }
}
