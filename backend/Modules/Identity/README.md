# Modul Identity

Modul Identity je platformski modul zadužen za registraciju korisnika, prijavu lozinkom i Google nalogom, izdavanje JWT-a (JSON Web Token), sesije prijavljenih korisnika i zabranu naloga. Sastoji se od tri projekta. Projekat `Identity` sadrži sam modul, projekat `Identity.Contracts` njegov kontrakt prema drugim modulima, a projekat `Identity.Tests` njegove testove. Studenti ovaj modul koriste kroz njegove krajnje tačke i kroz kontrakt, ali ga ne menjaju i iz svojih modula referenciraju samo projekat `Identity.Contracts`.

## Problem koji rešava

Skoro svaka krajnja tačka sistema mora da zna ko je prijavljeni korisnik. Podatak o korisniku je pri tome osetljiv, jer uz njega idu lozinka i uloge. Kada bi svaki modul sam vodio evidenciju korisnika, isti osetljivi podaci bi se ponavljali na više mesta i svaki tim bi morao da rešava iste bezbednosne probleme.

Zato o korisničkim nalozima brine jedan centralni modul. On proverava identitet korisnika pri prijavi i izdaje potpisan token u kome se nalaze identifikator korisnika, adresa elektronske pošte i uloge. Ostali moduli nikada ne pristupaju korisničkim nalozima. Prijavljenog korisnika poznaju samo preko vrednosti `UserId` koju kontroler čita iz tokena i prosleđuje aplikacionom sloju kao običan parametar.

Posao oko tokena podeljen je na dva mesta. Modul Identity izdaje token, a projekat `Host.Api` konfiguriše proveru tokena za sve pristigle zahteve. Zahvaljujući toj podeli, funkcionalni moduli o tokenima ne znaju ništa. Njima je dovoljan atribut `[Authorize]` na kontroleru i vrednost `UserId` iz zahteva.

## Odstupanje od strukture modula

Funkcionalni moduli imaju pet projekata, po jedan za svaki sloj. Modul Identity ima jedan projekat.

Podela na pet projekata postoji da bi štitila domenska pravila i granice između timova. Logiku naloga, lozinki i uloga preuzima gotova biblioteka ASP.NET Core Identity, pa modul ima malo svojih domenskih pravila. Pravila sesije i zabrane naloga štite dva mala agregata, `Session` i `BanHistory`, a pravila povezivanja sa Google nalogom klase `GoogleIdentity` i `ApplicationUser`. Nema ni granice između timova, jer modul u celosti pripada platformskom timu i nijedan drugi modul ga ne referencira. Pet projekata bi u ovoj situaciji bila nepotrebna apstrakcija. Ovaj modul ujedno prikazuje snagu modular monolit arhitekture, koja dozvoljava da pratimo različite arhitekture na nivou pojedinačnih modula.

## Elementi projekta Identity

Projekat je podeljen na tri direktorijuma koji odgovaraju slojevima funkcionalnog modula.

### Api

Sadrži klase `IdentityController`, `GoogleSignInController`, `AccountController`, `SessionManagementController` i `AccountBanningController`. Klasa `IdentityController` ima dve krajnje tačke. Krajnja tačka `POST /api/identity/register` pravi novi nalog, dodeljuje mu ulogu `explorer`, šalje link za potvrdu adrese, počinje sesiju i vraća token. Krajnja tačka `POST /api/identity/login` proverava adresu elektronske pošte i lozinku, počinje sesiju i vraća token. Zabranjenom korisniku sa tačnom lozinkom vraća 403 i ne počinje sesiju. Odgovor je `ProblemDetails` sa poljima `reason` (uvek `Banned`), `banReason` (razlog koji je napisao administrator) i `bannedUntil` (rok, ili `null` kod trajne zabrane). Uz pogrešnu lozinku odgovor je isti kao za svaki drugi nalog, pa se zabrana ne otkriva. Obe krajnje tačke su javne, jer im pristupaju korisnici koji još nemaju token. Kontroler direktno koristi klasu `UserManager` iz biblioteke ASP.NET Core Identity, koja vrši ulogu aplikacionog servisa.

Klasa `GoogleSignInController` ima jednu krajnju tačku, `POST /api/identity/google-sign-in`, koja je takođe javna. Prima `credential`, potpisanu potvrdu koju Google daje klijentu, i pri uspehu odgovara isto kao prijava lozinkom. Potvrda se nikada ne loguje i ne vraća. Odbijanja su `ProblemDetails`:

| Status | Kada |
|---|---|
| 400 uz `reason` `EmailNotConfirmed` | naš nalog sa tom adresom postoji, ali mu adresa nije potvrđena |
| 400 bez polja `reason` | adresa nije potvrđena kod Google-a ili je ime za prikaz zauzeto |
| 401 | potvrda je neispravna, istekla ili izdata drugoj aplikaciji |
| 403 | nalog je zabranjen, isto kao pri prijavi lozinkom |
| 503 | Google-ovi ključevi nisu dostupni ili podešavanje `GoogleSignIn:ClientId` nije uneto |

Odgovor na početak sesije, sa kolačićem ili sa razlogom zabrane, pravi klasa `SessionStartAnswer`, koju koriste oba kontrolera.

Klasa `AccountController` vodi računa o potvrdi adrese i o lozinci, takođe pod `api/identity`:

| Krajnja tačka | Ko je poziva | Šta radi |
|---|---|---|
| `GET account` | prijavljen korisnik | vraća adresu i podatak da li je potvrđena |
| `POST confirm-email` | svako ko ima link | potvrđuje adresu |
| `POST resend-confirmation` | prijavljen korisnik | šalje nov link za potvrdu |
| `POST forgot-password` | svako | šalje link za novu lozinku ako nalog postoji; odgovor je uvek isti |
| `POST reset-password` | svako ko ima link | postavlja novu lozinku i prekida sve sesije korisnika |
| `POST change-password` | prijavljen korisnik | menja lozinku uz unos trenutne i prekida sve sesije korisnika |

Klasa `SessionManagementController` održava i završava sesiju, takođe pod `api/identity`. Ove krajnje tačke nemaju atribut `[Authorize]`, jer korisnika prepoznaju po kolačiću, pošto je JWT tada možda već istekao:

| Krajnja tačka | Šta radi |
|---|---|
| `POST refresh` | menja token za obnavljanje novim i vraća nov JWT, ili vraća 401 uz razlog |
| `POST logout` | prekida samo trenutnu sesiju i briše kolačić; odgovor je 204 i kada sesije nema |

Odbijeno obnavljanje vraća `ProblemDetails` sa poljem `reason`, po kome klijent bira poruku:

| `reason` | Značenje |
|---|---|
| `Expired` | token nije iskorišćen u roku od 7 dana |
| `TokenReused` | sesija je prekinuta jer se iskorišćen token ponovo pojavio |
| `PasswordChanged` | sesija je prekinuta zbog nove lozinke |
| `LoggedOut` | sesija je prekinuta odjavom |
| `Banned` | sesija je prekinuta zabranom naloga; razlog i rok se ovde ne otkrivaju, već tek pri prijavi |
| `SessionNotFound` | zahtev nema token ili takav token ne postoji |

Kolačić ističe kad i token, pa pregledač posle 7 dana ne šalje ništa. Zato korisnik koji se vrati posle isteka po pravilu dobija razlog `SessionNotFound`, a ne `Expired`.

Klasa `AccountBanningController` služi administratoru da vidi naloge i zabrani ih, pod `api/identity/accounts`. Sve krajnje tačke traže ulogu `administrator`:

| Krajnja tačka | Šta radi |
|---|---|
| `GET ?text=&page=1&pageSize=20` | vraća stranu naloga čije ime za prikaz sadrži tekst, a uz svaki da li je zabranjen i do kada |
| `GET {userId}` | vraća stanje naloga, da li je administrator i sve odluke, od najnovije |
| `POST {userId}/ban` | zabranjuje nalog; prima `duration` (`SevenDays`, `ThirtyDays` ili `Permanent`) i `reason` |
| `POST {userId}/lift-ban` | ukida važeću zabranu |

Klasa `RefreshTokenCookie` je jedino mesto koje čita i piše kolačić `explorer.refresh`. Kolačić je `HttpOnly`, pa mu skripte na stranici ne mogu pristupiti, i `SameSite=Strict`, pa ga pregledač ne šalje uz zahteve sa drugih sajtova. Šalje se samo na putanju `/api/identity`, a preko HTTPS-a ima i oznaku `Secure`. Token za obnavljanje se nikada ne vraća u telu odgovora.

Registracija ne obaveštava druge module o novom nalogu. Modul kome je potreban zapis o korisniku pravi ga sam kada mu prvi put zatreba; Payment, na primer, pravi novčanik pri prvoj uplati.

Sadrži i klasu koja definiše metodu `AddIdentityControllers` kojom `Host.Api` uključuje kontrolere ovog projekta, po istom obrascu kao kod funkcionalnih modula.

### Core

Sadrži klase koje opisuju korisnika i token. Klasa `ApplicationUser` predstavlja korisnika i nasleđuje gotovu klasu `IdentityUser`, bez dodatnih polja. Ona pravi nalog od Google identiteta, sa već potvrđenom adresom, i odlučuje da li nalog sme da se poveže sa Google nalogom: sme samo ako mu je adresa potvrđena. Klasa `GoogleIdentity` je vrednosni objekat sa stalnim Google identifikatorom i adresom, i ne može da nastane ako adresa nije potvrđena kod Google-a. Klasa `JwtSettings` sadrži podešavanja tokena koja se čitaju iz konfiguracije, poput ključa za potpisivanje i roka važenja. JWT važi 15 minuta. Klasa `JwtTokenFactory` od korisnika i njegovih uloga pravi potpisan token. Token nosi identifikator korisnika u polju `sub`, adresu elektronske pošte u polju `email` i po jedno polje za svaku ulogu.

Direktorijum `Sessions` sadrži agregat `Session`, jednu prijavu u jednom pregledaču. Sesija ima tokene za obnavljanje (`RefreshToken`), od kojih svaki važi 7 dana i pri korišćenju se zamenjuje novim. Metoda `Refresh` čuva pravila:

- Iskorišćen token koji stigne najviše 10 sekundi posle zamene dobija nov token kao i svaki drugi, jer dva taba mogu istovremeno da pošalju isti token.
- Iskorišćen token koji stigne kasnije prekida svoju sesiju, jer je možda ukraden. Ostale sesije korisnika ostaju.
- Prekinuta sesija se ne obnavlja.

Metoda vraća ishod umesto da baci izuzetak, jer prekid sesije mora da se sačuva i kada je zahtev odbijen. U bazi je samo heš tokena, koji računa klasa `RefreshTokenSecret`, pa se iz baze token ne može saznati.

Klasa `SessionManagementService` u direktorijumu `SessionManagement` koordinira četiri komande: početak sesije, obnavljanje, odjavu i prekid svih sesija korisnika. Početak sesije se poziva tek pošto je korisnik dokazao ko je, pa je to mesto na kome se proverava zabrana: zabranjen korisnik umesto sesije dobija razlog i rok. Zabrana se proverava i pri obnavljanju, jer sesija započeta u istom trenutku kada i zabrana njoj može da promakne; takva sesija se tada prekida. Pri svakom obnavljanju ponovo čita uloge, pa nov JWT nosi trenutne uloge.

Klasa `GoogleSignInService` u direktorijumu `GoogleSignIn` prijavljuje korisnika Google nalogom:

- Povezan nalog se pronalazi po Google identifikatoru, a ne po adresi, jer se adresa može promeniti.
- Ako veze nema, a nalog sa istom adresom postoji i adresa mu je potvrđena, nalog se povezuje. Nalog sa nepotvrđenom adresom se odbija, jer ga je možda napravio neko ko nije vlasnik adrese.
- Ako naloga nema, pravi se nov, sa ulogom `explorer`. Nalog, uloga i veza čuvaju se u jednoj transakciji, jer `UserManager` čuva sam.

Na kraju se sesija započinje kao i pri prijavi lozinkom, pa važe ista pravila i ista provera zabrane. Veza se čuva u postojećoj tabeli `AspNetUserLogins`, čiji ključ dozvoljava da jedan Google nalog bude povezan sa najviše jednim našim.

Potvrdu proverava port `IGoogleCredentialVerifier`: potpis, izdavača, rok i da li je izdata našoj aplikaciji. Implementacija `GoogleCredentialVerifier` u direktorijumu `Infrastructure` čita Google-ove javne ključeve kroz zajedničku podršku za spoljne servise, sa podešavanjima `ExternalServices:GoogleKeys`. Identifikator naše aplikacije kod Google-a je u podešavanju `GoogleSignIn:ClientId` i nije tajna. Za razvoj je u `appsettings.Development.json` zajednički identifikator celog tima, isti kao `googleClientId` na klijentu. Dok je prazan, aplikacija radi, a prijava Google nalogom odgovara sa 503. Krajnja tačka `/health` to ne prikazuje, jer servis koji ne traži ključ uvek smatra podešenim.

Direktorijum `BanHistories` sadrži agregat `BanHistory`, sve zabrane jednog korisnika. Svaka zabrana (`Ban`) pamti ko ju je izrekao, kada, na koliko dugo i zašto, a kada se ukine, i ko ju je ukinuo i kada. Agregat čuva pravila:

- Zabrana traje 7 dana, 30 dana ili trajno i mora imati razlog.
- Administrator ne može biti zabranjen, a zabranjen nalog ne može ponovo da se zabrani.
- Zabrana sa rokom prestaje sama. Zato se podatak da je nalog zabranjen nigde ne čuva, već ga metoda `ActiveBanAt` izvodi iz roka i ukidanja.

Klasa `AccountBanningService` u direktorijumu `AccountBanning` zabranjuje nalog i ukida zabranu. Zabrana i prekid svih sesija korisnika čuvaju se zajedno, jednim čuvanjem. Tek posle toga servis od modula Notifications traži da zatvori veze korisnika, pa zabrana važi i ako zatvaranje ne uspe. Već izdat JWT važi do svog isteka, najviše 15 minuta. Zbog zatvaranja veza Identity referencira projekat `Notifications.Contracts`. Klasa `AccountBanningQueries` čita spisak naloga i pojedinačan nalog.

Klasa `AccountEmails` piše poruke sa linkom i stavlja ih u zajednički red `EmailQueue`, iz koga se šalju u pozadini (vidi odeljak Email u `backend/AGENTS.md`). Link vodi na klijentsku aplikaciju, čija je adresa u podešavanju `AccountLinks:ClientUrl`, i nosi identifikator korisnika i token.

Token pravi i proverava biblioteka ASP.NET Core Identity, pa se nigde ne čuva. Link za potvrdu važi 24 sata. Link za novu lozinku važi 30 minuta, zbog čega postoji klasa `PasswordResetTokenProvider`, jer biblioteka inače ima jedan rok za sve tokene. Token sadrži bezbednosni pečat naloga (engl. *security stamp*). Kada se lozinka promeni ili adresa potvrdi, nalog dobija nov pečat, pa svi ranije poslati linkovi prestaju da važe. Zato svaki link važi za jednu upotrebu. Promena i reset lozinke prekidaju i sve sesije korisnika, u istoj transakciji u kojoj se čuva nova lozinka. JWT ne zavisi ni od pečata ni od sesije, pa već izdat JWT važi do svog isteka, ali se posle promene lozinke više ne može obnoviti.

Ovde je i interfejs `IDisplayNameCache`, port keša imena za prikaz, opisan uz kontrakt ispod.

Ovde su i DTO klase koje krajnje tačke primaju i vraćaju. Klase `RegisterDto` i `LoginDto` opisuju zahteve, a klasa `AccessTokenDto` odgovor sa JWT-om. Ostale klase pripadaju krajnjim tačkama klase `AccountController`.

### Infrastructure

Sadrži pristup bazi i uključivanje modula u aplikaciju. Klasa `IdentityModuleDbContext` nasleđuje gotov kontekst biblioteke ASP.NET Core Identity i smešta njegove tabele u šemu `identity`, po pravilu da svaki modul ima svoju šemu. U istoj šemi su i tabele sesija i zabrana, a njihovo mapiranje i repozitorijumi su u direktorijumima `Sessions` i `BanHistories`. Baza dozvoljava jedan `BanHistory` po korisniku, a kada dva administratora istovremeno odlučuju o istom nalogu, čuva se samo prva odluka, dok drugi administrator dobija 400. Direktorijum `Migrations` sadrži migracije te šeme. Migracija `ConfirmExistingAccounts` označava naloge nastale pre uvođenja potvrde kao potvrđene.

Metoda `AddIdentityModule` registruje sve delove modula i jedino je mesto koje `Host.Api` poziva pored metode `AddIdentityControllers`. Klasa `IdentityModuleInitializer` se izvršava pri pokretanju aplikacije. Ona primenjuje migracije i upisuje uloge `administrator` i `explorer` ako već ne postoje, pa aplikacija posle pokretanja uvek ima spremnu šemu i uloge.

## Projekat Identity.Contracts

Drugim modulima ponekad treba nešto o korisniku osim identifikatora, na primer ime koje se prikazuje uz zahtev za praćenje ili pretraga korisnika. Taj podatak poseduje Identity, pa ga nudi kroz kontrakt u projektu `Identity.Contracts`. Interfejs `IIdentityApi` nudi pretragu istraživača uz izostavljanje jednog korisnika, paginiranu pretragu svih korisnika, imena za prikaz za listu identifikatora, proveru da li korisnik postoji, proveru da li je korisnik istraživač i proveru da li je potvrdio adresu, koju Payment traži pre svake kupovine. Obe pretrage koriste ime za prikaz i vraćaju samo identifikatore, imena za prikaz i ukupan broj rezultata.

Korisničko ime je adresa elektronske pošte, pa je ime za prikaz njen deo pre znaka `@` (pravilo je na jednom mestu, u klasi `DisplayName`). Ime za prikaz je jedinstveno, bez obzira na velika i mala slova, jer drugi moduli korisnika vide samo po njemu. Proveru radi `UniqueDisplayNameValidator`, validator korisnika koji `UserManager` poziva pri svakom pravljenju i izmeni naloga, kao i proveru jedinstvene adrese, pa registracija sa već zauzetim imenom vraća 400. Puna adresa, lozinka i spisak uloga nikada ne napuštaju modul; kontrakt otkriva samo da li je korisnik istraživač i da li je potvrdio adresu. Interfejs implementira interna klasa `IdentityApi` u direktorijumu `Infrastructure`, a registruje ga metoda `AddIdentityModule`. Arhitekturni testovi i dalje zabranjuju svakom modulu da referencira projekat `Identity`, a proveravaju i da `Identity.Contracts` ne zavisi ni od čega.

Moduli koji uz svoj sadržaj prikazuju imena korisnika, na primer članove kluba ili rang-listu, traže imena za prikaz pri svakom prikazu. Zato `IdentityApi` u metodi `GetDisplayNamesAsync` imena čuva u kešu. Za svaki traženi identifikator prvo pita keš preko porta `IDisplayNameCache`, a za identifikatore kojih u kešu nema čita imena jednim upitom nad bazom i čuva ih u kešu. Odgovor je zato isti bez obzira na to koliko je imena već bilo u kešu. Identifikator za koji korisnik ne postoji se ne čuva, pa se pri sledećem zahtevu ponovo traži u bazi. Port implementira interna klasa `DisplayNameCache` u direktorijumu `Infrastructure`, nad zajedničkim kešom `NamedCache<Guid, string>` pod imenom `DisplayNames`, a registruje je metoda `AddIdentityModule`. Ime se čuva 10 minuta, a podešavanja su u odeljku `Caching:DisplayNames` datoteke `Host.Api/appsettings.json`. Kontrakt se zbog keša nije menjao, pa moduli koji ga koriste ne znaju da keš postoji.

Kešira se samo ime za prikaz. Pretrage korisnika se ne keširaju, jer rezultat zavisi od teksta pretrage i od stranice, a provere da li korisnik postoji, da li je istraživač i da li je potvrdio adresu se ne keširaju, jer na osnovu njih sistem odlučuje šta korisnik sme da uradi.

Izmena imena danas ne postoji, jer je ime za prikaz deo adrese pre znaka `@`. Funkcionalnost koja uvede izmenu imena ili adrese mora u trenutku izmene da obriše unos tog korisnika iz keša imena za prikaz, inače bi drugi moduli još do 10 minuta prikazivali staro ime.

## Projekat Identity.Tests

Projekat sadrži integracione testove koji šalju prave HTTP zahteve krajnjim tačkama registracije i prijave i proveravaju odgovore, uključujući sadržaj vraćenog tokena, kao i krajnjim tačkama za prijavu Google nalogom, potvrdu adrese, lozinku, sesije i zabranu naloga. Proveru Google potvrde u integracionim testovima zamenjuje `FakeGoogleCredentialVerifier`, pa testovi nikada ne pozivaju Google. Direktorijum `Unit` sadrži testove pravila sesije, zabrane i Google identiteta, testove ponavljanja slanja poruka i testove provere Google potvrde, koji svoje potvrde potpisuju lokalno napravljenim ključem. Ovo je jedini projekat koji te krajnje tačke testira, jer su jedino ovde one predmet testa. Testovi ostalih modula prijavljenog korisnika dobijaju direktno od test infrastrukture, bez prolaska kroz modul Identity.

Početni podaci o korisnicima nalaze se u projektu `Shared.Tests`, u folderu `Seeds`, jer ih koriste i testovi drugih modula. Imaju jednu posebnost. U funkcionalnim modulima početni podaci nastaju pozivom domenskih konstruktora. Korisnički nalog se u pravom radu pravi kroz klasu `UserManager`, koja usput računa heš lozinke i normalizovane kolone. Mehanizam za vraćanje baze na početno stanje upisuje redove direktno u bazu i taj korak zaobilazi, pa klasa `UserSeed` te vrednosti popunjava sama. Identifikator korisnika dolazi iz klase `WellKnownUsers`, tako da testovi svih modula govore o istim korisnicima. Početne sesije, zabrane, vezu sa Google nalogom i nalog administratora koristi samo ovaj projekat, pa su u njegovom direktorijumu `Integration/Seeds`. Sesije i zabrane nastaju pozivom konstruktora i domenskih metoda, kao u funkcionalnim modulima.
