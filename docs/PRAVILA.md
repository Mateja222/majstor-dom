# Pravila i podešavanja

Kako aplikacija donosi odluke i šta se može podesiti. Osnovno uputstvo je u [README](../README.md).

## Tok zahteva

| Status | Šta znači | Šta može dalje |
|---|---|---|
| `Pending` | klijent je poslao zahtev | majstor: odobri, odbije, piše ili predloži termin; klijent: otkaže |
| `InDiscussion` | razgovor je otvoren | isto; klijent prihvata ili odbija predloženi termin |
| `Approved` | termin je potvrđen i zauzet u kalendaru | obe strane otkazuju pre početka; majstor završava posle početka |
| `Rejected`, `Cancelled`, `Completed` | zatvoreno | ništa |

## Pravila

- Više klijenata može tražiti isti termin; zauzima ga tek odobren zahtev. Ostale majstor odbija ili im predlaže drugi termin.
- Klijent bira termin unutar radnog vremena. Majstor sme da predloži i termin van njega.
- Trajanje zahteva se računa iz cenovnika usluge; majstor ga može promeniti kroz `propose-time`.
- Telefoni se vide tek kad je termin odobren.
- Nov majstor dobija radno vreme pon-pet 08-16, koje menja kroz `PUT /api/me/craftsman/working-hours`.
- Termini su u lokalnom vremenu (`Europe/Belgrade`), a polja sa nastavkom `Utc` u UTC.

## Obračun po količini

Usluga može imati jednu cenu i trajanje, ili da se računa po m², dužnom metru ili komadu:

```
trajanje = priprema + količina × minuta po jedinici   (naviše na 15 minuta)
cena     = početna cena + količina × cena po jedinici (na ceo dinar)
```

- Ako je uključeno „nastavljam sledećeg radnog dana”, posao koji ne stane u dan prelazi na sledeći. Pauze, neradni dani i odsustva se preskaču.
- Takav posao mora da počne bar sat pre kraja radnog dana.
- Tuđ odobren termin se ne preskače: početak zbog kog bi se poslovi preklopili nije ponuđen.
- Zahtev pamti količinu i cenu iz trenutka slanja, pa ga kasnija promena cenovnika ne menja.
- Pravila su u `Services/WorkPlanner.cs`.

## Posao kog nema u ponudi

Klijent ga opisuje kroz `POST /api/requests/custom` (naziv, opis, željeni dan, adresa) i može da doda do šest slika. Takav zahtev nema cenu ni termin i ne zauzima kalendar. Majstor ga ne odobrava, nego kroz `propose-time` šalje ponudu sa terminom, trajanjem i cenom, a posao je dogovoren kad je klijent prihvati. Naziv koji je klijent napisao se ne vidi javno: uz recenziju piše „Posao po dogovoru”.

## Put između poslova

Klijentu se nude samo termini na koje majstor stiže sa prethodnog i sa kojih stiže na sledeći odobren posao:

```
razmak između poslova >= vožnja × 1,2 (gužva) + dodatno vreme majstora (početno 10 min)
```

- Put do prvog posla u danu se ne računa u radno vreme.
- Ista adresa ne traži razmak. Za nepoznatu adresu se računa 30 minuta.
- Majstor sme da odobri ili predloži termin uprkos proceni („Stižem, ipak odobri”).
- Ako mape ne rade, vreme se procenjuje po vazdušnoj liniji.
- Podešavanja su u odeljku `Travel` u `appsettings.json`.

**Servisi za mape su samo za razvoj i mali broj korisnika.** Adrese traži Nominatim, a vožnju računa OSRM, oba na javnim serverima OpenStreetMap zajednice:

- [Pravila za Nominatim](https://operations.osmfoundation.org/policies/nominatim/): najviše jedan upit u sekundi za celu aplikaciju, obavezno predstavljanje i navođenje izvora, bez pretrage dok korisnik kuca. Aplikacija to poštuje: čeka između upita, pamti rezultate i piše izvor. U `Travel:Contact` upišite svoj email.
- [Javni OSRM server](https://map.project-osrm.org/about.html) je demo i nije za komercijalnu upotrebu.

Za pravi sajt postavite svoje servere ili uzmite plaćene sa istim API-jem, pa promenite `GeocoderUrl` i `RouterUrl`. Adrese klijenata se šalju tim servisima, što treba navesti u politici privatnosti.

## Gradovi

Majstor bira gradove sa spiska u `Data/SerbianCities.cs`, a pretraga ga nalazi u svakom od njih i u njegovom gradu. Zahtev iz grada sa spiska koji majstor nije izabrao se odbija. Mesta kojih nema na spisku (sela, naselja) prolaze, a za njih važi ograničenje daljine. Dok majstor ne izabere nijedan grad, ograničenja po gradu nema.

## Recenzije

- Ocenjuje samo klijent, i to kad je posao završen ili kad je odobren termin prošao. Majstor zato ne može da izbegne ocenu tako što ne označi posao kao završen.
- Jedan posao ima jednu recenziju. Klijent je menja dok majstor ne odgovori, a može uvek da je obriše.
- Majstor odgovara jednom, javno. Javno se vidi samo ime i prvo slovo prezimena klijenta.

## Administrator

Nalog se ne može registrovati na sajtu, nego nastaje pri pokretanju iz podešavanja `Admin:Email` i `Admin:Password`. U razvojnom okruženju je to `admin@demo.rs`, lozinka `demo12345`. Na pravom serveru ih zadajte kroz promenljive okruženja `Admin__Email` i `Admin__Password`; bez njih se administrator ne pravi. Lozinka se koristi samo pri pravljenju naloga.

- Blokira i odblokira korisnike. Blokada odmah prekida prijavu, sakriva majstora i otkazuje otvorene i buduće poslove.
- Označava majstora kao proverenog.
- Pregleda prijavljene recenzije i uklanja ih. Za posao čija je recenzija uklonjena ne može se objaviti nova.
- Dodaje, preimenuje i briše profesije (briše samo one bez majstora).
- Ne vidi razgovore ni slike uz zahteve.

## Slike

Slike majstora su u folderu `src/MajstorBooking.Api/uploads` (menja se kroz `UploadsPath`). Slike uz zahteve su u `uploads-private` (`PrivateUploadsPath`) i ne otvaraju se linkom, nego samo prijavljenom klijentu i majstoru iz tog zahteva. Uz bazu, i oba foldera treba uključiti u rezervnu kopiju.

## Promena baze

```
dotnet tool install --global dotnet-ef
dotnet ef migrations add NazivPromene
```

Migracije se primenjuju pri pokretanju. Za SQL Server ili PostgreSQL zamenite NuGet paket i `UseSqlite` u `Program.cs`, obrišite `Migrations/` i napravite novu početnu migraciju.

## Pre objavljivanja

- Postavite tajni ključ kroz promenljivu okruženja `Jwt__Key` (najmanje 32 nasumična karaktera). Bez njega se API van razvojnog okruženja ne pokreće.
- Koristite HTTPS. `Cors:Origins` popunite samo ako frontend stoji na drugoj adresi od API-ja.
- Iza reverse proxy-ja podesite prosleđivanje prave IP adrese (`ForwardedHeaders`), jer se broj pokušaja prijave ograničava po IP adresi.
