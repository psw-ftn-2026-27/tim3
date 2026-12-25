# Runda 7: poslednja unakrsna provera (N2, N4, N7, N16, S1, S2, S5, S15, E1–E3)

Provera je rađena čitanjem koda u pravom repozitorijumu, ne u kopiji sa prototipom. Ništa nije pokretano. Gde piše „uživo“, to je ranije merenje koordinatora (`merenja-uzivo.md`). `F/` = `frontend/src/app/`, `B/` = `backend/Modules/`.

## Zaključak

- Nijedan nalaz nije u celini oboren.
- **S1 pada sa 3 na 2.** Jedna njegova posledica je oborena: prolazak pored stanice se ni inače ne beleži sam, jer se pozicija postavlja klikom na mapu.
- **N4 i S5 su isti problem** i treba da budu jedan nalaz. **N7 je isti problem kao F2.**
- Dve predložene izmene traže dopunu: N7 (redosled provere) i N16 (`/map` je primer u README-u).

## Presude

| Nalaz | Presuda | Težina | Odlučujući dokaz |
|---|---|---|---|
| N2 | stoji | 3 → 3 | `F/core/auth/login/login.ts:39` |
| N4 | stoji, spojiti sa S5 | 3 → 3 (uslovno) | `F/modules/exploration/tour-browsing/tour-list/tour-list.ts:28,84-94` |
| N7 | stoji uz ispravku izmene, spojiti sa F2 | 3 → 3 | `F/shared/util/server-message.ts:4-12` |
| N16 | stoji uz ispravku | 1 → 1 | `F/core/app.routes.ts:17-18` |
| S1 | stoji uz ispravku | 3 → 2 | `F/modules/exploration/tour-executing/active-tour/active-tour.ts:205,219` |
| S2 | stoji | 3 → 3 | `F/shared/map/location-map/location-map.ts:299` |
| S5 | stoji, spojiti sa N4 | 3 → 3 (uslovno) | `F/modules/games/games-home/games-home.html:105` |
| S15 | stoji | 1 → 1 | `F/core/header/status-interceptor.ts:10` |
| E1 | stoji | 2 → 2 | `F/modules/exploration/tour-browsing/tour-preview/tour-preview.html:181-185` |
| E2 | stoji | 2 → 2 | `B/Exploration/Exploration.Domain/Tours/Tour.cs:72-75` |
| E3 | stoji | 1 → 1 | `F/modules/exploration/tour-authoring/create-tour/create-tour.ts:506-508` |

## Obrazloženja

### N2. Prijava vodi na početnu: stoji, 3
- **Pokušaj obaranja:** `navigate(['/'])` dodaje stavku u istoriju, pa bi dva klika na Back trebalo da vrate na turu. To je zaobilaznica, ali korisniku je niko ne kaže. Potvrđeno i uživo (U1).
- **Izmena:** izvodljiva. Ruter upisuje `lastSuccessfulNavigation` tek na kraju navigacije (`_router-chunk.mjs:3995`), pa bi konstruktor stranice `Login` trebalo da pročita prethodnu adresu. Ovo je zaključeno čitanjem i treba ga pokrenuti. Kad se `/login` otvori direktno, prethodne adrese nema i ostaje `/`.

### N4 i S5. Spiskovi staju na 20: stoje, 3, jedan nalaz
- **Pokušaj obaranja:** tražen je bilo kakav trag da spisak nije ceo. U spisku tura, kvizovima, društvenim izazovima, četu, obaveštenjima i blogovima o turi `totalCount` se ne koristi. Jedini pogodak je za izazove mesta, koji imaju strane (`games-home.ts:178`).
- **Dodatni dokaz:** `games-home.html:105` piše „X of Y completed“, a Y je broj učitanih kvizova, najviše 20. Sa 30 kvizova ukupan broj je netačan.
- **Ograda:** težina 3 važi tek kada postoji više od 20 stavki.
- **Izmena:** `pageSize=100` radi, jer server dozvoljava do 100 (`B/Exploration/Exploration.Application/TourBrowsing/TourBrowsingQueries.cs:23,54`). Pretraga po tekstu već postoji kod povezivanja bloga sa turom (`F/modules/social/blog-authoring/create-blog/create-blog.ts:65`), pa trajno rešenje ima uzor.

### N7. Istek sesije usred forme: stoji, 3, isto što i F2
- **Pokušaj obaranja:** korisnik bi mogao da se prijavi u drugoj kartici i vrati se. To ne pomaže: token se iz `localStorage` čita samo pri učitavanju (`F/core/auth/auth.ts:40`), pa otvorena forma i dalje šalje stari.
- **Ispravka izmene:** grana za 401 mora doći **posle** provere `title`. Pogrešna lozinka je takođe 401, sa naslovom „Invalid email or password.“ (`B/Identity/Identity/Api/IdentityController.cs:49`). Obrnut redosled bi na prijavi pisao da je sesija istekla.
- **Težina:** 3 je za samu poruku. Gubitak teksta je u F2 i ne treba ga brojati dva puta.

### N16. `/images` i `/map`: stoji uz ispravku, 1
- Nijedan link u šablonima ne vodi na njih.
- **Ispravka:** `/map` nije zaboravljena stranica. `F/shared/map/README.md:3,89,131,135,158,187,231` je navodi kao primer upotrebe mape. Ako se ukloni iz ruta, menja se i README. Za `/images` takav pomen nije nađen u `frontend/src`, `frontend/AGENTS.md` i `frontend/README.md`.

### S1. Aktivna tura posle jedne greške: stoji uz ispravku, 3 → 2
- **Stoji:** `check()` izlazi kad nema vrednosti (`:205`), a neuspeo `reload()` (`:219`) vrednost briše. Uživo: 36 s posle oporavka nijedan zahtev (U2).
- **Oboreno:** tvrdnja da se „stanice pored kojih prođe ne beleže“ zbog greške. Aplikacija ne prati telefon; pozicija se menja samo klikom na mapu (`active-tour.html:116-124`, `F/shared/map/README.md:135`). Dok stoji kartica greške, na toj stranici nema mape, pa nema ni nove pozicije koja bi se izgubila.
- **Zašto 2:** poruka je vidljiva, „Try again“ postoji, a sačuvan napredak ostaje na serveru. Ostaje prekid glavnog toka posle svakog kratkog gubitka veze. Ako se uvede pozicija sa telefona, težina se vraća na 3.

### S2. Mapa se vraća na početni kadar: stoji, 3
- **Pokušaj obaranja:** `keepsView` postoji baš da sačuva pogled, ali poredi niz po referenci (`location-map.ts:299`). `active-tour.ts:88` pravi nov niz posle svakog čitanja, pa sledi `frame()` (`:201-203`).
- Ruta se traži ponovo iako je adresa ista, jer `httpResource` svaki put napravi nov `HttpRequest` (`http.mjs:410`).
- Mapa je na ovoj stranici i jedini način da se pozicija postavi, pa pomeranje kadra ometa i tu radnju.
- **Nije viđeno na ekranu.** Težina 3 zavisi od te provere.

### S15. Sitna zastarela stanja: stoji, 1
- XP se osvežava samo posle uspešne Payment komande i pri promeni stranice (`F/app.html:5`); drugih poziva `status.reload()` nema.
- „You reached …“ nestaje pri sledećoj proveri, jer `:210` izjednači poznati broj sa trenutnim.
- Čuvanje pozicije nema nikakav znak da traje (`active-tour.ts:156-164`, `F/modules/games/location-challenge-solving/location-challenge-hunt/location-challenge-hunt.ts:110-118`).

### E1. Tura bez vidljive tačke: stoji, 2
- **Pokušaj obaranja:** uz kvačicu piše „Visitors see this stop before they buy the tour.“ (`create-tour.html:299`). To objašnjava kvačicu, ali ne kaže šta biva kad nijedna nije označena.
- Savet autoru zaista ne gleda status ture (`tour-preview.html:181`), a server menja tačke samo u nacrtu (`Tour.cs:82-85`). Savet posle objave je neizvodljiv.

### E2. Vreme prevoza se zaključava: stoji, 2
- **Pokušaj obaranja:** pretražena su sva upozorenja u `create-tour.html`. Dva postoje (`:91`, `:194-196`) i oba stoje u delu sa osnovnim podacima. Kod vremena (`:349`) nema ništa.
- Domen nema ni izmenu ni brisanje vremena; dodavanje drugog za isti prevoz se odbija.
- Pogrešno malo vreme turu stavlja na vrh sortiranja „Shortest“ (`tour-list.ts:97-98,124-125`).

### E3. Objava bez potvrde: stoji, 1
- `tour-preview.html:60-66` ima napomenu samo za nacrt i arhiviranu turu.
- **Ublaženje:** izostanak napomene „This tour is a draft“ i dugme „Manage tour“ posredno kažu da je uspelo. Zato ostaje 1.

## Šta nije provereno

- Ništa nije pokretano; S2 i izmena za N2 traže proveru u pregledaču.
- Nije poznato koliko tura i kvizova ima u stvarnim podacima, od čega zavisi težina N4/S5.
