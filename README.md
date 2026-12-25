# Majstor Dom

Sajt koji spaja majstore i klijente. Klijent nađe majstora, izabere slobodan termin i pošalje zahtev, a majstor ga odobri, odbije ili se sa klijentom dogovori u razgovoru.

*A booking platform for craftsmen and their clients, built with ASP.NET Core (.NET 10) and React. The interface is in Serbian.*

![Početna strana](docs/slike/pocetna.png)

## Šta može

**Klijent**
- traži majstora po profesiji, gradu i oceni
- unosi količinu (m², metre ili komade) i odmah vidi okvirnu cenu i vreme rada
- bira samo termine na koje majstor stvarno stiže
- opisuje posao kog nema u ponudi i dobija ponudu sa cenom i terminom
- šalje slike kvara, dopisuje se sa majstorom i ocenjuje urađen posao

**Majstor**
- ima profil sa slikama radova, uslugama, cenovnikom i gradovima u kojima radi
- vodi kalendar sa radnim vremenom, pauzama i slobodnim danima
- odobrava ili odbija zahtev, predlaže drugi termin ili šalje ponudu
- vidi koliko mu treba od jednog posla do drugog

**Administrator**
- blokira naloge, označava proverene majstore, pregleda prijavljene recenzije i uređuje spisak profesija

## Kako izgleda

| Cena, vreme i termin | Ponuda i razgovor |
|---|---|
| ![Zakazivanje](docs/slike/zakazivanje.png) | ![Ponuda majstora](docs/slike/ponuda.png) |
| **Kalendar majstora** | **Administracija** |
| ![Kalendar](docs/slike/kalendar.png) | ![Administracija](docs/slike/administracija.png) |

## Zanimljivi delovi

- **Raspored kroz više dana.** Posao koji ne stane u radni dan nastavlja se sledećeg, uz preskakanje pauza, neradnih dana i odsustava ([WorkPlanner.cs](src/MajstorBooking.Api/Services/WorkPlanner.cs)).
- **Vreme puta.** Između dva posla mora da ostane dovoljno vremena za vožnju, pa se termini na koje majstor ne bi stigao i ne nude ([AvailabilityService.cs](src/MajstorBooking.Api/Services/AvailabilityService.cs)).
- **Nema duplih termina.** Ako se dva zahteva odobravaju u istom trenutku, prolazi samo jedan.
- **Privatnost.** Telefoni se vide tek kad je termin dogovoren, a slike uz zahtev samo klijentu i majstoru iz tog zahteva.

## Tehnologije

| Deo | Čime je napravljen |
|---|---|
| Server | C#, ASP.NET Core (.NET 10), Entity Framework Core, SQLite, JWT, Swagger |
| Sajt | React 19, TypeScript, Vite |
| Mape | OpenStreetMap: Nominatim za adrese i OSRM za vožnju |

## Pokretanje

Potreban je samo [.NET 10 SDK](https://dotnet.microsoft.com/download).

```
cd src/MajstorBooking.Api
dotnet run
```

- Sajt: http://localhost:5080
- API dokumentacija (Swagger): http://localhost:5080/swagger

Baza i deset izmišljenih majstora nastaju sami pri prvom pokretanju.

### Probni nalozi

Postoje samo u razvojnom okruženju. Lozinka za sve je `demo12345`.

| Uloga | Email |
|---|---|
| Majstor | `majstor1@demo.rs` do `majstor10@demo.rs` |
| Administrator | `admin@demo.rs` |
| Klijent | napravite nalog na sajtu |

Da isprobate obe strane odjednom, prijavite se kao klijent u običnom, a kao majstor u privatnom prozoru.

### Izmena sajta

Gotov sajt je već u `wwwroot`. Ako menjate izgled, treba vam i Node.js 22 ili noviji:

```
cd web
npm install
npm run dev      # http://localhost:5173, uz pokrenut API
npm run build    # upisuje gotov sajt u wwwroot
```

## Struktura

```
docs/                     slike i detaljna pravila
web/src/                  sajt: pages/ su ekrani, api.ts poziva API
src/MajstorBooking.Api/
  Domain/                 entiteti
  Data/                   baza, početne profesije, gradovi i primeri majstora
  Services/               poslovna logika
  Controllers/            rute i prava pristupa
  Migrations/             šema baze
```

Projekat se u kodu zove `MajstorBooking`, što je njegovo prvo ime. Pravila rada, podešavanja i spisak onoga što treba uraditi pre objavljivanja su u [docs/PRAVILA.md](docs/PRAVILA.md).

## Šta još nije urađeno

- obaveštenja i resetovanje lozinke preko emaila
- automatski testovi u projektu
- sopstveni ili plaćeni servis za mape (javni serveri su samo za razvoj)
