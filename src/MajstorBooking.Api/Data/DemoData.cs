using MajstorBooking.Api.Common;
using MajstorBooking.Api.Domain;
using MajstorBooking.Api.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace MajstorBooking.Api.Data;

/// <summary>
/// Deset izmišljenih majstora za razvoj. Prijava: majstor1@demo.rs ... majstor10@demo.rs, lozinka "demo12345".
/// Isključuje se sa "SeedDemoData": false u appsettings.Development.json.
/// </summary>
public class DemoData(AppDbContext db, IPasswordHasher<User> hasher, PhotoStorage storage, IWebHostEnvironment env, LocalClock clock)
{
    private record Job(string Name, int Minutes, decimal? Price, string? Description = null,
        PricingUnit? Unit = null, decimal? PerUnit = null, decimal? MinutesPerUnit = null, string? Measure = null);
    private record Person(string Name, int Profession, string City, int Years, string Area, string? Warranty, string Bio,
        string[] Cities, (int Start, int End) Hours, bool Saturday, Job[] Jobs, string[] Captions);

    private static readonly Person[] People =
    [
        new("Milutin Rakić", 1, "Beograd", 18, "Ceo Beograd i Pančevo", "12 meseci na ugradnju",
            "Radim sve vodoinstalaterske poslove u stanovima i kućama, od zamene slavine do kompletnog kupatila. Dolazim sa svojim alatom i osnovnim materijalom, a cenu kažem pre nego što počnem.",
            ["Pančevo", "Obrenovac"], (7, 15), true,
            [new("Zamena slavine", 60, 3000, "Kupatilska ili kuhinjska, vaša ili nabavljam ja"), new("Odgušenje odvoda", 60, 3500), new("Ugradnja bojlera", 150, 6500), new("Nova instalacija kupatila", 480, null, "Potreban je izlazak na teren pre ponude")],
            ["Nova sudopera i baterija", "Razvod tople i hladne vode"]),
        new("Slobodanka Vidić", 2, "Novi Sad", 12, "Novi Sad, Petrovaradin i Futog", "24 meseca na radove",
            "Električne instalacije u stanovima i lokalima. Posebno volim stare zgrade u kojima treba srediti tablu i razvod bez mnogo štemovanja. Posle svakog posla ostavljam obeleženu tablu.",
            ["Temerin", "Sremski Karlovci"], (8, 16), false,
            [new("Zamena utičnice ili prekidača", 30, 1500), new("Ugradnja lustera", 60, 2500), new("Zamena razvodne table", 240, 12000), new("Traženje kvara", 90, 4000),
                new("Nova električna mesta", 60, 3000, "Sa štemovanjem i kablom", PricingUnit.Piece, 2800, 50, "Broj utičnica i prekidača")],
            ["Nova razvodna tabla", "Rasveta iznad trpezarijskog stola"]),
        new("Radenko Pašić", 3, "Niš", 22, "Niš i okolina do 30 km", null,
            "Krečenje, gletovanje i dekorativne tehnike. Štitim nameštaj i podove folijom i ostavljam čisto. Pomažem i oko izbora nijanse, donosim ton-kartu.",
            ["Aleksinac", "Prokuplje", "Leskovac"], (7, 15), true,
            [new("Krečenje sobe", 300, 9000, "Do 20 m², dva sloja"), new("Gletovanje zidova", 480, null), new("Dekorativni zid", 240, 12000),
                new("Krečenje po kvadratu", 60, 3000, "Dva sloja, sa zaštitom nameštaja i podova", PricingUnit.SquareMeter, 250, 8, "Površina zidova i plafona, ne poda")],
            ["Dnevna soba u dve boje", "Zid sa geometrijskim motivom"]),
        new("Borivoje Kanački", 4, "Beograd", 15, "Beograd i Stara Pazova", "24 meseca na postavljanje",
            "Postavljam keramiku, granitnu keramiku i mozaik. Najviše radim kupatila i kuhinje. Pazim na fuge i uklapanje šare, jer se to vidi svaki dan.",
            ["Stara Pazova", "Pančevo", "Novi Sad"], (8, 17), false,
            [new("Popravka fuga", 120, 4000), new("Kuhinjski zid", 300, 11000), new("Keramika u kupatilu", 720, null, "Radi se više dana, dogovaramo se posle merenja"),
                new("Postavljanje pločica po kvadratu", 120, 5000, "Sa lepkom i fugovanjem", PricingUnit.SquareMeter, 2200, 60, "Površina koja se oblaže")],
            ["Kupatilo sa zelenom keramikom", "Šahovski pod u hodniku"]),
        new("Živadin Drenovac", 5, "Kragujevac", 30, "Šumadija", "36 meseci na izradu",
            "Stolar u drugoj generaciji. Pravim plakare, kuhinje i police po meri, od punog drveta i pločastog materijala. Popravljam i stari nameštaj koji vredi sačuvati.",
            ["Topola", "Aranđelovac", "Jagodina"], (7, 15), true,
            [new("Popravka vrata ili fioke", 90, 3000), new("Montaža nameštaja", 180, 5000), new("Merenje za plakar", 60, 0, "Besplatno uz porudžbinu"), new("Ugradnja kuhinje", 600, null)],
            ["Kuhinja po meri", "Police u radnoj sobi"]),
        new("Čedomir Lakić", 7, "Novi Sad", 17, "Novi Sad i Sremski Karlovci", "24 meseca",
            "Postavljanje i hoblovanje parketa, laminata i drvenih podova. Mašina ima usisavanje, pa prašine gotovo da nema. Lakovi koje koristim su na bazi vode.",
            ["Sremski Karlovci", "Beočin", "Beograd"], (8, 16), false,
            [new("Zamena oštećenih daščica", 120, 5000), new("Postavljanje laminata", 360, 14000, "Do 25 m²"), new("Hoblovanje i lakiranje", 600, null),
                new("Hoblovanje po kvadratu", 60, 4000, "Tri prolaza i dva sloja laka", PricingUnit.SquareMeter, 900, 15, "Površina poda")],
            ["Parket na riblju kost", "Laminat u spavaćoj sobi"]),
        new("Vesna Hladić", 11, "Subotica", 9, "Subotica i Palić", "12 meseci na montažu",
            "Montaža, čišćenje i dopuna klima uređaja svih marki. Pre leta se termini brzo popune, pa se javite na vreme. Posle servisa dobijate i datum sledećeg.",
            ["Bačka Topola", "Sombor", "Novi Sad"], (9, 17), true,
            [new("Čišćenje klime", 60, 3500), new("Dopuna gasa", 60, 5000), new("Montaža klima uređaja", 180, 13000, "Sa 3 m instalacije")],
            ["Montaža u dnevnoj sobi", "Spoljna jedinica na terasi"]),
        new("Gvozden Šarkić", 6, "Čačak", 26, "Čačak, Gornji Milanovac i Lučani", null,
            "Kapije, ograde, gelenderi i sitne bravarske popravke. Sve varim i farbam u radionici, a na terenu samo montiram, pa je buke malo.",
            ["Gornji Milanovac", "Lučani", "Kraljevo"], (7, 15), false,
            [new("Zamena brave", 45, 3000), new("Popravka kapije", 120, 5000), new("Izrada ograde", 480, null, "Cena po metru, posle merenja"),
                new("Ograda po dužnom metru", 90, 6000, "Farbana, sa montažom", PricingUnit.Meter, 7500, 75, "Dužina ograde")],
            ["Dvorišna kapija", "Ograda na balkonu"]),
        new("Tihomir Slemenović", 10, "Kraljevo", 20, "Kraljevo i Vrnjačka Banja", "60 meseci na krov",
            "Prekrivanje i popravka krovova, limarija i oluci. Pošaljite sliku krova uz zahtev, pa mogu odmah da kažem da li je dovoljna popravka.",
            ["Vrnjačka Banja", "Čačak", "Kruševac"], (7, 16), true,
            [new("Pregled krova", 60, 2000), new("Zamena polomljenih crepova", 180, 7000), new("Čišćenje oluka", 120, 4500),
                new("Prekrivanje krova po kvadratu", 240, 20000, "Skidanje starog i postavljanje novog crepa", PricingUnit.SquareMeter, 1800, 25, "Površina krova")],
            ["Novi crep na porodičnoj kući", "Zamena starog pokrivača"]),
        new("Nedeljko Mašinac", 12, "Niš", 14, "Niš, Niška Banja i Prokuplje", "6 meseci na ugrađene delove",
            "Popravljam veš mašine, sudopere, šporete i frižidere kod vas u stanu. Najčešće delove nosim sa sobom, pa je većina kvarova rešena u prvom dolasku.",
            ["Prokuplje", "Pirot"], (9, 18), false,
            [new("Popravka veš mašine", 90, 3500), new("Popravka sudopere", 90, 3500), new("Popravka frižidera", 120, 4500), new("Dijagnostika kvara", 45, 1500)],
            ["Servis veš mašine", "Provera aparata posle popravke"])
    ];

    public void Seed()
    {
        for (var i = 0; i < People.Length; i++)
        {
            var (p, number) = (People[i], i + 1);
            var email = $"majstor{number}@demo.rs";
            var existing = db.Craftsmen.Include(c => c.Services).Include(c => c.Cities).SingleOrDefault(c => c.User.Email == email);
            if (existing is not null)
            {
                // Primeri koji su dodati u novijoj verziji; obrisane usluge ostaju u bazi, pa se ne vraćaju.
                existing.Services.AddRange(p.Jobs.Where(j => existing.Services.All(s => s.Name != j.Name)).Select(ToService).ToList());
                if (existing.Cities.Count == 0) existing.Cities.AddRange(CitiesOf(p));
                db.SaveChanges();
                continue;
            }

            var user = new User
            {
                Email = email, FullName = p.Name, Phone = $"060000{number:000}", Role = UserRole.Craftsman,
                CreatedAtUtc = clock.UtcNow
            };
            user.PasswordHash = hasher.HashPassword(user, "demo12345");
            user.Craftsman = new CraftsmanProfile
            {
                ProfessionId = p.Profession, City = p.City, CitySearch = Helpers.ToSearchText(p.City),
                YearsOfExperience = p.Years, Bio = p.Bio, ServiceArea = p.Area, Warranty = p.Warranty,
                Cities = CitiesOf(p),
                AvatarFile = CopyImage($"majstor{number}.webp"),
                Services = p.Jobs.Select(ToService).ToList(),
                WorkingHours = Enumerable.Range(1, p.Saturday ? 6 : 5).Select(d => new WorkingHours
                {
                    Day = (DayOfWeek)d, Start = new(p.Hours.Start, 0), End = new(d == 6 ? 13 : p.Hours.End, 0)
                }).ToList(),
                Photos = p.Captions
                    .Select((caption, n) => (caption, file: CopyImage($"rad{number}-{n + 1}.webp")))
                    .Where(x => x.file is not null)
                    .Select(x => new WorkPhoto { File = x.file!, Caption = x.caption }).ToList()
            };
            db.Users.Add(user);
            db.SaveChanges();
        }
    }

    private List<City> CitiesOf(Person p) => db.Cities.Where(c => p.Cities.Contains(c.Name)).ToList();

    private static CraftsmanService ToService(Job j) => new()
    {
        Name = j.Name, DurationMinutes = j.Minutes, PriceFrom = j.Price, Description = j.Description,
        Unit = j.Unit, PricePerUnit = j.PerUnit, MinutesPerUnit = j.MinutesPerUnit, QuantityHint = j.Measure,
        CanSplit = j.Unit is not null || j.Minutes >= 240
    };

    private string? CopyImage(string name)
    {
        var source = Path.Combine(env.ContentRootPath, "SeedData", name);
        if (!File.Exists(source)) return null;
        var target = $"{Guid.NewGuid():N}.webp";
        File.Copy(source, Path.Combine(storage.Root, target));
        return target;
    }
}
