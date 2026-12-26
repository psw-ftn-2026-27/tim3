# Analiza kvaliteta softvera: efektivnost automatskih testova (Exploration)

- **Student:** Marko Ristić (Marko4Ristic), podtim Exploration
- **Datum:** 26. 12. 2026.
- **Vrsta analize:** efektivnost automatskih testova da pronađu regresije
- **Obuhvat:** modul Exploration, serverski testovi u `backend/Modules/Exploration/Exploration.Tests` i klijentski servisi u `frontend/src/app/modules/exploration`
- **Agent:** Claude Code

Ovo je zapisnik razgovora sa agentom. Poruke studenta su navedene doslovno, a odgovori agenta su preneti u celini, uz manje skraćivanje.

---

## Korak 0: izbor analize

**Agent:** Predložio je analizu efektivnosti testova u Exploration-u, uz konkretan povod: izmena ture ne radi, a nijedan test to nije uhvatio. Zato je zanimljivo pitanje zašto testovi ne vide takav propust. Ostale opcije, ukratko:
- održavanje: dupliran kod i prevelike klase;
- bezbednost: da li turista preko API-ja vidi tajnu ili tuđu turu;
- upotrebljivost: nalazi sa sesije sa korisnikom su već pokriveni;
- performanse: na ovako maloj bazi imaju malo smisla.

**Marko:** „Top, krenimo onda“

---

## Korak 1: šta konkretno analizirati

**Agent:**

Pre analize treba razjasniti šta znači da testovi „štite od regresija“. Inače bi analiza završila na brojanju testova i pokrivenosti koda, a visoka pokrivenost nije garancija: red koji je izvršen nije isto što i red koji je proveren (lekcija `testovi/2-aspekti-kvaliteta-testa.md`).

U Exploration-u ima smisla gledati pet stvari:

1. **Da li je svako ponašanje testirano.** Ne gledaju se linije koda, nego slučajevi korišćenja: da li za svaki endpoint postoji bar jedan test koji ga poziva. Ovde spada i obrnuto pitanje: ima li ponašanja koje korisnik vidi na ekranu, a nijedan test ne zna za njega.
2. **Snaga provera.** Test koji proveri samo status `204`, a ne pogleda bazu, prolazi i kad se ništa nije sačuvalo.
3. **Pravila agregata: dozvoljen i zabranjen slučaj.** Za svako pravilo treba proveriti i slučaj kada pravilo dozvoljava i slučaj kada odbija, uz odbijanja po ulozi i po vlasništvu (može li jedan istraživač da menja tuđu turu).
4. **Šav između klijenta i servera.** Serverski testovi zovu API direktno, pa pogrešnu adresu ili pogrešno polje u Angular-u nijedan test ne vidi.
5. **Otpornost i lažni pozitivi.** To su testovi koji padaju pri refaktorisanju iako se ponašanje nije promenilo, na primer zato što proveravaju tekst poruke ili zavise od redosleda seed podataka.

Van baze znanja: proveru iz tačke 2 agent radi kao misaono mutaciono testiranje. Zamisli malu grešku u kodu, na primer obrnut uslov ili izbrisan `SaveChanges`, i proveri da li bi bar jedan test pao. Mutacije se ne ubacuju u kod, samo se rezonuje nad njim.

**Marko:** „Može svih 5, pokreni analizu“

---

## Korak 2: analiza i predlozi rešenja

**Agent:** Pregledao je 5 kontrolera (25 endpointa), oko 190 testova i servise na klijentu.

| # | Kriterijum | Nalaz | Ozbiljnost |
|---|---|---|---|
| 1 | Pokrivenost ponašanja | **Izmena ture ne postoji ni na jednom sloju.** `Tour` nema metodu za izmenu imena, opisa, tagova i težine, `TourAuthoringController` nema endpoint, a klijent nema stranicu. Jedino „Edit“ u aplikaciji je izmena ključne tačke, i to samo dok je tura u statusu draft. „Edit ne radi“ zato nije regresija, nego funkcionalnost koja nikad nije napravljena. Testovi takav propust ne mogu da uhvate, jer štite samo ponašanje koje je neko opisao. | visoka za korisnika, ali nije propust testova |
| 2 | Snaga provera | Dobra. Svaki uspešan test komande proverava bazu ili odgovor, a ne samo status. Očekivanja se računaju iz seed-a (`TourSeed.All.Count(...)`), pa novi red u seed-u ne obara testove. | bez problema |
| 3 | Dozvoljen i zabranjen slučaj | **Dve komande nemaju testove odbijanja**, iako `backend/AGENTS.md` traži bar jedno odbijanje po sloju koji može da odbije zahtev:<br>• dodavanje vremena prevoza (`POST tours/{id}/transport-times`) ima samo uspešan slučaj, bez testa za tuđu turu, anonimnog korisnika ili administratora;<br>• povlačenje probnog perioda (`DELETE tours/{id}/trial`) nema test za tuđu turu.<br>Mutacija: ako se `GetOwnedTourAsync` zameni običnim `GetByIdAsync`, bilo koji istraživač može da menja tuđu turu, a **nijedan test ne pada**. Ostala pravila (50 m, 35 %, 7 dana, tajna, probni period) testirana su sa obe strane granice. | srednja (bezbednost) |
| 4 | Šav klijent–server | Klijent nema testova, što je svesna odluka projekta, a tipovi u `exploration-api-types.ts` se ručno usklađuju sa DTO-ima. Kad se polje u DTO-u preimenuje na serveru, prolaze i testovi i build, a stranica tiho prikazuje prazno. | srednja |
| 5 | Otpornost na refaktorisanje | Dobra. Nijedan test ne proverava tekst poruke greške, a granice se testiraju parametrizovano (`[Theory]`). | bez problema |

**Zaključak:** za postojeće ponašanje testovi su jaki. Slabosti su na rubovima: odbijanja koja niko nije napisao (nalaz 3) i šav sa klijentom, gde serverski testovi ne gledaju (nalaz 4). Najveći problem koji korisnik vidi (nalaz 1) nije problem testova.

**Predlozi rešenja:**
1. **Izmena ture** je nova funkcionalnost: metoda `Tour.UpdateDetails` sa istim pravilima kao konstruktor, `PUT /api/exploration/tours/{id}`, forma na klijentu i testovi po postojećem obrascu.
2. **Odbijanja:** četiri testa po obrascu koji već postoji za arhiviranje (tri za vreme prevoza, jedan za povlačenje probnog perioda).
3. **Šav:** bez novih alata. Kad se menja DTO, u istom PR-u se proverava i preslikani tip, a u šablonu PR-a, pod „Testiranje funkcionalnosti“, navodi se ručni korak kroz ekran.

Agent je predložio da korak 3 bude nalaz 3, jer pokazuje test koji bi trebalo da padne, a ne pada.

**Marko:** „Moze“

---

## Korak 3: detaljno o izabranom problemu (nalaz 3)

**Agent:**

### Šta je tačno problem

Provera vlasništva postoji i radi (`TourAuthoringService.cs`):

```csharp
private async Task<Tour> GetOwnedTourAsync(Guid tourId, Guid authorId)
{
    var tour = await _tourRepository.GetByIdAsync(tourId);
    if (tour is null || tour.AuthorId != authorId)
        throw new NotFoundException($"Tour {tourId} does not exist.");
    return tour;
}
```

Problem nije u kodu, nego u tome što ovu proveru za dve komande ništa ne čuva. Zamislimo da neko u `AddTransportTimeAsync` napiše `_tourRepository.GetByIdAsync(tourId)` umesto `GetOwnedTourAsync(...)`, na primer da bi i administrator mogao da dodaje vremena. Tada:
- svi testovi prolaze, jer jedini test za vreme prevoza (`Author_adds_a_transport_time_to_a_tour`) šalje zahtev kao pravi autor;
- CI je zelen i PR prolazi pregled;
- svaki istraživač može da dopiše vreme prevoza na tuđu objavljenu turu.

To je regresija u smislu lekcije `testovi/2-aspekti-kvaliteta-testa.md`: ponašanje koje je radilo prestaje da radi, a testovi ćute. Za objavu i arhiviranje isti propust hvata `Explorer_cannot_archive_another_authors_tour`. Za vreme prevoza i povlačenje probnog perioda takav test ne postoji. Isto važi za sloj autorizacije: ni `[AllowAnonymous]` dodat na akciju za vreme prevoza ne bi oborio nijedan test.

### Kako izgleda rešenje

`backend/AGENTS.md` traži uspešan slučaj i po jedno odbijanje za svaki sloj koji može da odbije zahtev. Za vreme prevoza:

| Sloj | Test | Očekivano |
|---|---|---|
| autentifikacija | `Anonymous_user_cannot_add_a_transport_time` | 401 |
| uloga | `Administrator_cannot_add_a_transport_time` | 403 |
| aplikacioni servis | `Explorer_cannot_add_a_transport_time_to_another_authors_tour` | 404, bez novog vremena u bazi |
| domen | arhivirana tura ne prima vreme | već pokriveno: `Archived_tour_does_not_accept_a_transport_time` |

Ključni test, po obrascu testa za arhiviranje:

```csharp
[Fact]
public async Task Explorer_cannot_add_a_transport_time_to_another_authors_tour()
{
    var client = Factory.CreateClientFor(Guid.NewGuid(), "explorer");
    var request = new TransportTimeDto(TransportMode.Walking, 120);

    var response = await client.PostAsJsonAsync(
        $"/api/exploration/tours/{TourSeed.FortressWalk.Id}/transport-times", request);

    response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    using var assertContext = Factory.CreateContext<ExplorationDbContext>();
    var stored = assertContext.Tours.Single(tour => tour.Id == TourSeed.FortressWalk.Id);
    stored.TransportTimes.Should().NotContain(time => time.Minutes == 120);
}
```

U ovom testu su bitne dve stvari:
- **Proverava se i baza, a ne samo 404.** Kad bi kod greškom prvo sačuvao promenu pa tek onda bacio izuzetak, provera statusa to ne bi uhvatila.
- **Odgovor je 404, a ne 403.** Tuđa tura se ponaša kao da ne postoji, pa napadač ne saznaje koji ID-jevi postoje. Tako rade i ostali testovi za tuđu turu.

Za probni period dovoljan je jedan test, `Explorer_cannot_withdraw_the_trial_of_another_authors_tour`: odgovor je 404, a probni period ostaje na turi.

Ukupno su to četiri testa i nijedna izmenjena linija produkcijskog koda. Mutacija iz primera tada obara CI.

**Marko:** „Dobro šta je poenta ovoga što smo mi sad uradili hahahah, šta si ti napravio uopšte sad nisam skontao“

**Agent:** U kodu nije napravljeno ništa, jer zadatak traži analizu, ne izmenu. Pregledali smo da li testovi stvarno hvataju greške. Našli smo da su uglavnom dobri, uz jednu rupu: dve komande nemaju test za pokušaj izmene tuđe ture. Provera u kodu postoji, ali da je neko slučajno izbriše, nijedan test ne bi pao. Rešenje je da se dopišu četiri mala testa po obrascu koji već postoji. Usput smo saznali da izmena ture nije pokvarena, nego nikad nije napravljena.

**Marko:** „Sačuvaj je ajde. Slažem se. te rupe što si našao 4 mala mesta to samo smo našli i tjt?“

**Agent:** Konkretne rupe u testovima su te dve komande, odnosno četiri testa koja nedostaju. Uz to idu dva nalaza koja nisu rupe u postojećim testovima: šav klijent–server, koji serverski testovi ne mogu da vide, i izmena ture, koja ne postoji. Ostali kriterijumi su prošli bez problema.

---

## Sažetak za odbranu

1. **Kakva analiza:** koliko testovi u Exploration-u štite od regresija, a ne koliko koda pokrivaju.
2. **Problem:** dve komande (dodavanje vremena prevoza i povlačenje probnog perioda) nemaju test za tuđu turu. Kad bi neko izbrisao proveru vlasništva, svi testovi bi i dalje prolazili.
3. **Rešenje:** dodati testove odbijanja po slojevima. Tuđa tura vraća 404 i baza ostaje nepromenjena, uz testove za anonimnog korisnika (401) i administratora (403).
