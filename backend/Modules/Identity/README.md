# Modul Identity

Modul Identity je platformski modul zadužen za registraciju korisnika, prijavu i izdavanje JWT-a (JSON Web Token). Sastoji se od tri projekta. Projekat `Identity` sadrži sam modul, projekat `Identity.Contracts` njegov kontrakt prema drugim modulima, a projekat `Identity.Tests` njegove integracione testove. Studenti ovaj modul koriste kroz njegove krajnje tačke i kroz kontrakt, ali ga ne menjaju i iz svojih modula referenciraju samo projekat `Identity.Contracts`.

## Problem koji rešava

Skoro svaka krajnja tačka sistema mora da zna ko je prijavljeni korisnik. Podatak o korisniku je pri tome osetljiv, jer uz njega idu lozinka i uloge. Kada bi svaki modul sam vodio evidenciju korisnika, isti osetljivi podaci bi se ponavljali na više mesta i svaki tim bi morao da rešava iste bezbednosne probleme.

Zato o korisničkim nalozima brine jedan centralni modul. On proverava identitet korisnika pri prijavi i izdaje potpisan token u kome se nalaze identifikator korisnika, adresa elektronske pošte i uloge. Ostali moduli nikada ne pristupaju korisničkim nalozima. Prijavljenog korisnika poznaju samo preko vrednosti `UserId` koju kontroler čita iz tokena i prosleđuje aplikacionom sloju kao običan parametar.

Posao oko tokena podeljen je na dva mesta. Modul Identity izdaje token, a projekat `Host.Api` konfiguriše proveru tokena za sve pristigle zahteve. Zahvaljujući toj podeli, funkcionalni moduli o tokenima ne znaju ništa. Njima je dovoljan atribut `[Authorize]` na kontroleru i vrednost `UserId` iz zahteva.

## Odstupanje od strukture modula

Funkcionalni moduli imaju pet projekata, po jedan za svaki sloj. Modul Identity ima jedan projekat.

Podela na pet projekata postoji da bi štitila domenska pravila i granice između timova. Modul Identity nema domenska pravila koja bi štitio, jer čitavu logiku naloga, lozinki i uloga preuzima gotova biblioteka ASP.NET Core Identity. Nema ni granice između timova, jer modul u celosti pripada platformskom timu i nijedan drugi modul ga ne referencira. Pet projekata bi u ovoj situaciji bila nepotrebna apstrakcija. Ovaj modul ujedno prikazuje snagu modular monolit arhitekture, koja dozvoljava da pratimo različite arhitekture na nivou pojedinačnih modula.

## Elementi projekta Identity

Projekat je podeljen na tri direktorijuma koji odgovaraju slojevima funkcionalnog modula.

### Api

Sadrži klase `IdentityController` i `AccountController`. Klasa `IdentityController` ima dve krajnje tačke. Krajnja tačka `POST /api/identity/register` pravi novi nalog, dodeljuje mu ulogu `explorer`, šalje link za potvrdu adrese i vraća token. Krajnja tačka `POST /api/identity/login` proverava adresu elektronske pošte i lozinku i vraća token. Obe krajnje tačke su javne, jer im pristupaju korisnici koji još nemaju token. Kontroler direktno koristi klasu `UserManager` iz biblioteke ASP.NET Core Identity, koja vrši ulogu aplikacionog servisa.

Klasa `AccountController` vodi računa o potvrdi adrese i o lozinci, takođe pod `api/identity`:

| Krajnja tačka | Ko je poziva | Šta radi |
|---|---|---|
| `GET account` | prijavljen korisnik | vraća adresu i podatak da li je potvrđena |
| `POST confirm-email` | svako ko ima link | potvrđuje adresu |
| `POST resend-confirmation` | prijavljen korisnik | šalje nov link za potvrdu |
| `POST forgot-password` | svako | šalje link za novu lozinku ako nalog postoji; odgovor je uvek isti |
| `POST reset-password` | svako ko ima link | postavlja novu lozinku |
| `POST change-password` | prijavljen korisnik | menja lozinku uz unos trenutne |

Registracija ne obaveštava druge module o novom nalogu. Modul kome je potreban zapis o korisniku pravi ga sam kada mu prvi put zatreba; Payment, na primer, pravi novčanik pri prvoj uplati.

Sadrži i klasu koja definiše metodu `AddIdentityControllers` kojom `Host.Api` uključuje kontrolere ovog projekta, po istom obrascu kao kod funkcionalnih modula.

### Core

Sadrži klase koje opisuju korisnika i token. Klasa `ApplicationUser` predstavlja korisnika i nasleđuje gotovu klasu `IdentityUser`, bez dodatnih polja. Klasa `JwtSettings` sadrži podešavanja tokena koja se čitaju iz konfiguracije, poput ključa za potpisivanje i roka važenja. Klasa `JwtTokenFactory` od korisnika i njegovih uloga pravi potpisan token. Token nosi identifikator korisnika u polju `sub`, adresu elektronske pošte u polju `email` i po jedno polje za svaku ulogu.

Klasa `AccountEmails` piše poruke sa linkom i stavlja ih u zajednički red `EmailQueue`, iz koga se šalju u pozadini (vidi odeljak Email u `backend/AGENTS.md`). Link vodi na klijentsku aplikaciju, čija je adresa u podešavanju `AccountLinks:ClientUrl`, i nosi identifikator korisnika i token.

Token pravi i proverava biblioteka ASP.NET Core Identity, pa se nigde ne čuva. Link za potvrdu važi 24 sata. Link za novu lozinku važi 30 minuta, zbog čega postoji klasa `PasswordResetTokenProvider`, jer biblioteka inače ima jedan rok za sve tokene. Token sadrži bezbednosni pečat naloga (engl. *security stamp*). Kada se lozinka promeni ili adresa potvrdi, nalog dobija nov pečat, pa svi ranije poslati linkovi prestaju da važe. Zato svaki link važi za jednu upotrebu. JWT ne zavisi od pečata, pa već izdat token za prijavu važi do svog isteka i posle promene lozinke.

Ovde je i interfejs `IDisplayNameCache`, port keša imena za prikaz, opisan uz kontrakt ispod.

Ovde su i DTO klase koje krajnje tačke primaju i vraćaju. Klase `RegisterDto` i `LoginDto` opisuju zahteve, a klasa `AccessTokenDto` odgovor sa tokenom. Ostale klase pripadaju krajnjim tačkama klase `AccountController`.

### Infrastructure

Sadrži pristup bazi i uključivanje modula u aplikaciju. Klasa `IdentityModuleDbContext` nasleđuje gotov kontekst biblioteke ASP.NET Core Identity i smešta njegove tabele u šemu `identity`, po pravilu da svaki modul ima svoju šemu. Direktorijum `Migrations` sadrži migracije te šeme. Migracija `ConfirmExistingAccounts` označava naloge nastale pre uvođenja potvrde kao potvrđene.

Metoda `AddIdentityModule` registruje sve delove modula i jedino je mesto koje `Host.Api` poziva pored metode `AddIdentityControllers`. Klasa `IdentityModuleInitializer` se izvršava pri pokretanju aplikacije. Ona primenjuje migracije i upisuje uloge `administrator` i `explorer` ako već ne postoje, pa aplikacija posle pokretanja uvek ima spremnu šemu i uloge.

## Projekat Identity.Contracts

Drugim modulima ponekad treba nešto o korisniku osim identifikatora, na primer ime koje se prikazuje uz zahtev za praćenje ili pretraga korisnika. Taj podatak poseduje Identity, pa ga nudi kroz kontrakt u projektu `Identity.Contracts`. Interfejs `IIdentityApi` nudi pretragu istraživača uz izostavljanje jednog korisnika, paginiranu pretragu svih korisnika, imena za prikaz za listu identifikatora, proveru da li korisnik postoji, proveru da li je korisnik istraživač i proveru da li je potvrdio adresu, koju Payment traži pre svake kupovine. Obe pretrage koriste ime za prikaz i vraćaju samo identifikatore, imena za prikaz i ukupan broj rezultata.

Korisničko ime je adresa elektronske pošte, pa je ime za prikaz njen deo pre znaka `@` (pravilo je na jednom mestu, u klasi `DisplayName`). Ime za prikaz je jedinstveno, bez obzira na velika i mala slova, jer drugi moduli korisnika vide samo po njemu. Proveru radi `UniqueDisplayNameValidator`, validator korisnika koji `UserManager` poziva pri svakom pravljenju i izmeni naloga, kao i proveru jedinstvene adrese, pa registracija sa već zauzetim imenom vraća 400. Puna adresa, lozinka i spisak uloga nikada ne napuštaju modul; kontrakt otkriva samo da li je korisnik istraživač i da li je potvrdio adresu. Interfejs implementira interna klasa `IdentityApi` u direktorijumu `Infrastructure`, a registruje ga metoda `AddIdentityModule`. Arhitekturni testovi i dalje zabranjuju svakom modulu da referencira projekat `Identity`, a proveravaju i da `Identity.Contracts` ne zavisi ni od čega.

Moduli koji uz svoj sadržaj prikazuju imena korisnika, na primer članove kluba ili rang-listu, traže imena za prikaz pri svakom prikazu. Zato `IdentityApi` u metodi `GetDisplayNamesAsync` imena čuva u kešu. Za svaki traženi identifikator prvo pita keš preko porta `IDisplayNameCache`, a za identifikatore kojih u kešu nema čita imena jednim upitom nad bazom i čuva ih u kešu. Odgovor je zato isti bez obzira na to koliko je imena već bilo u kešu. Identifikator za koji korisnik ne postoji se ne čuva, pa se pri sledećem zahtevu ponovo traži u bazi. Port implementira interna klasa `DisplayNameCache` u direktorijumu `Infrastructure`, nad zajedničkim kešom `NamedCache<Guid, string>` pod imenom `DisplayNames`, a registruje je metoda `AddIdentityModule`. Ime se čuva 10 minuta, a podešavanja su u odeljku `Caching:DisplayNames` datoteke `Host.Api/appsettings.json`. Kontrakt se zbog keša nije menjao, pa moduli koji ga koriste ne znaju da keš postoji.

Kešira se samo ime za prikaz. Pretrage korisnika se ne keširaju, jer rezultat zavisi od teksta pretrage i od stranice, a provere da li korisnik postoji, da li je istraživač i da li je potvrdio adresu se ne keširaju, jer na osnovu njih sistem odlučuje šta korisnik sme da uradi.

Izmena imena danas ne postoji, jer je ime za prikaz deo adrese pre znaka `@`. Funkcionalnost koja uvede izmenu imena ili adrese mora u trenutku izmene da obriše unos tog korisnika iz keša imena za prikaz, inače bi drugi moduli još do 10 minuta prikazivali staro ime.

## Projekat Identity.Tests

Projekat sadrži integracione testove koji šalju prave HTTP zahteve krajnjim tačkama registracije i prijave i proveravaju odgovore, uključujući sadržaj vraćenog tokena, kao i krajnjim tačkama za potvrdu adrese i lozinku. Direktorijum `Unit` sadrži testove ponavljanja slanja poruka. Ovo je jedini projekat koji te krajnje tačke testira, jer su jedino ovde one predmet testa. Testovi ostalih modula prijavljenog korisnika dobijaju direktno od test infrastrukture, bez prolaska kroz modul Identity.

Početni podaci o korisnicima nalaze se u projektu `Shared.Tests`, u folderu `Seeds`, jer ih koriste i testovi drugih modula. Imaju jednu posebnost. U funkcionalnim modulima početni podaci nastaju pozivom domenskih konstruktora. Korisnički nalog se u pravom radu pravi kroz klasu `UserManager`, koja usput računa heš lozinke i normalizovane kolone. Mehanizam za vraćanje baze na početno stanje upisuje redove direktno u bazu i taj korak zaobilazi, pa klasa `UserSeed` te vrednosti popunjava sama. Identifikator korisnika dolazi iz klase `WellKnownUsers`, tako da testovi svih modula govore o istim korisnicima.
