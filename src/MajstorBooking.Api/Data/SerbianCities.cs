using MajstorBooking.Api.Common;
using MajstorBooking.Api.Domain;

namespace MajstorBooking.Api.Data;

/// <summary>
/// Gradovi i opštinska mesta koje majstor bira. Novo mesto dodajte NA KRAJ liste (redni broj je ID u bazi),
/// pa napravite migraciju; prikaz je ionako po azbuci.
/// </summary>
public static class SerbianCities
{
    private static readonly string[] Names =
    [
        "Beograd", "Novi Sad", "Niš", "Kragujevac", "Subotica", "Zrenjanin", "Pančevo", "Čačak", "Kraljevo", "Novi Pazar",
        "Smederevo", "Leskovac", "Užice", "Vranje", "Valjevo", "Kruševac", "Šabac", "Požarevac", "Sombor", "Pirot",
        "Zaječar", "Kikinda", "Sremska Mitrovica", "Jagodina", "Vršac", "Bor", "Prokuplje", "Loznica",
        "Obrenovac", "Lazarevac", "Mladenovac", "Sopot", "Grocka", "Barajevo", "Surčin",
        "Ada", "Aleksandrovac", "Aleksinac", "Alibunar", "Apatin", "Aranđelovac", "Arilje", "Babušnica", "Bač", "Bačka Palanka",
        "Bačka Topola", "Bački Petrovac", "Bajina Bašta", "Batočina", "Bečej", "Bela Crkva", "Bela Palanka", "Beočin", "Blace",
        "Bogatić", "Bojnik", "Boljevac", "Bosilegrad", "Brus", "Bujanovac", "Crna Trava", "Čajetina", "Čoka", "Ćićevac", "Ćuprija",
        "Despotovac", "Dimitrovgrad", "Doljevac", "Gadžin Han", "Golubac", "Gornji Milanovac", "Inđija", "Irig", "Ivanjica",
        "Kanjiža", "Kladovo", "Knić", "Knjaževac", "Koceljeva", "Kosjerić", "Kovačica", "Kovin", "Krupanj", "Kučevo", "Kula",
        "Kuršumlija", "Lajkovac", "Lapovo", "Lebane", "Lučani", "Ljig", "Ljubovija", "Majdanpek", "Mali Iđoš", "Mali Zvornik",
        "Malo Crniće", "Medveđa", "Merošina", "Mionica", "Negotin", "Nova Crnja", "Nova Varoš", "Novi Bečej", "Novi Kneževac",
        "Odžaci", "Opovo", "Osečina", "Paraćin", "Pećinci", "Petrovac na Mlavi", "Plandište", "Požega", "Preševo", "Priboj",
        "Prijepolje", "Rača", "Raška", "Ražanj", "Rekovac", "Ruma", "Sečanj", "Senta", "Sjenica", "Smederevska Palanka",
        "Sokobanja", "Srbobran", "Sremski Karlovci", "Stara Pazova", "Surdulica", "Svilajnac", "Svrljig", "Šid", "Temerin", "Titel",
        "Topola", "Trgovište", "Trstenik", "Tutin", "Ub", "Varvarin", "Velika Plana", "Veliko Gradište", "Vladičin Han", "Vladimirci",
        "Vlasotince", "Vrbas", "Vrnjačka Banja", "Žabalj", "Žabari", "Žagubica", "Žitište", "Žitorađa"
    ];

    public static IEnumerable<City> All =>
        Names.Select((name, i) => new City { Id = i + 1, Name = name, Search = Helpers.ToSearchText(name) });
}
