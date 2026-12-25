# Runda 2: unakrsna provera sekcije 4 (pristupačnost)

Proveren je `agent-4-pristupacnost.md` (P1-P14) i `contrast.mjs`. Skripta je pokrenuta, a parovi boja upoređeni sa stilovima. Aplikacija i čitač ekrana nisu pokretani. `F/` = `frontend/src/app/`.

## Zaključak

Nijedan nalaz nije oboren u celini. Šest važi bez izmene nalaza, osam uz ispravku. Kod osam nalaza predloženu popravku treba doraditi, a najvažnije su četiri:

- **P1:** popravka na aktivnoj turi radi tek kada se reši K1, jer se mapa na 10 s sama vraća na početni prikaz.
- **P3:** `focusElement` pozvan odmah posle odgovora ne bi našao dugme „Next“, jer ono tada još ne postoji.
- **P8:** `role="log"` prisutan pre učitavanja može da pročita svih 20 starih poruka.
- **P10:** predloženi gradijent ne pomaže na širinama između telefona i velikog ekrana.

## Presude

| ID | Presuda | Težina | Odlučujući dokaz | Da li popravka radi |
|---|---|---|---|---|
| P1 | važi | 4 | `F/shared/map/location-map/location-map.ts:281` | da, uz dve dopune |
| P2 | važi uz ispravku | 3 | `frontend/src/styles/_base.scss:105` | da |
| P3 | važi | 3 | `F/modules/games/quiz-playing/play-quiz/play-quiz.ts:164` | delimično |
| P4 | važi | 3 | `F/app.html:3` | da, uz dopunu |
| P5 | važi | 3 | `F/core/auth/login/login.html:10-13` | da, uz dopunu |
| P6 | važi | 3 | `F/core/auth/login/login.html:29` | da |
| P7 | važi uz ispravku | 2 | `F/modules/social/club-chronicle/chronicle-timeline/chronicle-timeline.ts:150` | da, uz dopunu |
| P8 | važi | 2 | `F/core/chat/message-list/message-list.html:1` | delimično |
| P9 | važi uz ispravku | 2, na donjoj granici | `F/modules/social/club-membership/club-members/club-members.html:62-85` | da |
| P10 | važi uz ispravku (i dalje verovatno) | 2 | `F/core/home/landing/landing.scss:18` | samo na velikom ekranu |
| P11 | važi uz ispravku | 2 | `F/core/header/cart-preview/cart-preview.ts:68-71` | da, uz dopunu |
| P12 | važi uz ispravku | 2 | `F/modules/games/quiz-playing/play-quiz/play-quiz.ts:179` | da |
| P13 | važi uz ispravku | 2; `create-blog` 1 | `F/modules/games/games-home/games-home.html:60-100` | da |
| P14 | važi uz ispravku | 2 | `frontend/src/styles/_components.scss:167-171` | da |

## Obrazloženja

### P1. Mapa bez tastature: važi, 4
- **Pokušaj obaranja nije uspeo.** Leaflet 1.9.4 tasterom Enter obrađuje svoje kontrole i iskačuće prozore, a na mapi samo strelice i zum. Pinovi dobijaju `tabIndex` i `role="button"` čim je `keyboard` uključen, bez obzira na `interactive` (`leaflet-src.js:7914-7916`).
- **Zamene nema.** Pretraga `F/` ne nalazi polje za koordinate ni adresu, ni `navigator.geolocation`. Na izradi ture uputstvo je samo „Click the map to add a point“, a dugmad u spisku tačaka rade tek kad tačka postoji. Stranica za početnu poziciju i aktivna tura takođe imaju samo mapu.
- **Preciziranje:** filter paketa po mestu nije neophodan za kupovinu, pa sam taj slučaj nije težine 4. T3 i T4 jesu.
- **Popravka radi uz dve dopune:**
  1. Reagovati samo kada je fokus na samoj mapi (`event.target === host`). „Show all“, dugmad za zum i pinovi su unutar istog elementa, pa bi Enter na njima inače izabrao i mesto.
  2. Na aktivnoj turi prvo rešiti K1. Mapa se na svakih 10 s vraća na početni prikaz (`location-map.ts:299`, `:324`), pa bi korisniku koji je strelicama namešta sredina pobegla pre nego što pritisne Enter.

### P2. Prsten fokusa: važi uz ispravku, 3
- `_base.scss:105` zaista koristi `--line-strong`; 1,79:1 i 2,35:1 su tačni.
- **Pogrešan par u skripti:** meni naloga nije na `--menu-panel`. `F/core/header/user-menu/user-menu.scss:35` mu daje `--color-surface`, a `--menu-panel` koristi samo `F/core/header/header.scss:21`. Tačan odnos je **1,09:1 u obe teme**, ne 1,00 i 1,24. Skripta već ima taj red. Zaključak ostaje isti.
- Glavni meni na ≤64rem ima jak prsten (`header.scss:260-262`), pa taj deo važi samo za širok ekran.
- Osnovni prsten je bled, ali postoji. Zato je kršenje pre svega 1.4.11; 2.4.7 je ozbiljno sporan samo u menijima gde je prsten ugašen.
- **Popravka radi:** `--color-focus` daje najmanje 5,34:1 i 8,80:1. Uz `header.scss` i `user-menu.scss` treba srediti i `my-blogs.scss:79`.

### P3. Kviz i fokus: važi, 3
- `next()` samo menja signale, a sekcija sa pitanjem se pravi iznova za svako pitanje.
- **Deo popravke ne radi.** Posle odgovora stranica čeka ponovno učitavanje, pa se „Next“ pojavi tek kasnije (`shown` u `play-quiz.ts`). `focusElement` čeka samo jedan `setTimeout`, pa element ne bi našao.
- **Dovoljno je:** pomeriti fokus na `h2` u `next()`. Rezultat već ima `role="status"`, a Enter vodi dalje i kad „Next“ nema fokus.

### P4. Promena stranice: važi, 3
- `main` nema `id` ni `tabindex`, linka za preskok nema, a pretraga ruta i `app*.ts` ne nalazi nijedan naslov.
- **Dopuna popravke:** `focus({ preventScroll: true })`, da se ne pokvari vraćanje položaja listanja (`F/app.config.ts:22`). Uz to ugasiti prsten na `main`, inače bi se posle navigacije tastaturom crtao oko cele stranice. Naslovi i dalje traže odluku platforme.

### P5. Greška nije povezana sa poljem: važi, 3
- `aria-invalid` se ne pojavljuje ni u šablonima ni u izvornom kodu `@angular/forms`, pa ga Signal Forms zaista ne dodaje.
- **Dopuna popravke:** poruke se ispisuju u `@for`, pa bi `id` na samoj poruci mogao da se ponovi. `id` treba staviti na jedan omotač oko petlje.

### P6. Neuspela prijava: važi, 3
- Navedeni pasusi u prijavi, registraciji, četu, biraču slike i `tour-pick` nemaju ulogu, a `frontend/AGENTS.md:228` je za neuspelu komandu traži. Popravka radi: jedan atribut po mestu.

### P7. Fokus posle brisanja: važi uz ispravku, 2
- Hronika i članovi kluba nigde ne pozivaju `focusElement` i nemaju poruku o uspehu.
- **Ispravka:** `edit-quiz` i `profile` ga koriste, ali za druge radnje (`edit-quiz.ts:143,197,202`; `profile.ts:134,138`). Tvrdnja važi samo za navedene metode, ne za cele stranice.
- **Dopuna popravke:** fokus staviti na pitanje sa `tabindex="-1"`, ne na dugme koje briše, da drugi Enter ne potvrdi brisanje slučajno. Tako već radi `active-tour.ts:168-172`.

### P8. Nova poruka u četu: važi, 2
- Lista nema `role="log"` ni `aria-live`, a osvežava se sama na 5 s.
- **Popravka je rizična u jednom delu.** Ako omotač postoji pre učitavanja, prvih 20 poruka ulazi u njega kao novi sadržaj i čitač može sve da ih pročita. Omotač treba da se pojavi zajedno sa prvim učitanim porukama. Dalja osvežavanja dodaju samo nove redove, jer lista prati `message.id`.

### P9. Ista imena dugmadi: važi uz ispravku, 2 na donjoj granici
- Imena se ponavljaju, a primer „Accept“ i „Reject“ je tačan.
- **Ispravka:** ime osobe ili naslov stoji u istoj stavci liste, a pitanje pre brisanja u hronici navodi naslov zapisa. Ko čita redom, ima kontekst. Problem ostaje kod kretanja kroz spisak dugmadi, pa je kršenje 2.4.6 sporno. Popravka radi.

### P10. Kontrast na početnoj: važi uz ispravku, 2
- Boje neba u skripti su prave (`F/shared/scenery/_palettes.scss:7-8,24-25`), gradijent je tačno prenet, a tekst je 20px, pa granica jeste 4,5:1. Senka teksta (`_tokens.scss:97`) ublažava problem, ali je račun ne uključuje.
- **Popravka radi samo na velikom ekranu.** Pasus je širok do 30rem, pa na prozoru od 800px doseže oko 63% širine. Tamo bi predloženi gradijent imao alfu oko 0,29, dakle problem ostaje. Vertikalno zatamnjenje važi tek na ≤40rem (`landing.scss:175-178`). Rešenje: senku vezati za širinu teksta (na primer puna do 34rem, providna na 60rem) umesto za procenat prozora.

### P11. Escape i fokus: važi uz ispravku, 2
- `close()` ne pomera fokus, a zatvoren panel postaje `inert`.
- **Ispravka:** na stranici korpe dugme najavljuje `aria-expanded="false"`, što je tačno stanje. Problem je samo to što klik ne radi ništa.
- **Dopuna popravke:** bolje je pozvati `focus()` direktno na dugmetu. `focusElement` uz fokus pokreće i `scrollIntoView`, što za dugme u zalepljenom zaglavlju nije potrebno.

### P12. Cifra šalje odgovor: važi uz ispravku, 2
- `pressKey` za cifru odmah zove `answer()` i proverava samo `input`.
- **Ispravka:** taster sa Ctrl, Cmd ili Alt i zadržan taster se već ignorišu, pa rizik nije veći od običnog pogrešnog pritiska. Trajna posledica postoji samo u tematskom lancu.
- **Popravka radi:** Enter na fokusiranom odgovoru je običan klik, a `pressKey` ga dok je pitanje otvoreno ignoriše. Treba promeniti i natpis „Press 1 to 4 to answer…“.

### P13. Tab na stranici igara: važi uz ispravku, 2
- Nijedno od tri dugmeta nema `aria-pressed` ni drugu oznaku stanja.
- **Ispravka:** rečenica ispod tabova se menja sa izborom („A quiz starts when…“), pa korisnik posredno može da sazna gde je. To ne zamenjuje stanje dugmeta. Popravka radi. Za `create-blog` težina 1 je tačna.

### P14. Ivica polja: važi uz ispravku, 2
- Par je pravi: polje koristi `--border`, a to je `--color-border` (`_tokens.scss:109`), na skoro beloj podlozi.
- **Ispravka:** deo o ivici odgovora u kvizu treba izbaciti. Odgovor je dugme sa čitljivim tekstom i brojem, a 1.4.11 ne traži da takvo dugme ima vidljivu ivicu. Popravka sa posebnim tokenom radi.

## Provera skripte

- Formula i slaganje poluprovidnih boja su ispravni, a proverene vrednosti tokena se slažu sa `_tokens.scss`.
- Jedini nađeni par koji se u kodu ne koristi zajedno je `fill / menu-panel` (P2).
- `line / staklo` je tačan samo na širokom ekranu.
- Nisu provereni svi parovi iz skripte, nego oni na kojima nalazi stoje.

## Predlog redosleda posle provere

1. P6 i P13: samo atributi.
2. P2: jedan token i nekoliko brisanja.
3. K1, pa P1: tim redom, jer P1 na aktivnoj turi zavisi od K1.
4. P3 (samo `next()`) i P7.
5. P4 i P5 posle odluke platforme.

## Šta nije moglo da se proveri

- Šta čitači ekrana zaista izgovaraju (P3, P6, P8).
- Kako izgleda fokus posle zatvaranja panela u pojedinim pregledačima (P7, P11).
- Stvarni kontrast teksta preko slike na početnoj (P10).
