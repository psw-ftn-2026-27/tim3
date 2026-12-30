# Analiza efektivnosti automatskih testova za Explorer Partners V1

- Student · **Branislav04**
- Modul · **Payment**
- [PR #161](https://github.com/psw-ftn-2026-27/tim3/pull/161)
- [Analizirana revizija](https://github.com/psw-ftn-2026-27/tim3/commit/f46c49f2738767017cd696470842c9162b4e4cd9)

Razgovor obuhvata dogovor o kriterijumima, analizu šest oblasti i detaljnu diskusiju o tačnosti autorske analitike. Linkovi ka izvornom kodu vode na analiziranu reviziju.


## Branislav04

Radimo obavezan zadatak trećeg sprinta na predmetu PSW: Analiza kvaliteta softvera uz agente.\
\
Repozitorijum: psw-ftn-2026-27/tim3\
Modul: Payment\
GitHub username: Branislav04\
Funkcionalnost: Explorer Partners V1\
PR: https\://github.com/psw-ftn-2026-27/tim3/pull/161\
\
Odabrao sam analizu efektivnosti automatskih testova u pronalaženju regresija, sa fokusom na Explorer Partners.\
\
Želim da utvrdimo da li postojeći testovi zaista štite poslovnu logiku od regresija ili samo ostvaruju visoku pokrivenost koda.\
\
Posebno me interesuju:\
\- Pravila partnerskih kampanja.\
\- Validnost partnerskih preporuka.\
\- Obračun provizija uz kupone i poklon-kartice.\
\- Sprečavanje duplih isplata.\
\- Atomarnost checkouta.\
\- Tačnost analitike.\
\
Fakultet zahteva da analizu sprovedemo kroz najmanje tri odvojena poteza:\
\
1\. Definisanje i razumevanje kriterijuma analize.\
2\. Sprovođenje analize, identifikovanje problema i predlaganje rešenja.\
3\. Detaljna diskusija o jednom od pronađenih problema i njegovom rešenju.\
\
Nemoj samostalno prelaziti iz jedne faze u drugu. Želim da aktivno učestvujem u svakoj fazi kako bih mogao da odbranim rezultate pred asistentkinjom.\
\
Poštuj AGENTS.md i postojeće konvencije projekta. Ne menjaj implementaciju, testove niti migracije. Analizu zasnivaj na konkretnim dokazima iz repozitorijuma, bez izmišljanja problema.\
\
Na kraju ćemo sačuvati konverzaciju u docs/analysis/Branislav04, napraviti commit na zasebnoj grani analysis/Branislav04 i uraditi push, ali tek kada ti to eksplicitno zatražim.\
\
Za sada započni isključivo prvu fazu. Objasni mi šta konkretno ima smisla analizirati, koje kriterijume predlažeš i zašto. Budi koncizan i nemoj me preopteretiti teorijom.

---

## Codex · međuporuka

Proveriću koje lekcije i specifikacije postoje za Explorer Partners, pa ću predložiti kriterijume za prvu fazu. Ocenjivanje testova ostavljam za sledeći potez.

---

## Branislav04

Radimo obavezan zadatak trećeg sprinta na predmetu PSW: Analiza kvaliteta softvera uz agente.\
\
Repozitorijum: psw-ftn-2026-27/tim3\
Modul: Payment\
GitHub username: Branislav04\
Funkcionalnost: Explorer Partners V1\
PR: https\://github.com/psw-ftn-2026-27/tim3/pull/161\
\
Odabrao sam analizu efektivnosti automatskih testova u pronalaženju regresija, sa fokusom na Explorer Partners.\
\
Želim da utvrdimo da li postojeći testovi zaista štite poslovnu logiku od regresija ili samo ostvaruju visoku pokrivenost koda.\
\
Posebno me interesuju:\
\- Pravila partnerskih kampanja.\
\- Validnost partnerskih preporuka.\
\- Obračun provizija uz kupone i poklon-kartice.\
\- Sprečavanje duplih isplata.\
\- Atomarnost checkouta.\
\- Tačnost analitike.\
\
Fakultet zahteva da analizu sprovedemo kroz najmanje tri odvojena poteza:\
\
1\. Definisanje i razumevanje kriterijuma analize.\
2\. Sprovođenje analize, identifikovanje problema i predlaganje rešenja.\
3\. Detaljna diskusija o jednom od pronađenih problema i njegovom rešenju.\
\
Nemoj samostalno prelaziti iz jedne faze u drugu. Želim da aktivno učestvujem u svakoj fazi kako bih mogao da odbranim rezultate pred asistentkinjom.\
\
Poštuj AGENTS.md i postojeće konvencije projekta. Ne menjaj implementaciju, testove niti migracije. Analizu zasnivaj na konkretnim dokazima iz repozitorijuma, bez izmišljanja problema.\
\
Na kraju ćemo sačuvati konverzaciju u docs/analysis/Branislav04, napraviti commit na zasebnoj grani analysis/Branislav04 i uraditi push, ali tek kada ti to eksplicitno zatražim.\
\
Za sada započni isključivo prvu fazu. Objasni mi šta konkretno ima smisla analizirati, koje kriterijume predlažeš i zašto. Budi koncizan i nemoj me preopteretiti teorijom.









## Analiza kvaliteta softvera uz agente

Cilj zadatka je da isprobaš rad sa agentskom tehnologijom van standardnog zahtevi/dizajn/implementacija ciklusa.



Biraš jednu vrstu analize koju sprovodiš nad svojim repozitorijumom:

- Upotrebljivost korisničkog interfejsa
- Performanse serverske ili klijentske aplikacije
- Lakoća održavanja serverske ili klijentske aplikacije
- Efektivnost automatskih testova da pronađu regresije
- Bezbednost kompletne aplikacije

Za rešavanje zadatka je potrebno izdvojiti okvirno jedan fokusiran sat da se sprovede sledeći algoritam:

1. Kažeš agentu da želiš da sprovedeš određenu analizu i tražiš od njega da ti pomogne da preciziraš kakav oblik analize da sprovedeš. Za to te može služiti prompt poput:
```none
Želim da sprovedemo analizu kvaliteta automatskih testova u ovom rešenju, gde me zanima da li smo nabili code coverage ili stvarno imamo dobre testove koji štite od regresije.

Pre analize mi treba tvoja pomoć da razumem šta se konkretno treba uzeti u obzir da se ova analiza dobro sprovede. Brine me da ako ostanemo na visokom nivou (npr. analiziraj kvalitet), tvoja pažnja će povući u pravcu koji nije najbolji.
Objasni šta sve konkretno ima smisla analizirati da se ostvari viši cilj. Daj mi dovoljno informacije da razumem bez da me preopteretiš sa tekstom.

```

2. Po potrebi tražiš dodatna objašnjenja i primere (npr. kroz `/btw`) da razumeš sve što treba. Zatim tražiš da se analiza pokrene za date kriterijume, gde pored identifikovanih problema tražiš i predlog rešenja.
3. Kada dobiješ rezultate analize, uhvati se problema koji te najviše interesuje i traži da ti agent detaljnije objasni šta je problem i kako bi rešenje izgledalo. Ovo možeš realizovati kroz više razmena i slobodno usmeri konverzaciju sa svojim idejama vezanim za problem i moguće rešenje.

Na odbrani ćeš asistentu u tri minuta objasniti:

1. Kakvu si analizu sproveo.
2. Šta je bio problem na koji si se fokusirao u koraku 3.
3. Šta je rešenje tog problema.





**Slanje rešenja**

**Šta tražimo u tvom rešenju?**

A. Analiza sprovedena kroz bar tri poteza/ 2 boda

Na kraju razmene instruiraj agenta da sačuva rezultate analize koristeći sledeći prompt:
```none
Sačuvaj kao markdown dokument ovu konverzaciju u direktorijum `docs/analysis/MOJ-GITHUB-UNAME`. Ako je usput generisan interesantan propratni sadržaj (npr. prototipovi ili skripte za analizu), sačuvaj njih odvojeno.

Na kraju formiraj commit na grani analysis/MOJ-GITHUB-UNAME i uradi push. Zatim ispiši ovde u konzolu punu adresu commita na centralnom repozitorijumu. Primer: https://github.com/Clean-CaDET/tutor/commit/9d3f671042e91bda63e20dfdbe9c31204f9d6b12

```

U nastavku navedi link do commita na GitHubu koji uključuje naziv repozitorijuma i heš kod commita. Primer: `https://github.com/Clean-CaDET/tutor/commit/9d3f671042e91bda63e20dfdbe9c31204f9d6b12`.

Rešenje

---

## Codex · međuporuka

Pogledaću koju specifikaciju imamo u repozitorijumu i šta baza znanja pokriva o testiranju. To će pomoći da kriterijume vežemo za Explorer Partners.

---

## Codex

### Faza 1 — kriterijumi analize

Za svako poslovno pravilo postavićemo isto pitanje: **Koja bi konkretna greška prekršila pravilo i koja provera u postojećem testu bi zbog toga pala?** Pokrivenost koda pokazuje da se kod izvršio. Provera poslovnog ishoda pokazuje koje greške test može da otkrije. [Aspekti kvaliteta testa](https://github.com/psw-ftn-2026-27/tim3/blob/f46c49f2738767017cd696470842c9162b4e4cd9/docs/knowledge-base/testovi/2-aspekti-kvaliteta-testa.md)

| Oblast | Šta ima smisla proveriti |
|---|---|
| Kampanje | Da li testovi razlikuju dozvoljene i odbijene kampanje, posebno na granicama pravila iz specifikacije? |
| Preporuke | Da li testovi proveravaju kome se prodaja pripisuje kada preporuka ispunjava uslove i šta se dešava kada ih ne ispunjava? |
| Provizije | Da li test proverava tačan iznos provizije uz kupon i uz poklon-karticu, kao i njihovu kombinaciju ako je dozvoljena? |
| Duple isplate | Da li test nakon ponovljene obrade proverava da je za istu prodaju evidentirana samo jedna isplata? |
| Atomarnost checkouta | Da li test izaziva grešku nakon što je obrada već počela i proverava da u bazi nema delimičnih promena? |
| Analitika | Da li test proverava tačne zbirove na podacima gde se vidi razlika između prodaja koje ulaze u obračun i onih koje treba izostaviti? |

Isti kriterijum primenićemo na odgovarajućem nivou. Za obračun je važna provera **tačnog iznosa**. Za atomarnost je važno **stanje u bazi nakon neuspeha**. HTTP status potvrđuje odgovor aplikacije, dok čitanje baze potvrđuje ishod upisa. [Integracioni testovi](https://github.com/psw-ftn-2026-27/tim3/blob/f46c49f2738767017cd696470842c9162b4e4cd9/docs/knowledge-base/testovi/4-integracioni-testovi.md)

Van baze znanja: Za ovu analizu predlažem da svaki zaključak vežemo za **pravilo iz PR-a #161, konkretan scenario i proveru u imenovanom testu**. Ako nam čitanje testa daje samo procenu da bi test pao zbog određene greške, tako ćemo je i predstaviti.

Kampanje daju dobar primer kriterijuma. Ako je neki datum graničan, test vredi onoliko koliko njegovi podaci i provera mogu da otkriju grešku baš na toj granici. Isto pitanje možemo primeniti na svih šest oblasti kada odlučiš da pređemo na drugu fazu.

---

## Branislav04

Pređimo na drugu fazu. Primeni ove kriterijume na svih šest oblasti Explorer Partners V1 iz PR-a #161. Za svaki nalaz navedi konkretan dokaz iz repozitorijuma i predloži rešenje, bez menjanja koda, testova ili migracija.

---

## Codex · međuporuka

Ustaloviću koja lokalna revizija odgovara PR-u #161, pa ću za svaku oblast uporediti poslovna pravila sa proverama u postojećim testovima.

---

## Codex · međuporuka

Potvrdio sam da lokalni commit odgovara vrhu PR-a #161. Postojeći testovi već proveravaju konkretne iznose i stanje u bazi posle konflikta. Sada proveravam koje bi pojedinačne regresije još mogle da prođu kroz te provere.

---

## Codex

### Faza 2 — koliko testovi štite Explorer Partners V1

Postojeći testovi pružaju **konkretnu zaštitu od regresija**. Proveravaju iznos provizije, jednu isplatu pri paralelnom checkoutu i stanje baze posle neuspelog upisa. Najvažnije praznine su u scenarijima koji povezuju više poslovnih pravila, kao što su obračun provizije u korpi sa više tura i prikaz rezultata iste kupovine u analitici.

Analizirao sam commit `f46c49f2` i potvrdio da je na vrhu [PR-a #161](https://github.com/psw-ftn-2026-27/tim3/pull/161). Nalazi su zasnovani na čitanju specifikacija, implementacije i provera u testovima. Testove nisam pokretao, pa su opisane regresije procene na osnovu koda.

### 1. Pravila kampanja — poslednji dan važenja

**Dokaz.** Test kreiranja već odbija dve kampanje za istu turu koje dele tačno jedan dan. Test ranijeg završetka proverava i trenutak kada kampanja prelazi iz `Active` u `Ended`. U pregledanim testovima statusa nedostaje direktna provera da je kampanja **aktivna tokom svog poslednjeg planiranog dana**. Greška `endsOn <= today` umesto `endsOn < today` ugasila bi kampanju dan ranije. [Test preklapanja](https://github.com/psw-ftn-2026-27/tim3/blob/f46c49f2738767017cd696470842c9162b4e4cd9/backend/Modules/Payment/Payment.Tests/Unit/PartnerCampaigns/PartnerCampaignCreationTests.cs#L38) · [Test ranijeg završetka](https://github.com/psw-ftn-2026-27/tim3/blob/f46c49f2738767017cd696470842c9162b4e4cd9/backend/Modules/Payment/Payment.Tests/Unit/PartnerCampaigns/PartnerCampaignTests.cs#L59) · [Pravilo statusa](https://github.com/psw-ftn-2026-27/tim3/blob/f46c49f2738767017cd696470842c9162b4e4cd9/backend/Modules/Payment/Payment.Domain/PartnerCampaigns/PartnerCampaign.cs#L44)

**Predlog.** Dodati jedinični test za jednodnevnu kampanju koji proverava `Scheduled` pre početka, `Active` tokom tog UTC dana i `Ended` od naredne ponoći.

### 2. Validnost preporuke — kolekcija povučena posle dodavanja

**Dokaz.** HTTP test dodavanja proverava koja je kampanja sačuvana uz stavku, a checkout test potvrđuje da nova kampanja ne preuzima isteklu preporuku. Povlačenje kolekcije pri kupovini pokriva jedinični test. Nedostaje HTTP scenario koji potvrđuje da se povučena kolekcija ponovo proverava na checkoutu i da kupac ipak dobija turu bez provizije. [Dodavanje preporuke](https://github.com/psw-ftn-2026-27/tim3/blob/f46c49f2738767017cd696470842c9162b4e4cd9/backend/Modules/Payment/Payment.Tests/Integration/ShoppingCart/ShoppingCartRecommendationCommandTests.cs#L28) · [Istekla preporuka](https://github.com/psw-ftn-2026-27/tim3/blob/f46c49f2738767017cd696470842c9162b4e4cd9/backend/Modules/Payment/Payment.Tests/Integration/ShoppingCart/PartnerCheckoutTests.cs#L109) · [Povučena kolekcija](https://github.com/psw-ftn-2026-27/tim3/blob/f46c49f2738767017cd696470842c9162b4e4cd9/backend/Modules/Payment/Payment.Tests/Unit/PartnerSales/PartnerSaleEligibilityTests.cs#L31)

**Predlog.** Dodati turu preko objavljene kolekcije, zatim povući kolekciju i izvršiti checkout. Proveriti naplatu i token pristupa, kao i odsustvo partnerske prodaje i uplate partneru.

### 3. Provizija — osnovica po turi u korpi sa više stavki

**Dokaz.** Postojeći test precizno proverava turu od 100 EC, popust od 20 EC, plaćanje karticom od 30 EC, terećenje novčanika od 50 EC i proviziju od 12 EC. Korpa ima samo jednu turu, pa taj scenario ne bi razlikovao ispravnu osnovicu od 80 EC za preporučenu turu od pogrešne osnovice koja koristi cenu **cele korpe posle popusta**. [Sadržaj testne korpe](https://github.com/psw-ftn-2026-27/tim3/blob/f46c49f2738767017cd696470842c9162b4e4cd9/backend/Modules/Payment/Payment.Tests/Integration/Seeds/ShoppingCartSeed.cs#L95) · [Provera naplate](https://github.com/psw-ftn-2026-27/tim3/blob/f46c49f2738767017cd696470842c9162b4e4cd9/backend/Modules/Payment/Payment.Tests/Integration/ShoppingCart/PartnerCheckoutTests.cs#L163) · [Provera provizije](https://github.com/psw-ftn-2026-27/tim3/blob/f46c49f2738767017cd696470842c9162b4e4cd9/backend/Modules/Payment/Payment.Tests/Integration/ShoppingCart/PartnerCheckoutTests.cs#L181)

**Predlog.** U isti scenario dodati redovno kupljenu turu od 40 EC. Uz isti kupon za preporučenu turu i istu karticu, očekivati dva tokena, ukupno 90 EC naplate iz novčanika i tačno jednu partnersku prodaju sa osnovicom od 80 EC i provizijom od 12 EC.

### 4. Duple isplate — jedinstvenost upisa u bazi

**Dokaz.** Dva paralelna zahteva za istu korpu daju jedan uspeh, jednu naplatu, jedan token, jednu partnersku prodaju i jednu uplatu. Migracija dodatno uvodi jedinstvene indekse za prodaju po tokenu i uplatu po partnerskoj prodaji. Test paralelnog checkouta potvrđuje ishod celog toka. Mogao bi i dalje proći bez jednog od tih indeksa ako drugi zahtev bude odbijen pre pokušaja duplog upisa. [Paralelni checkout](https://github.com/psw-ftn-2026-27/tim3/blob/f46c49f2738767017cd696470842c9162b4e4cd9/backend/Modules/Payment/Payment.Tests/Integration/ShoppingCart/PartnerCheckoutTests.cs#L48) · [Jedinstveni indeksi](https://github.com/psw-ftn-2026-27/tim3/blob/f46c49f2738767017cd696470842c9162b4e4cd9/backend/Modules/Payment/Payment.Infrastructure/Persistence/Migrations/20261229115332_AddPartnerSales.cs#L72)

**Predlog.** Dodati PostgreSQL integracione provere koje odvojeno pokušavaju da upišu drugu prodaju za isti token i drugu uplatu za istu prodaju. U oba slučaja proveriti da baza odbija duplikat i da ostaje jedan zapis.

### 5. Atomarnost — odbijeno knjiženje provizije

**Dokaz.** Test konflikta verzije partnerovog novčanika osigurava da oba zahteva stignu do upisa. Zatim proverava da odbijeni checkout ostavlja korpu i novčanik netaknute, karticu važeću i bazu bez tokena i partnerske prodaje za tog kupca. Postoji i druga putanja greške: `CreditPartnerCommission` odbija uplatu koja bi prešla maksimalno stanje novčanika. Za partnerski checkout nema posebnog scenarija koji izaziva baš to odbijanje. [Test konflikta](https://github.com/psw-ftn-2026-27/tim3/blob/f46c49f2738767017cd696470842c9162b4e4cd9/backend/Modules/Payment/Payment.Tests/Integration/ShoppingCart/PartnerCheckoutTests.cs#L67) · [Provera stanja posle greške](https://github.com/psw-ftn-2026-27/tim3/blob/f46c49f2738767017cd696470842c9162b4e4cd9/backend/Modules/Payment/Payment.Tests/Integration/ShoppingCart/PartnerCheckoutTests.cs#L210) · [Ograničenje stanja](https://github.com/psw-ftn-2026-27/tim3/blob/f46c49f2738767017cd696470842c9162b4e4cd9/backend/Modules/Payment/Payment.Domain/Wallets/Wallet.cs#L99)

**Predlog.** Postaviti partnerov novčanik na stanje pri kojem uplata od 12 EC prelazi maksimum. Posle odbijenog checkouta proveriti iste efekte kao u testu konflikta, kao i nepromenjeno stanje i istoriju partnerovog novčanika.

### 6. Analitika — prosek i vrednost posle provizije u HTTP odgovoru

**Dokaz.** HTTP testovi proveravaju UTC granice, dnevne iznose, izolaciju podataka i ukupne iznose kroz paginaciju. Jedinični test proverava i prosek i vrednost posle provizije. Međutim, autorski HTTP test proverava **prisustvo** polja `averageSaleInEc` i `salesAfterCommissionInEc`, dok `AssertTotals` preskače njihove vrednosti. Zamena tih vrednosti pri popunjavanju DTO-a mogla bi zato da prođe kroz oba nivoa testova. [Autorski HTTP test](https://github.com/psw-ftn-2026-27/tim3/blob/f46c49f2738767017cd696470842c9162b4e4cd9/backend/Modules/Payment/Payment.Tests/Integration/AuthorPartnerSalesAnalytics/AuthorPartnerSalesAnalyticsQueryTests.cs#L75) · [Jedinični obračun](https://github.com/psw-ftn-2026-27/tim3/blob/f46c49f2738767017cd696470842c9162b4e4cd9/backend/Modules/Payment/Payment.Tests/Unit/PartnerSales/PartnerSalesStatisticsTests.cs#L25) · [Partnerska paginacija](https://github.com/psw-ftn-2026-27/tim3/blob/f46c49f2738767017cd696470842c9162b4e4cd9/backend/Modules/Payment/Payment.Tests/Integration/PartnerPerformanceAnalytics/PartnerPerformanceAnalyticsQueryTests.cs#L38)

**Predlog.** U postojećem HTTP scenariju sa dve prodaje od 15 i 14 EC i ukupnom provizijom od 8 EC proveriti da je prosek **14,5 EC**, a vrednost posle provizije **21 EC**.

Za treću fazu moj predlog je **nalaz 6**. Na njemu možeš precizno pokazati gde postojeće provere prestaju, kako regresija može da prođe i koje dve provere je hvataju.

---

## Branislav04

Pređimo na treću fazu i fokusirajmo se na nalaz 6. Objasni mi kako bi pogrešan prosek ili iznos posle provizije prošao postojeće testove i kako bi izgledale provere koje to hvataju. Nemoj još menjati testove.

---

## Codex · međuporuka

Proveriću kako se izračunate metrike prenose u HTTP odgovor i gde bi pogrešna vrednost prošla postojeće provere.

---

## Codex

### Faza 3 — pogrešne vrednosti u autorskoj analitici

**Pogrešan prosek ili iznos posle provizije mogao bi da prođe postojeće testove ako greška nastane pri popunjavanju HTTP odgovora.** Jedinični test proverava da `PartnerSalesStatistics` pravilno računa obe metrike. Zatim `AuthorPartnerSalesAnalyticsQueries` prenosi rezultate u DTO. Ako upit na tom mestu prosledi `report.SalesInEc` u oba polja, jedinični test bi i dalje prošao jer se domenski obračun nije promenio. [Jedinični test](https://github.com/psw-ftn-2026-27/tim3/blob/f46c49f2738767017cd696470842c9162b4e4cd9/backend/Modules/Payment/Payment.Tests/Unit/PartnerSales/PartnerSalesStatisticsTests.cs#L25) · [Popunjavanje DTO-a](https://github.com/psw-ftn-2026-27/tim3/blob/f46c49f2738767017cd696470842c9162b4e4cd9/backend/Modules/Payment/Payment.Application/AuthorPartnerSalesAnalytics/AuthorPartnerSalesAnalyticsQueries.cs#L31)

I HTTP testovi bi propustili tu grešku. Jedna provera potvrđuje da JSON sadrži ključeve `averageSaleInEc` i `salesAfterCommissionInEc`. Pomoćna metoda `AssertTotals` proverava vrednosti za broj prodaja, broj različitih kupaca, ukupnu prodaju i proviziju. Ako API vrati **29 EC u oba sporna polja**, nazivi polja, ostale metrike i dnevni iznosi i dalje bi bili ispravni. [Provera JSON polja](https://github.com/psw-ftn-2026-27/tim3/blob/f46c49f2738767017cd696470842c9162b4e4cd9/backend/Modules/Payment/Payment.Tests/Integration/AuthorPartnerSalesAnalytics/AuthorPartnerSalesAnalyticsQueryTests.cs#L75) · [Provera ukupnih vrednosti](https://github.com/psw-ftn-2026-27/tim3/blob/f46c49f2738767017cd696470842c9162b4e4cd9/backend/Modules/Payment/Payment.Tests/Integration/AuthorPartnerSalesAnalytics/AuthorPartnerSalesAnalyticsQueryTests.cs#L91)

### Kako bi izgledala dopuna testa

Postojeći scenario za završenu kampanju već ima dve prodaje od **15 i 14 EC**, sa ukupno **8 EC** provizije. Odmah posle `AssertTotals(report, expectedSales)` dovoljne su dve provere nad odgovorom API-ja. [Postojeći HTTP scenario](https://github.com/psw-ftn-2026-27/tim3/blob/f46c49f2738767017cd696470842c9162b4e4cd9/backend/Modules/Payment/Payment.Tests/Integration/AuthorPartnerSalesAnalytics/AuthorPartnerSalesAnalyticsQueryTests.cs#L29) · [Podaci o prodaji](https://github.com/psw-ftn-2026-27/tim3/blob/f46c49f2738767017cd696470842c9162b4e4cd9/backend/Modules/Payment/Payment.Tests/Integration/Seeds/PartnerSaleSeed.cs#L30)

```csharp
report.AverageSaleInEc.Should().Be(14.5m);          // (15 + 14) / 2
report.SalesAfterCommissionInEc.Should().Be(21L);  // (15 + 14) - 8
```

Prosek od **14,5 EC** hvata i grešku u kojoj celobrojno deljenje vrati **14 EC**. Očekivanih **21 EC** hvata slučaj u kojem odgovor vrati bruto iznos od **29 EC** jer je izostavljeno oduzimanje provizije. Očekivanja su izračunata iz poznatih testnih podataka, nezavisno od metode koja popunjava odgovor.

Za odbranu je dovoljno da pokažeš gde je praznina: **jedinični test proverava račun, a ove dve HTTP provere potvrđuju da tačan rezultat stiže do klijenta.** Prikazana dopuna je predlog za postojeći scenario. Testovi nisu menjani ni pokretani.

---

## Branislav04

Sačuvaj ovu konverzaciju kao Markdown u `docs/analysis/Branislav04`, napravi commit na grani `analysis/Branislav04`, uradi push i ispiši pun URL commita na GitHubu. Nemoj menjati implementaciju, testove ni migracije.
