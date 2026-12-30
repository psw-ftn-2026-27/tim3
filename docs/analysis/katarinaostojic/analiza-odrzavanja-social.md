# Analiza lakoće održavanja: modul Social

Razgovor sa Claude Code-om od 30.12.2026. o tome da li je serverski kod lako razumeti, izmeniti i proširiti.

- Moje poruke su prenete doslovno, kao citati, a odgovori u celini. Pozivi alata su izostavljeni.
- Linkovi vode na verziju koda koja je analizirana (`4fafce0`), pa brojevi linija ostaju tačni.
- Tokom analize kod nije menjan, a testovi nisu pokretani.

## Sadržaj

1. Početak analize
2. Kriterijumi za analizu
3. Analiza modula Social
4. Problem 1 detaljnije i pitanja za odbranu
5. Moji odgovori na pitanja za odbranu

## 1. Početak analize

### Katarina

> sada idemo na analizu koda

### Claude

Proveravam da li u projektu postoji nešto pod tim nazivom, da znam na šta tačno misliš.

Može, samo nisam sigurna na šta misliš, jer u projektu nema zadatka ni protokola koji se zove „analiza koda“. Vidim tri mogućnosti:

1. **Pregled koda kartice Preporuke.** Prođem ceo modul i delove u Social-u i Exploration-u, pa ti dam spisak: moguće greške, predugačke klase i metode i testovi koji nedostaju. Ništa ne menjam dok ne izabereš šta da ispravimo.
2. **Zadatak sa predmeta ili nova kartica.** Ako imaš tekst, nalepi ga ovde, pa krećemo od njega.
3. **Da ti razumeš kod**, na primer za odbranu. Prolazimo kroz napisano deo po deo i ja te ispitujem. Za to pošalji `/psw-ucenje` kao novu poruku.

Ako nemaš zadatak, predlažem prvu. Kreće od onoga što smo upravo završili, a već imamo i tri predloga recenzenata koja u nju ulaze.

## 2. Kriterijumi za analizu

### Katarina

> Želim da sprovedemo analizu lakoće održavanja serverske aplikacije u ovom rešenju (folder backend). Zanima me da li je kod zaista lako razumeti, izmeniti i proširiti, ili samo prolazi pragove metrika koje meri naš CI (MELOC, CYCLO, NOP, CLOC, WMC, NAD, NMD, CBO, DIT).
>
> Još ne pokreći analizu i ne menjaj kod. Prvo mi treba pomoć da razumem šta konkretno treba uzeti u obzir. Brine me da ćeš, ako ostanemo na visokom nivou (npr. „analiziraj održivost"), samo prepisati metrike ili nabrojati opšte savete.
>
> Pogledaj strukturu rešenja i pravila u AGENTS.md, pa mi predloži 5 do 7 kriterijuma. Za svaki napiši:
> - šta se proverava i zašto je važno za buduće izmene
> - kako bi to proverio u ovom kodu
> - šta metrike tu ne mogu da pokažu
> - kratak primer dobrog ili lošeg koda iz ovog repozitorijuma
>
> Na kraju preporuči 3 kriterijuma i 2 do 3 modula za analizu od jednog sata i obrazloži izbor. Piši na srpskom, dovoljno da razumem, bez preopterećivanja tekstom.

### Claude

Analizu nisam pokrenula, samo sam potražila primere. Zato su primeri ispod ilustracije kriterijuma, a ne nalazi.

Van baze znanja: lekcije ne pokrivaju lakoću održavanja kao celinu, pa su kriterijumi moj predlog, oslonjen na `backend/AGENTS.md`.

#### Kriterijumi

##### 1. Kod se razume bez spoljnog znanja
- **Šta i zašto:** da li se iz klase vidi šta radi i zašto. Ko je menja za mesec dana nema autora pored sebe.
- **Kako proveriti:** pročitam jednu operaciju od kontrolera do baze i beležim svako mesto gde moram da tražim objašnjenje drugde.
- **Šta metrike ne vide:** nazive, komentare i pretpostavke.
- **Loš primer:** [ProfileViewingQueries](https://github.com/psw-ftn-2026-27/tim3/blob/4fafce039690b50222adb032ce0567d698dfbd3e/backend/Modules/Social/Social.Application/ProfileViewing/ProfileViewingQueries.cs#L52) koristi oznaku `P5` za više različitih pravila. Oznake potiču iz specifikacija u `.workspace/`, koji nije na git-u, pa ih drugi član tima ne može otvoriti.

##### 2. Jedno pravilo je na jednom mestu
- **Šta i zašto:** kad se pravilo promeni, menja se jedno mesto. Inače se neko lako preskoči.
- **Kako proveriti:** izaberem nekoliko poslovnih pravila i nađem svako mesto koje ih ponavlja, u domenu, upitima i drugim modulima.
- **Šta metrike ne vide:** ponavljanje. Tri kratke metode sa istim uslovom su sve zelene.
- **Loš primer:** [BlogReadRepository](https://github.com/psw-ftn-2026-27/tim3/blob/4fafce039690b50222adb032ce0567d698dfbd3e/backend/Modules/Social/Social.Infrastructure/Persistence/Blogs/BlogReadRepository.cs#L30) tri puta ponavlja uslov koji su blogovi javni:
  ```csharp
  blog.Status == BlogStatus.Published || blog.Status == BlogStatus.Closed
  ```
- **Dobar primer:** [TourReadRepository](https://github.com/psw-ftn-2026-27/tim3/blob/4fafce039690b50222adb032ce0567d698dfbd3e/backend/Modules/Exploration/Exploration.Infrastructure/Persistence/Tours/TourReadRepository.cs#L205) isti problem rešava metodom `PublishedTours()`.

##### 3. Cena proširenja
- **Šta i zašto:** koliko postojećih mesta se menja kad stigne očekivan zahtev, na primer nova vrsta izazova.
- **Kako proveriti:** zamislim konkretan zahtev i popišem fajlove koje bih menjala, odvojeno od novih. Uporedim sa sličnim commit-ima iz istorije.
- **Šta metrike ne vide:** izmene rasute po više klasa. CBO broji zavisnosti jedne klase, ne i put jedne izmene.
- **Primer za proveru:** [ThematicChallengePlayReadRepository](https://github.com/psw-ftn-2026-27/tim3/blob/4fafce039690b50222adb032ce0567d698dfbd3e/backend/Modules/Games/Games.Infrastructure/Persistence/ThematicChallengeParticipations/ThematicChallengePlayReadRepository.cs#L85) ima po jednu metodu za kviz, društveni i lokacijski izazov. Četvrta vrsta traži još jednu, i to verovatno ne samo ovde.

##### 4. Pravila čuva kod, a ne dogovor
- **Šta i zašto:** da li pogrešna upotreba pada odmah ili se oslanja na to da je neko pročitao komentar.
- **Kako proveriti:** tražim javne metode čiji komentar kaže ko sme da ih zove ili kojim redom.
- **Šta metrike ne vide:** da ispravna, kratka metoda može pogrešno da se pozove.
- **Loš primer:** [Quiz.PublishWithChain](https://github.com/psw-ftn-2026-27/tim3/blob/4fafce039690b50222adb032ce0567d698dfbd3e/backend/Modules/Games/Games.Domain/Quizzes/Quiz.cs#L73) je javna, a samo komentar kaže da je zovu dve klase.
- **Dobar primer:** `Publish()` u istoj klasi sam odbija kviz koji je u lancu.

##### 5. Kontrakti između modula su uski i stabilni
- **Šta i zašto:** izmena kontrakta pogađa druge timove, pa svaka metoda u njemu ima trajnu cenu.
- **Kako proveriti:** za svaku metodu popišem ko je koristi i da li otkriva unutrašnjost modula.
- **Šta metrike ne vide:** interfejse CBO uopšte ne broji. Arhitektonski testovi čuvaju smer zavisnosti, ali ne i širinu kontrakta.
- **Primer za proveru:** [IExplorationApi](https://github.com/psw-ftn-2026-27/tim3/blob/4fafce039690b50222adb032ce0567d698dfbd3e/backend/Modules/Exploration/Exploration.Contracts/IExplorationApi.cs) ima 11 metoda i koristi ga pet modula. Metoda `GetAllTourCompletionsAsync` postoji samo zbog Preporuka.

##### 6. Testovi dozvoljavaju bezbednu izmenu
- **Šta i zašto:** test treba da padne kad se pokvari ponašanje, a ne kad se kod samo preuredi.
- **Kako proveriti:** za izabrano pravilo pitam koji bi test pao kad bih ga promenila. Gledam i da li domen sam čita vreme, jer se tada granični slučajevi teško testiraju.
- **Šta metrike ne vide:** pokrivenost kaže da se linija izvršila, ne i da je rezultat proveren.
- **Dobar primer:** `CartPurchasing.Checkout` prima `purchasedAt`, pa [test](https://github.com/psw-ftn-2026-27/tim3/blob/4fafce039690b50222adb032ce0567d698dfbd3e/backend/Modules/Payment/Payment.Tests/Unit/ShoppingCarts/CartCheckoutTests.cs) bira trenutak i proverava ishod.
- **Slabiji primer:** [Tour.Publish](https://github.com/psw-ftn-2026-27/tim3/blob/4fafce039690b50222adb032ce0567d698dfbd3e/backend/Modules/Exploration/Exploration.Domain/Tours/Tour.cs#L124) sam čita `DateTime.UtcNow`.

#### Preporuka za jedan sat

**Kriterijumi 1, 2 i 3**, jer svaki odgovara na po jedan deo tvog pitanja: da li je kod lako razumeti, izmeniti i proširiti. Metrike ih uz to najmanje pokrivaju.

| Modul | Zašto |
|---|---|
| **Games** | najveći (oko 8.300 linija bez testova), sa više vrsta izazova, pa je najbolji za cenu proširenja |
| **Social** | najčešće menjan (69 commit-a) i sa najviše `P` oznaka, pa je dobar za razumljivost i ponovljena pravila |
| **Payment**, ako ostane vremena | složena pravila cene i kupovine, dobar za poređenje |

U svakom modulu bih uzela jednu ili dve celine, na primer tematske izazove i blogove, a ne ceo modul. Deo koda u Social-u i Payment-u smo pisale ti i ja, pa tu treba biti posebno kritičan.

**Da ne dobiješ prepisane metrike,** svaki nalaz mora da ima:
1. fajl i liniju
2. konkretnu buduću izmenu koju otežava
3. posledicu, na primer šta bi neko zaboravio da promeni
4. proveru da nije namerno: računanje udaljenosti postoji u tri modula, ali `AGENTS.md` traži oprez sa deljenim kodom

Nalaz bez zamislive izmene se odbacuje, a beleži se i ono što je dobro rešeno.

## 3. Analiza modula Social

### Katarina

> Sprovedi analizu po kriterijumima: 1 2 3, nad modulom social Ne menjaj kod.
>
> Za svaki problem navedi:
> - datoteku, klasu i metodu
> - šta je problem, uz kratak isečak koda
> - konkretnu buduću izmenu koju bi taj problem otežao
> - predlog rešenja i procenu truda (mali, srednji, veliki)
> - koliko si siguran i šta bi moglo da opravda postojeće rešenje
>
> Pravila:
> - Prijavi samo ono što si potvrdio čitanjem koda.
> - Prekoračena metrika sama po sebi nije problem. Registracija servisa ili prepisivanje polja sme da bude dugačko.
> - Poštuj arhitekturu i granice modula iz AGENTS.md. Ako misliš da je samo pravilo problem, to posebno naglasi.
>
> Daj najviše 8 problema, poređanih po uticaju na održavanje. Na kraju navedi 2 do 3 mesta koja su dobro rešena i zašto.

### Claude

Kandidati su jasni. Pre nego što ih prijavim, proveravam da li ih neko pravilo opravdava i koliko su slične izmene ranije koštale.

**Domenski sloj Social-a je dobar. Održavanje najviše otežavaju upiti u aplikacionom sloju, koji ponovo pišu pravila ili sami sklapaju iste podatke.** Našla sam 8 problema, poređanih po uticaju. Sve sam potvrdila čitanjem koda, a testove nisam pokretala.

#### Problemi

##### 1. Pravilo „ko sme“ postoji i u domenu i u upitu
**Gde:** [OutingPlanningQueries.ToAnnouncementAsync](https://github.com/psw-ftn-2026-27/tim3/blob/4fafce039690b50222adb032ce0567d698dfbd3e/backend/Modules/Social/Social.Application/OutingPlanning/OutingPlanningQueries.cs#L71) i [ClubMembershipQueries.GetClubAsync](https://github.com/psw-ftn-2026-27/tim3/blob/4fafce039690b50222adb032ce0567d698dfbd3e/backend/Modules/Social/Social.Application/ClubMembership/ClubMembershipQueries.cs#L31)

```csharp
var canCancel = club.IsOwnerOrModerator(userId) && outing.CanBeCancelledOn(today);
```

- **Problem:** isti uslov o ulozi proverava i `OutingScheduling.Cancel`. Slično je sa zahtevima za članstvo: `Club.AcceptRequest` odlučuje ko odgovara, a upit posebno odlučuje ko ih vidi.
- **Buduća izmena:** „izlazak otkazuje samo organizator“. Ako promeniš samo domen, moderator i dalje vidi dugme koje server odbija.
- **Rešenje:** `OutingScheduling.CanCancel(...)`, koji koriste i komanda i upit. **Trud:** mali za izlazak, srednji za zahteve.
- **Sigurnost:** visoka. Videti zahteve i odgovoriti na njih mogu biti namerno odvojena pravila, ali kod otkazivanja to ne važi.

##### 2. `BlogDto` nekad stiže nepopunjen
**Gde:** [BlogReadRepository.ProjectToDtos](https://github.com/psw-ftn-2026-27/tim3/blob/4fafce039690b50222adb032ce0567d698dfbd3e/backend/Modules/Social/Social.Infrastructure/Persistence/Blogs/BlogReadRepository.cs#L68), [SocialMapperProfile](https://github.com/psw-ftn-2026-27/tim3/blob/4fafce039690b50222adb032ce0567d698dfbd3e/backend/Modules/Social/Social.Application/SocialMapperProfile.cs#L11), [BlogAuthoringQueries.GetByAuthorAsync](https://github.com/psw-ftn-2026-27/tim3/blob/4fafce039690b50222adb032ce0567d698dfbd3e/backend/Modules/Social/Social.Application/BlogAuthoring/BlogAuthoringQueries.cs#L18)

```csharp
blog.AuthorId,
"",      // ime autora, popunjava ga neko kasnije
```

- **Problem:** ime autora i naziv ture popunjavaju samo neki upiti. Tip ne govori kada su podaci potpuni, a `GetByAuthorAsync` ih vraća prazne.
- **Buduća izmena:** prikaz naziva ture na „My blogs“. Polje već postoji, ali je uvek `null`. Novo polje se uz to dodaje i u projekciju i, po potrebi, u mapper.
- **Rešenje:** repozitorijum vraća `BlogRowDto`, a upit pravi potpun DTO, kao što `ClubDetailsRowDto` već radi. **Trud:** srednji.
- **Sigurnost:** visoka. Opravdanje je manje tipova i to što te stranice danas ne prikazuju ta polja.

##### 3. Oznake `P5` ne može da protumači niko sem autora
**Gde:** [ProfileViewingQueries.GetProfileAsync](https://github.com/psw-ftn-2026-27/tim3/blob/4fafce039690b50222adb032ce0567d698dfbd3e/backend/Modules/Social/Social.Application/ProfileViewing/ProfileViewingQueries.cs#L52), a najviše ih je u [Outing.cs](https://github.com/psw-ftn-2026-27/tim3/blob/4fafce039690b50222adb032ce0567d698dfbd3e/backend/Modules/Social/Social.Domain/Outings/Outing.cs#L43)

```csharp
// P5: an existing user without a profile shows the basic identity, no segments.
// ... so there is no "unavailable" state to degrade for (P5)
// ... An unavailable graph also means there is nothing to show (P5).
```

- **Problem:** u Social-u je 110 redova sa takvim oznakama, a specifikacije su u `.workspace/`, koji Git ignoriše. U ovoj klasi `P5` označava različita pravila.
- **Buduća izmena:** promena pravila P3 za izlaske. `Outing.cs` ima dva različita P3, za datum polaska i za otključavanje poklona.
- **Rešenje:** ukloniti brojeve, a ostaviti rečenice, koje su uglavnom jasne. **Trud:** mali.
- **Sigurnost:** visoka da veza ne vodi nikuda, srednja za uticaj, jer rečenice većinom nose smisao.
- **⚠ Ovde je problem i pravilo:** specifikacije ostaju lokalne, a `AGENTS.md` ne kaže da se na njih ne poziva iz koda. Deo ovih komentara je iz naših PR-ova.

##### 4. Ime i slika osobe se sklapaju u šest klasa
**Gde:** na primer [FollowRequestingQueries](https://github.com/psw-ftn-2026-27/tim3/blob/4fafce039690b50222adb032ce0567d698dfbd3e/backend/Modules/Social/Social.Application/FollowRequesting/FollowRequestingQueries.cs#L44) i [ClubRosterQueries](https://github.com/psw-ftn-2026-27/tim3/blob/4fafce039690b50222adb032ce0567d698dfbd3e/backend/Modules/Social/Social.Application/ClubRoster/ClubRosterQueries.cs#L50)

```csharp
names.GetValueOrDefault(row.SenderId, ""), avatars.GetValueOrDefault(row.SenderId)
```

- **Problem:** slike se učitavaju na devet mesta, a prazno ime kao zamena piše se na petnaest.
- **Buduća izmena:** „Deleted user“ umesto praznog imena, ili oznaka uz ime. Commit `0853d26`, koji je dodao slike i ime autora bloga, menjao je 12 fajlova.
- **Rešenje:** jedna obična klasa u aplikacionom sloju koja za listu ID-jeva vraća ime i sliku. **Trud:** srednji.
- **Sigurnost:** visoka da se ponavlja, srednja za rešenje. Takva klasa nije opisana u `AGENTS.md`, pa je prvo treba dogovoriti.

##### 5. Provera dostupnosti ture može da se preskoči greškom
**Gde:** [konstruktor klase Blog](https://github.com/psw-ftn-2026-27/tim3/blob/4fafce039690b50222adb032ce0567d698dfbd3e/backend/Modules/Social/Social.Domain/Blogs/Blog.cs#L28) i `Blog.Update`

```csharp
Guid? tourId = null, bool tourAvailable = true
```

- **Problem:** ko prosledi turu, a zaboravi poslednji parametar, dobija blog vezan za neproverenu turu, bez greške.
- **Buduća izmena:** nov način pravljenja bloga, na primer iz završene ture.
- **Rešenje:** podrazumevana vrednost `false`. Blog bez ture i dalje prolazi, jer se provera radi samo kad ture ima. **Trud:** mali.
- **Sigurnost:** visoka. Danas `BlogAuthoringService` uvek šalje vrednost, pa ovo **nije trenutna greška**.

##### 6. „Javno vidljiv blog“ je napisan na četiri mesta
**Gde:** [BlogReadRepository, linije 30, 45 i 61](https://github.com/psw-ftn-2026-27/tim3/blob/4fafce039690b50222adb032ce0567d698dfbd3e/backend/Modules/Social/Social.Infrastructure/Persistence/Blogs/BlogReadRepository.cs#L30) i [BlogReadingQueries.GetByIdAsync](https://github.com/psw-ftn-2026-27/tim3/blob/4fafce039690b50222adb032ce0567d698dfbd3e/backend/Modules/Social/Social.Application/BlogReading/BlogReadingQueries.cs#L29)

```csharp
blog.Status == BlogStatus.Published || blog.Status == BlogStatus.Closed   // liste
blog.Status == BlogStatus.Draft                                           // detalji: 404
```

- **Buduća izmena:** status `Hidden`. Liste bi ga sakrile, a detalji bi ga i dalje prikazali, jer proveravaju samo `Draft`.
- **Rešenje:** metoda `VisibleBlogs()` u repozitorijumu, po ugledu na `PublishedTours()` u Exploration-u, i ista provera u detaljima. **Trud:** mali.
- **Sigurnost:** visoka. Opravdanje je to što danas postoje samo tri statusa.

##### 7. Traženje zakazanog izlaska je ponovljeno
**Gde:** [OutingPlanningQueries:42](https://github.com/psw-ftn-2026-27/tim3/blob/4fafce039690b50222adb032ce0567d698dfbd3e/backend/Modules/Social/Social.Application/OutingPlanning/OutingPlanningQueries.cs#L42) i [OutingCalendarQueries:42](https://github.com/psw-ftn-2026-27/tim3/blob/4fafce039690b50222adb032ce0567d698dfbd3e/backend/Modules/Social/Social.Application/OutingCalendar/OutingCalendarQueries.cs#L42); isti izbor pravi i `OutingScheduling.Schedule`

```csharp
var outing = upcomingOutings.FirstOrDefault(upcomingOuting => upcomingOuting.IsScheduledOn(today));
```

- **Buduća izmena:** klub sme da ima dva zakazana izlaska. Oba upita bi uzela prvi, bez određenog redosleda, pa najava i kalendar mogu da prikažu različite.
- **Rešenje:** `OutingScheduling.FindScheduled(outings, today)` na sva tri mesta. **Trud:** mali.
- **Sigurnost:** srednja. Samo pravilo je već na jednom mestu, u `IsScheduledOn`, a ponavlja se izbor.

##### 8. Isto obaveštenje je napisano dva puta
**Gde:** `NotifyParticipantsAsync` u [ClubChronicleService](https://github.com/psw-ftn-2026-27/tim3/blob/4fafce039690b50222adb032ce0567d698dfbd3e/backend/Modules/Social/Social.Application/ClubChronicle/ClubChronicleService.cs#L97) i [OutingClosingService](https://github.com/psw-ftn-2026-27/tim3/blob/4fafce039690b50222adb032ce0567d698dfbd3e/backend/Modules/Social/Social.Application/OutingClosing/OutingClosingService.cs#L61)

```csharp
$"{club.Name} published \"{entry.Details.Title}\", and you are in it."
```

- **Buduća izmena:** drugačiji tekst, adresa ili primaoci. Lako se promeni samo jedna kopija, a u testovima sam našla samo proveru naslova.
- **Rešenje:** jedna zajednička klasa za obaveštenje o priči. **Trud:** mali.
- **Sigurnost:** visoka da su kopije iste, srednja za uticaj. Dve kopije su prihvatljive dok se ne pojavi treća.

#### Dobro rešeno

- **[Profile.RelationTo](https://github.com/psw-ftn-2026-27/tim3/blob/4fafce039690b50222adb032ce0567d698dfbd3e/backend/Modules/Social/Social.Domain/Profiles/Profile.cs#L102):** pretraga, predlozi, tuđ profil i slanje zahteva pitaju istu metodu, pa se pravilo od 7 dana menja na jednom mestu.
- **[ParcelSolving.CanSolve](https://github.com/psw-ftn-2026-27/tim3/blob/4fafce039690b50222adb032ce0567d698dfbd3e/backend/Modules/Social/Social.Domain/OutingParticipations/ParcelSolving.cs#L54):** kalendar pita domen šta korisnik sme, umesto da ponavlja uslov. To je uzor za problem 1.
- **[Outing](https://github.com/psw-ftn-2026-27/tim3/blob/4fafce039690b50222adb032ce0567d698dfbd3e/backend/Modules/Social/Social.Domain/Outings/Outing.cs#L55):** „danas“ dobija kao parametar, a svako pravilo o datumu ima svoje ime. Zato se lako testira i menja.

#### Šta nisam prijavila

`SocialModuleExtensions`, dugačka mapiranja i ponovljeni `GetClubAsync` nisu na spisku, jer ne nalazim izmenu koju bi ozbiljno otežali.

**Prvo bih ispravila otkazivanje izlaska (1) i dostupnost ture (5):** trud je mali, a sprečavaju stvarne greške. Pošto je to kod tima Social, dogovori se sa njima pre izmene.

## 4. Problem 1 detaljnije i pitanja za odbranu

### Katarina

> Najviše me zanima problem 1. Objasni mi ga detaljnije:
> 1. Kako kod sada radi, korak po korak?
> 2. Zašto je to problem za održavanje? Pokaži na primeru jedne realne izmene i nabroj šta bi sve moralo da se menja.
> 3. Koja su dva moguća rešenja? Uporedi prednosti, mane i rizike, uključujući opciju da se ništa ne menja.
> 4. Kako bi izgledao kod pre i posle za rešenje koje preporučuješ?
> 5. Koji postojeći testovi štite tu izmenu, a koji nedostaju?
>
> Još ne menjaj kod. Posle objašnjenja mi postavi 3 pitanja kakva bi asistent mogao da postavi na odbrani.

### Claude

**Ukratko:** ko sme da otkaže izlazak piše na dva mesta. Danas se ta mesta slažu, pa greške nema, ali ništa ne garantuje da će ostati usklađena.

#### 1. Kako kod sada radi

**Prikaz dugmeta (upit):**
1. Stranica kluba traži zakazani izlazak, a kontroler poziva `GetScheduledOutingAsync`.
2. Upit učita klub i izlazak. Ko nije član, dobija prazan odgovor.
3. [ToAnnouncementAsync](https://github.com/psw-ftn-2026-27/tim3/blob/4fafce039690b50222adb032ce0567d698dfbd3e/backend/Modules/Social/Social.Application/OutingPlanning/OutingPlanningQueries.cs#L71) **sam računa** `canCancel`: korisnik je vlasnik ili moderator, a dan polaska još nije došao.
4. Klijent prikaže „Cancel outing“ samo kad je `canCancel` tačno.

**Klik na dugme (komanda):**
1. Kontroler poziva `OutingPlanningService.CancelAsync`, koji učita klub i izlazak.
2. [OutingScheduling.Cancel](https://github.com/psw-ftn-2026-27/tim3/blob/4fafce039690b50222adb032ce0567d698dfbd3e/backend/Modules/Social/Social.Domain/Outings/OutingScheduling.cs#L34) **ponovo proverava** ulogu. Ko nema pravo, dobija 404.
3. `Outing.Cancel` proverava datum pomoću `CanBeCancelledOn`.
4. Servis čuva izmenu i obaveštava članove.

Pravilo o **datumu** je na jednom mestu, jer obe strane pitaju `CanBeCancelledOn`. Ponavljaju se uslov o **ulozi** i način na koji se ta dva uslova spajaju.

#### 2. Zašto je to problem

**Primer izmene:** izlazak sme da otkaže samo član koji ga je zakazao.

| Šta se menja | Ako se zaboravi |
|---|---|
| `OutingScheduling.Cancel` | staro pravilo i dalje važi |
| `OutingPlanningQueries`, linija 71 | dugme se prikazuje pogrešnim ljudima |
| komentari iznad `Cancel` i u `OutingAnnouncementDto` | opisuju staro pravilo |
| testovi | vidi tačku 5 |

Klijent se ne menja, jer samo čita `canCancel`.

**Najverovatnija greška:** promeniš samo domen. Moderator i dalje vidi dugme, klikne ga i dobije grešku. Podaci ostaju ispravni, jer ih domen štiti, ali je prikaz netačan, a kompajler to ne prijavljuje.

#### 3. Moguća rešenja

| | Prednosti | Mane i rizici |
|---|---|---|
| **A. `OutingScheduling.CanCancel`**, koristi ga upit, a pravilo o ulozi deli sa `Cancel` | pravilo je na jednom mestu; isti obrazac već postoji u `ParcelSolving.CanSolve` | još jedna javna metoda; mali rizik da se pri izmeni pomešaju 404 i poruka o datumu |
| **B. `Club.CanCancelOutings(userId)`**, zovu je i upit i komanda | najmanja izmena; uloga dobija jasno ime | klub ne zna ko je organizator, pa za primer iz tačke 2 metoda nije dovoljna; upit i dalje sam spaja ulogu i datum |
| **C. Ne menjati ništa** | nema rizika ni posla; danas radi ispravno | sledeća izmena mora da pogodi oba mesta |

**Preporučujem A.** I `backend/AGENTS.md` kaže da upit pita domenski servis kad pravilo obuhvata više agregata. Opcija C je razumna ako se pravilo sigurno neće menjati.

#### 4. Pre i posle

**Pre:**

```csharp
// OutingScheduling
public static void Cancel(Club club, Outing outing, Guid userId, DateOnly today)
{
    if (!club.IsOwnerOrModerator(userId))
    {
        throw new NotFoundException($"Outing {outing.Id} does not exist.");
    }

    outing.Cancel(today);
}

// OutingPlanningQueries
var canCancel = club.IsOwnerOrModerator(userId) && outing.CanBeCancelledOn(today);
```

**Posle:**

```csharp
// OutingScheduling
public static void Cancel(Club club, Outing outing, Guid userId, DateOnly today)
{
    if (!HasRightToCancel(club, userId))
    {
        throw new NotFoundException($"Outing {outing.Id} does not exist.");
    }

    outing.Cancel(today);
}

// The rule behind Cancel, also asked by the announcement query.
public static bool CanCancel(Club club, Outing outing, Guid userId, DateOnly today)
{
    return HasRightToCancel(club, userId) && outing.CanBeCancelledOn(today);
}

private static bool HasRightToCancel(Club club, Guid userId)
{
    return club.IsOwnerOrModerator(userId);
}

// OutingPlanningQueries
var canCancel = OutingScheduling.CanCancel(club, outing, userId, today);
```

`Cancel` ne poziva `CanCancel`, jer nedostatak prava i prekasno otkazivanje daju različite greške. Za pravilo „samo organizator“ menjala bi se samo `HasRightToCancel`, koja bi primala i izlazak.

`canWrapUp`, u sledećoj liniji upita, ima isti obrazac. Njega bih ostavila za zasebnu izmenu.

#### 5. Testovi

**Već štite izmenu:**
- `Regular_member_cannot_cancel_an_outing`: običan član ne može da otkaže.
- `Outing_is_cancelled_the_day_before_departure` i `Outing_cannot_be_cancelled_on_the_departure_day`: granica datuma.
- `Owner_may_cancel_the_announced_outing` i `Regular_member_may_not_cancel_the_announced_outing`: `canCancel` za vlasnika i običnog člana.
- `Organizer_cancels_the_outing_and_it_is_saved_as_cancelled`: otkazivanje se čuva. **Naziv je netačan:** test otkazuje moderator, a izlazak je zakazao vlasnik.

**Nedostaju:**
1. **Moderator koji nije organizator dobija `canCancel = true`.** Ovo je najvažniji: kad bi se promenio samo domen, nijedan sadašnji test upita ne bi pao, jer je vlasnik u njima ujedno i organizator.
2. **Na dan polaska vlasnik dobija `canCancel = false`.** Na taj dan se sada proverava samo `CanWrapUp`.

Oba bih dodala **pre** izmene: treba da prođu i na starom i na novom kodu, i tako pokažu da se ponašanje nije promenilo.

#### Pitanja za odbranu

1. Ako domen ionako odbija nedozvoljeno otkazivanje, zašto server uopšte šalje `canCancel`? Šta bi se desilo da ga nema, a šta da postoji samo ta provera, bez one u domenu?
2. Zašto je pravilo u domenskom servisu `OutingScheduling`, a ne u agregatu `Outing` ili u `OutingPlanningService`?
3. Zašto `Cancel` ne može jednostavno da pozove `CanCancel` i baci jednu grešku ako je rezultat netačan? Šta bi korisnik time izgubio?

Pokušaj da odgovoriš svojim rečima, pa ću ti reći šta stoji, a šta bi trebalo dopuniti.

## 5. Moji odgovori na pitanja za odbranu

### Katarina

> Imaju razlicite uloge: domen stiti podatke, a canCancel sluzi samo za prikaz. Da nema canCancel klijent bi prikazivao dugme svima, pa bi korisnik tek posle klika dobio gresku, ili bi morao sam da ponovi pravilo, sto bi bila jos jedna kopija. Da postoji samo canCancel sakriveno dugme nije zastita. Bilo ko bi mogao direktno da posalje zahtev serveru i otkaze izlazak bez prava.
>
> 2. Zato sto pravilo trazi podatke iz dva agregata: Club zna ko je vlasnik ili moderator, a Outing zna datum polaska.
> 3. cancancel vraca samo tacno ili netacno, pa se gubi razlog odbijanja. A razlozi su razliciti
>
> Sa jednom greskom bi, na primer, vlasnik koji zakasni dobio 404 i ne bi znao zašto otkazivanje nije uspelo. Zato obe metode dele samo proveru uloge,  a cancel zadrzava dve odvojene greske.

### Claude

**Odgovori su ti tačni. Prvi i treći bi prošli na odbrani, a drugi treba dopuniti.**

#### 1. Zašto postoji `canCancel`: tačno
Dobro si razdvojila zaštitu od prikaza i primetila da bi klijent bez `canCancel` morao da napravi još jednu kopiju pravila.

Budi preciznija na dva mesta, jer asistent tu može da te uhvati:
- **„Dugme svima“** znači svim članovima kluba. Ko nije član, ne dobija ni najavu.
- **„Bilo ko“** znači svaki prijavljeni korisnik sa ulogom `explorer`. Neprijavljenog i administratora i dalje zaustavlja `[Authorize]` na kontroleru, ali on ne zna ko je vlasnik ili moderator kluba.

#### 2. Zašto domenski servis: tačno, ali nepotpuno
Objasnila si zašto pravilo nije u `Outing`: potrebna su dva agregata, a `Outing` čuva samo ID kluba. Nisi odgovorila na drugi deo, **zašto nije u `OutingPlanningService`**, iako i on učitava oba agregata.

Dopuna:
- Aplikacioni servis koordiniše: učita, pozove domen i sačuva. Poslovna pravila po konvenciji projekta pripadaju domenu.
- Iz domena isto pravilo mogu da pitaju i komanda i upit. Da je u servisu za komande, upit bi ga opet kopirao, a to je baš problem 1.
- U domenu se testira jediničnim testom, bez baze i HTTP-a.

#### 3. Zašto `Cancel` ne poziva samo `CanCancel`: tačno
Primer sa vlasnikom koji zakasni je odličan. Možeš da dodaš i obrnut slučaj: 404 za korisnika bez prava je nameran, jer mu server ne potvrđuje da izlazak postoji. Kad bi svi dobijali poruku o datumu, on bi to saznao.

#### Moguća potpitanja
- **„Da li je ponavljanje potpuno nestalo?“** Pravilo o ulozi i datumu jeste. `Cancel` i `CanCancel` i dalje svaka za sebe spajaju ta dva uslova, ali su jedna pored druge u istoj klasi.
- **„Šta ako se stanje promeni posle prikaza dugmeta?“** Na primer, korisnik otvori stranicu pre ponoći, a klikne na dan polaska. `canCancel` je tada zastareo, ali domen proverava ponovo i odbija. To je još jedan razlog zašto su potrebne obe provere.

Za odbranu zapamti jednu rečenicu: **domen odlučuje, upit ga pita, a klijent samo prikazuje odgovor.**
