# Analiza efektivnosti testova: modul Exploration

- **Vrsta analize:** efektivnost automatskih testova da pronađu regresije
- **Datum:** 30. decembar 2026.
- **Stanje koda:** grana `exploration/spisak-za-poneti`, commit `1521bbf7`
- **Izabrani problem:** dodavanje vremena prevoza na tuđu turu nije zaštićeno testom
- **Izabrano rešenje:** poseban test za svaku operaciju koja menja turu

Prilozi: [skripta koja ubacuje greške](skripte/mutanti.js), [skripta za pokretanje testova](skripte/pokreni.sh) i [predloženi test](predlozeni-test.cs). Test je isproban u odvojenoj kopiji, ali još nije dodat u projekat.

Odgovori agenta su preneti u celini, a poruke sa tekstom zadatka su skraćene.

## Potez 1: izbor i kriterijumi

**Student:** *(nalepljen tekst zadatka: izbor vrste analize, preciziranje kriterijuma, sprovođenje i razrada jednog problema)*

**Agent:**

Predlažem **efektivnost automatskih testova**, i to samo za modul Exploration na serveru. Taj kod poznaješ, staje u jedan sat, a rezultat se lako brani: pokvarimo pravilo u kodu i vidimo da li je neki test pao.

Ovo je korak 1, odnosno šta konkretno ima smisla gledati:

1. **Da li test pada kada se pravilo pokvari.** Ovo je glavni kriterijum. Na primer, promenimo `>` u `>=`, izbacimo uslov ili zamenimo redosled poređenja. Ako svi testovi i dalje prolaze, to pravilo nije zaštićeno, čak i ako je linija pokrivena.
2. **Šta test zaista proverava.** Slab test proverava samo da je odgovor 200 ili da rezultat nije `null`. Dobar proverava konkretnu vrednost, na primer koji je dan označen kao najpovoljniji.
3. **Granice i odbijanja.** Greške se najčešće kriju tačno na granici, npr. polazak baš u ovom trenutku, i u slučajevima koje sistem mora da odbije.
4. **Pravo pristupa.** Da li postoji test da korisnik ne može do tuđe ili nekupljene ture? Takva greška je ozbiljna, a pri običnom korišćenju se ne vidi.
5. **Da li test pada bez razloga.** Test vezan za unutrašnju strukturu ili trenutno vreme pada i kada je ponašanje ispravno, pa tim prestane da mu veruje.

Procenat pokrivenosti bih koristio samo da nađemo kod bez ijednog testa. On pokazuje da se linija izvršila, a ne da je proverena.

**Kako bih sproveo analizu:** izaberem 10 do 15 važnih pravila iz modula, pokvarim jedno po jedno i pokrenem testove. Za svako pravilo dobijaš šta je pokvareno, da li je test to uhvatio, koliko je propust ozbiljan i predlog rešenja. Radio bih u odvojenoj kopiji repozitorijuma, jer u tvojoj drugi agent trenutno piše poređenje termina.

Posle toga ti biraš problem koji te najviše zanima i razrađujemo ga (korak 3), a na kraju ti pomažem da pripremiš tri minuta za odbranu.

Da li da napravim odvojenu kopiju repozitorijuma i pokrenem analizu testova za Exploration po ovih pet kriterijuma?

## Potez 2: sprovođenje

**Student:** *(nalepljeni uslovi za predaju: analiza kroz bar tri poteza, čuvanje dokumenta, commit i push)*

**Agent:**

Od 16 grešaka koje sam namerno ubacio u kod modula Exploration, testovi su uhvatili 8. Bez ubačenih grešaka prolaze svi testovi, njih 362.

Pola nije procena celog modula: deo mesta sam izabrao baš zato što su mi testovi tu izgledali slabo.

**Uhvaćeno (8):**
- polazak tačno u ovom trenutku
- granica od trećine loših sati
- duga tura od 180 minuta
- 35% pređene ture za recenziju
- 50 metara do ključne tačke
- odbačene preporuke
- skrivene ključne tačke
- pravo na procenu nekupljene ture

**Nije uhvaćeno (8), od najozbiljnijeg:**

| # | Šta sam pokvario | Posledica | Predlog |
|---|---|---|---|
| 1 | Dodavanje vremena prevoza ne proverava autora | Svako može da menja tuđu turu | Test da drugi autor dobija 404 i da se tura ne menja |
| 2 | Rok od 7 dana za recenziju gleda prvi, a ne poslednji prolazak | Ko ponovo prođe staru turu, ne može da je oceni | Test sa dva prolaska u različito vreme |
| 3 | Povlačenje probe ne proverava autora | Manji rizik, jer autora proverava i Payment | Test sa drugim autorom |
| 4 | Za objavu je dovoljan opis od 50 znakova umesto 100 | Objavljuju se ture sa prekratkim opisom | Test sa 99 znakova |
| 5 | Proba se nudi i za neobjavljenu turu | Autor ili probni korisnik vidi ponudu koja ne važi | Test za arhiviranu turu sa ponudom |
| 6 | Nema gornje granice od 100 tura po strani | Jedan zahtev može da povuče sve ture | Test sa više od 100 tura |
| 7 | Razlozi u proceni nisu poređani po težini | Oluja može da bude ispod vetra | Test sa dva različita razloga |
| 8 | Recenzije idu od najstarije | Nove recenzije su na dnu | Proveriti i redosled |

**Današnji kod radi ispravno u svih osam slučajeva.** Problem je što niko ne bi primetio da ga neko sutra pokvari.

Predlažem prvi problem. Pravilo je važno za bezbednost, a ostale izmene ture (ključne tačke, objava, arhiviranje, reaktivacija) već imaju takav test. Predloženi test sam probao u kopiji: prolazi na ispravnom kodu, a pada kada se provera autora ukloni. Drugi problem je zanimljiviji za razgovor o dizajnu, jer `TourExecution` sam uzima trenutno vreme, pa je dva prolaska u različito vreme teško napraviti u testu.

Kada razradimo problem, sačuvaću razgovor i skripte u `docs/analysis/nemanjae6`, napraviti commit na grani `analysis/nemanjae6`, uraditi push i poslati ti link.

Možeš da izabereš tuđu turu (1), rok za recenziju (2) ili bilo koji drugi iz tabele.

Koji problem razrađujemo?

## Potez 3: izabrani problem

**Student:** Tuđa tura

**Agent:**

**Problem**

Samo autor sme da menja svoju turu. U `TourAuthoringService` pet metoda menja postojeću turu, i svaka prvo poziva `GetOwnedTourAsync`, koja vraća 404 ako tura nije tvoja. Za četiri postoji test sa tuđom turom: ključne tačke, objava, arhiviranje i reaktivacija. Za `AddTransportTimeAsync` postoji samo test da autor uspešno dodaje vreme.

Zato bi ova izmena prošla sve testove:

```csharp
// ispravno
var tour = await GetOwnedTourAsync(tourId, authorId);
// pokvareno, a nijedan test ne pada
var tour = await _tourRepository.GetByIdAsync(tourId);
```

Tada bi svaki prijavljeni korisnik sa ulogom `explorer` mogao da doda vreme na tuđu turu:
- Tuđa tura od 2 sata može da dobije „Bicycle, 5 min".
- Autor to ne može da ispravi, jer ne postoji operacija za izmenu ili brisanje vremena, a drugo vreme za isti prevoz sistem odbija.
- Iz tog vremena se računa trajanje posete, pa bi i procena vremena i spisak za poneti bili pogrešni.

Pokrivenost koda ovo ne otkriva: postojeći test izvrši red sa proverom, ali ne proverava šta se desi kada korisnik nije autor.

**Rešenje**

Integracioni test, jer provera autora nije u domenu, već u servisu:

```csharp
[Fact]
public async Task Explorer_cannot_add_a_transport_time_to_another_authors_tour()
{
    var tour = TourSeed.FortressWalk;
    var client = Factory.CreateClientFor(WellKnownUsers.SecondExplorer, "explorer");

    var response = await client.PostAsJsonAsync(
        $"/api/exploration/tours/{tour.Id}/transport-times", new TransportTimeDto(TransportMode.Walking, 120));

    response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    using var assertContext = Factory.CreateContext<ExplorationDbContext>();
    assertContext.Tours.Single(stored => stored.Id == tour.Id).TransportTimes.Should().BeEmpty();
}
```

Proverava i odgovor i bazu, jer bi greška mogla da vrati 404 tek pošto je izmena sačuvana. Probao sam ga: prolazi na ispravnom kodu, a pada kada uklonim proveru.

**Šta ostaje otvoreno**

Ovaj test štiti jednu operaciju. Kada neko doda šestu, opet može da zaboravi i proveru i test. Dve su mogućnosti:

- **A: poseban test za svaku operaciju.** Jednostavno i u skladu sa postojećim testovima, ali zavisi od toga da se neko seti.
- **B: provera u domenu.** Svaka metoda ture koja je menja prima i `authorId` i sama odbija drugog korisnika. Teže se zaboravlja, ali menja sve metode i njihove testove, a odgovor bi bio 400 umesto 404 ako se ne prilagodi.

Ja bih izabrao A, uz stavku u pregledu PR-a: „nova izmena ture ima test sa tuđim autorom". Za pet operacija B je prevelika izmena.

Da li bi izabrao A ili B, i zašto?

## Potez 4: izbor rešenja

**Student:** A

Izabran je poseban test za svaku operaciju. Od pet operacija koje menjaju turu, četiri već imaju test sa tuđim autorom, pa nedostaje samo predloženi. Uz to ide stavka u pregledu PR-a: „nova izmena ture ima test sa tuđim autorom".
