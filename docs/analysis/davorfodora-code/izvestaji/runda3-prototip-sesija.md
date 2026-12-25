# Runda 3: provera prototipa za isteklu sesiju

Predmet: `prototip/1-istekla-sesija.patch` i kopija `kopija/frontend`. Metod: samo čitanje koda, ništa nije pokretano. Da tekst preživi, da je pogrešna lozinka objašnjena i da drugo čuvanje uspe izmerio je koordinator uživo. Putanje su u odnosu na `kopija/frontend/`; `app/` = `src/app/`.

**Zaključak:** osnovna zamisao je dobra i rešava glavni slučaj, formu koja se čuva na stranici koja je već učitana. Nije spremna kao celina. Tri stvari treba popraviti pre nego što se predstavi kao rešenje: stranica koja je sama dobila 401 ne oporavlja se, traka ne radi dok je otvoren modalni dijalog, i obaveštenja se ne pokreću posle prijave u traci.

## Nedostaci

### P1. Stranica koja je dobila 401 ostaje na kartici „Log in” i posle prijave u traci (3)
- **Dokaz:** `app/core/auth/session-expired/session-expired.ts:35-37` posle prijave osvežava samo zaglavlje. Resursi stranice ne zavise od tokena, pa ih ništa ne pokreće. Kartice za 401 postoje u 54 šablona.
- **Dva puta do toga:**
  1. Prvo učitavanje sa isteklim tokenom, npr. ujutru se otvori sačuvan link.
  2. Komanda koja posle greške ponovo čita svoje podatke. Korpa posle neuspele kupovine učita korpu, dobije 401 i zameni sadržaj karticom (`app/modules/payment/shopping-cart/cart-page/cart-page.ts:364-368`). Isto radi kviz posle odgovora (`app/modules/games/quiz-playing/play-quiz/play-quiz.ts:159`).
- **Posledica:** korisnik se prijavi, traka nestane, a stranica i dalje traži prijavu. Same se oporavljaju stranice sa tajmerom, npr. čet. Dugme „Log in” na kartici radi, ali traži lozinku drugi put.
- **Aktivna tura se oporavlja:** u verziji u kopiji pregledanoj na kraju ove runde tajmer posle 401 ponovo čita turu na 10 s (`active-tour.ts:237-241`; ne ponavlja samo 403 i 404). Datoteka se menjala tokom provere, pa ovo važi za to stanje.
- **Najmanja ispravka:** na jednom mestu, u `auth-interceptor.ts`: GET odbijen zbog isteklog tokena sačeka novu prijavu i ponovi se jednom sa novim tokenom. Stranica do tada zadržava staro stanje ili „Loading…”, pa nijedan od 54 šablona ne treba dirati. Čekanje mora da se prekine greškom pri odjavi. Komande se ne ponavljaju same; njih ponavlja korisnik. **Ovo nije isprobano** i uvodi više RxJS-a u `core/`, pa o tome odlučuje platforma.
- **Šta ne raditi:** ne osvežavati celu stranicu posle prijave, jer bi to obrisalo upravo tekst koji se čuva.

### P2. Traka ne radi dok je otvoren modalni dijalog (3, samo administrator)
- **Dokaz:** `app/modules/payment/own-wallet/payment-home/payment-home.ts:155` otvara uplatu sa `showModal()`. Sve van dijaloga je tada neaktivno, pa i traka, i stoji ispod zatamnjenja, bez obzira na `z-index: 30`.
- **Scenario:** administrator unese iznos i potvrdi posle isteka sesije. Dijalog kaže „Log in again and repeat this; what you typed is still here”, a polje za lozinku ne može da se klikne.
- **Posledica:** mora sam da shvati da treba zatvoriti dijalog. Iznos se pri ponovnom otvaranju briše (`openDeposit` prazni formu), pa rečenica nije tačna.
- **Najmanja ispravka:** pri 401 zatvoriti dijalog, a poruku pokazati na stranici. To je izmena tima Payment.

### P3. Prijava u traci ne pokreće obaveštenja (2)
- **Dokaz:** `app/core/auth/login/login.ts:42-43` zove `reload()` i `connect()`; `session-expired.ts:35-37` ne zove nijedno.
- **Scenario:** aplikacija se otvori sa isteklim tokenom. Broj obaveštenja postane 0, a SignalR veza ne uspe. Posle prijave u traci zvonce i dalje pokazuje 0 i ništa ne stiže uživo do osvežavanja.
- **Najmanja ispravka:** isti par poziva u traku, i u `app/core/notifications/unread-notifications.ts:64` u `catch` vratiti `connection` na `null`. Bez drugog dela `connect()` odmah izlazi (`:44`).
- Veza koja je otvorena pre isteka po svoj prilici nastavlja da radi, jer se token proverava pri povezivanju. Nije provereno.

### P4. Fokus i tastatura (2)
- Fokus se ne pomera na traku, što je ispravno jer korisnik možda kuca. Ali traka je poslednja u dokumentu (`app/app.html:41`), pa se do nje tastaturom prolazi cela stranica i podnožje.
- Posle prijave polje sa fokusom nestaje, pa se fokus gubi i korisnik ne zna gde je stao. Uspeh se ne objavljuje čitaču ekrana.
- Prazna lozinka: `session-expired.ts:28` samo izađe, a šablon ne prikazuje poruku „Password is required.”
- **Najmanja ispravka:** ispisati grešku polja; po uspehu javiti „You are logged in again. Repeat your last action.” u `role="status"` koji ostaje na strani. Traku staviti odmah iza zaglavlja u `app.html`; pošto je `position: fixed`, izgled se ne menja.

### P5. Traka prekriva sadržaj i ne može da se skloni (2; veličinu treba videti na ekranu)
- **Dokaz:** `app/core/auth/session-expired/session-expired.scss:1-10` je `position: fixed`, a strana ne dobija dodatni prostor na dnu. Projekat isto pitanje kod trake za kolačiće rešava sa `position: sticky`, uz objašnjenje da tako nikad ne prekriva kraj strane (`app/app.scss`, `.consent-bar`).
- **Scenario:** na telefonu prekriva dugme za čuvanje i poruku o grešci, a uz otvorenu tastaturu skoro ceo ekran. Ako je vidljiva i traka za kolačiće, prekriva i nju.
- Traka se javlja i na javnoj početnoj strani, jer zaglavlje čita novčanik. Izlaz postoji, „Log out” u zaglavlju, ali ga traka ne pominje.
- **Najmanja ispravka:** `position: sticky` po uzoru na kolačiće, i dugme „Log out” u traci za onoga ko ne želi da se prijavi.

### P6. Dve kartice (2)
- **Dokaz:** `app/core/auth/auth.ts` i dalje čita `localStorage` samo pri pokretanju.
- **Isti korisnik:** posle prijave u kartici B, kartica A i dalje traži lozinku. Samo dosadno; unos je sačuvan.
- **Drugi korisnik:** ako je u B prijavljen Marko, a Ana se u A prijavi kroz traku, u `localStorage` ostaje Anin token. B radi kao Marko dok se ne osveži, a onda postaje Ana. Ovo je postojalo i ranije, ali ga traka čini verovatnijim.
- **Najmanja ispravka:** slušati događaj `storage`: ako je novi token istog korisnika, preuzeti ga i ugasiti traku; ako je tuđ, ne dirati otvorenu stranu.

### P7. Traka pamti stanje između prikaza (2)
- **Dokaz:** `<app-session-expired />` je stalno u `app.html:41`, a `@if` je unutar njega. Forma i `error` zato žive koliko i aplikacija.
- **Scenario:** Ana otkuca lozinku u traku, pa ipak klikne „Log out”. Kad Bojanu na istom računaru istekne sesija, polje je već popunjeno Aninom lozinkom, skrivenom tačkicama. Isto ostaje i stara poruka o grešci.
- **Najmanja ispravka:** premestiti `@if (auth.sessionExpired())` u `app.html`, oko komponente. Tada svaki put nastaje nova forma.

### P8. Poklon kartica i dalje ne kaže da je sesija istekla (1)
- **Dokaz:** `app/modules/payment/gift-card-purchasing/gift-cards/gift-cards.ts:232-244` za 401 vraća „Could not buy the gift card. Try again.” Isto i `app/core/map/map.ts:142`. Traka se ipak pojavi, pa je šteta mala.
- **Najmanja ispravka:** `return serverMessage(failure, UNEXPECTED_ERROR);` (tim Payment).

### P9. Tekst obećava i kad nema šta (1)
- „What you typed on this page is still here” piše i na početnoj strani, a poruka u formi ostaje vidljiva i posle uspešne prijave, dok se radnja ne ponovi.
- **Najmanja ispravka:** „Log in as … to continue. This page stays open.”

### P10. Na strani `/login` stoje dve forme (1)
- Traka se vidi i tamo, jer njen uslov ne gleda adresu. Prijava kroz traku ostavlja korisnika na `/login`.
- **Najmanja ispravka:** u konstruktoru `Login` i `Register` ugasiti `sessionExpired`.

### P11. Upravljači lozinki (1; verovatno)
- Forma nema polje za korisničko ime, pa pregledač može da ponudi pogrešan nalog. Ispravka: skriveno polje sa `autocomplete="username"` i adresom korisnika.

## Provereno, bez nedostatka
- **Kasni odgovor na stari token** ne vraća traku, jer se poredi token (`auth-interceptor.ts:18`).
- **Pogrešna lozinka** nije pomešana sa istekom: `/api/identity/` je izuzet, a server šalje „Invalid email or password.”
- **Tihi prikaz kao gost:** svi kontroleri osim prijave imaju `[Authorize]`, pa istekao token daje 401, a ne podatke za gosta.
- **Povratak posle prijave drugog korisnika:** odjava prvo vodi na `/`, pa sledeći korisnik ne nasleđuje adresu. Ako se na `/login` ode bez odjave i prijavi drugi nalog, može stići na stranu koju ne sme da otvori i videti karticu za 403, sa linkom dalje. Prihvatljivo.
- **Tasteri 1 do 4 u kvizu** ne reaguju dok se kuca lozinka, jer kviz preskače polja za unos.
- **Mapa** ne prekriva traku: ima `isolation: isolate`.

## Pravila iz `frontend/AGENTS.md`
| Deo | Ocena |
|---|---|
| `tap` iz RxJS u presretaču | u redu: `core/`, isto već radi `status-interceptor.ts`; zabrana važi za studentski kod |
| Signal Forms, `@if`, `inject()`, `signal()` | u redu, unutar podskupa |
| `currentNavigation()` u konstruktoru prijave i registracije | **izvan pravila**: `Router` je dozvoljen samo za navigaciju posle komande, uz navedene izuzetke. Treba odluka platforme i dopuna `AGENTS.md` |
| Izmene u `core/`, `shared/util`, `app.html` | vlasnik je platforma |
| `quiz-playing.ts`, `gift-cards.ts`, `payment-home.ts` | vlasnici su Games i Payment; ne menjati bez njih |

Povratak na prethodnu stranu zato treba predložiti odvojeno od trake. Traka radi i bez njega.

## Šta F1 i dalje ostavlja otvoreno
Prototip čuva unos samo dok stranica ostaje otvorena. Van ture se on i dalje gubi:
- klikom na bilo koji link, uključujući „Log in” na kartici i logo;
- dugmetom „Back”, osvežavanjem i zatvaranjem kartice;
- klikom na „Log out” iz trake (P5), ako se to doda.

Za osvežavanje i zatvaranje dovoljan je `beforeunload` u `host`, što je već u upotrebi. Za odlazak unutar aplikacije treba `canDeactivate`, što je odluka platforme. F1 zato ostaje težine 4 i ne treba ga prikazati kao rešen.

## Nije provereno
Ništa ovde nije viđeno na ekranu. Najvredniji pokušaji uživo: P1 (otvoriti korpu sa isteklom sesijom, prijaviti se u traci), P2 (uplata sa isteklom sesijom) i P5 na širini 375 px.
