# Objedinjeni nalazi

Pet agenata prijavilo je 76 nalaza. U rundi 2 osporavano je 54,
među njima svi težine 3 i 4 osim N2, N4, N7, S1, S2 i S5. Spojeno je 5 duplikata
(K1 u S2, N7 u F2, S5 u N4, F14 u S8, K5 u N12), a K13 je oboren. Runda 4 je pročitala ekrane
koje prva nije stigla i dodala 7 (D1 do D7). Runda 5 je osporila još 21 nalaz (nijedan nije
oboren, tri su spuštena na 1) i kroz šetnju novog korisnika dodala 3 (E1 do E3). Ukupno je
**80 nalaza**. Osam niko nije osporavao: po četiri iz navigacije i stanja, među njima N2, N4, N7,
S1, S2 i S5. Težine su one posle osporavanja, pa se ponegde razlikuju od prvih izveštaja u `izvestaji/`.

| Težina | Broj |
|---|---|
| 4 blokira | 3 |
| 3 ozbiljno | 19 |
| 2 umereno | 44 |
| 1 sitno | 14 |

„Uživo" znači da je ponašanje viđeno u pregledaču, nad lažnim API-jem (`merenja-uzivo.md`).
Ostalo je potvrđeno samo čitanjem koda. Putanje su od `frontend/src/app/`, osim gde je navedeno.

## Težina 4

| ID | Problem | Dokaz | Najmanje rešenje |
|---|---|---|---|
| F2 | Sesija istekne usred rada: poruka ne kaže zašto, nema linka za prijavu, a prijava briše formu. **Uživo** | `shared/util/server-message.ts:4`, `core/auth/auth.ts:40` | Traka sa lozinkom preko otvorene strane; vidi `problem-i-resenje.md` |
| F1 | Sve duge forme osim ture gube unos pri odlasku ili osvežavanju. Težina 4 za nov blog, 3 za ostale. **Uživo** (blog) | `modules/social/blog-authoring/create-blog/create-blog.ts:126`; zaštita postoji samo u `modules/exploration/exploration.routes.ts:18,20` | `prototip/3-gubitak-teksta-blog.patch` (samo nov blog). Još jedan `canDeactivate` je odluka platforme |
| P1 | Mesto na mapi može da se izabere samo mišem ili dodirom: tastaturom se ne može napraviti tura ni igrati | `shared/map/location-map/location-map.ts:281,350,363` | `prototip/4-mapa-tastaturom.patch`; dok je tastatura na mapi, kadar se ne pomera sam |

## Težina 3

| ID | Problem | Dokaz | Najmanje rešenje |
|---|---|---|---|
| S1 | Jedan prekid veze ruši stranicu aktivne ture i trajno gasi proveru na 10 s. **Uživo** | `modules/exploration/tour-executing/active-tour/active-tour.ts:204-221` | `prototip/2-aktivna-tura.patch` |
| S2 | Mapa aktivne ture se svakih 10 s vraća na početni kadar i ponovo traži rutu. **Uživo** | isti fajl `:79-89`, `shared/map/location-map/location-map.ts:299` | `prototip/2-aktivna-tura.patch` |
| S3 | Kupovina uspe, a odgovor se izgubi: piše „Your cart is empty", bez poruke. **Uživo** | `modules/payment/shopping-cart/cart-page/cart-page.html:140,292` | `prototip/5-neizvesna-kupovina.patch` |
| S4 | Uplata i poklon kartica nude „Try again" kad je ishod nepoznat; ponovljen zahtev server izvrši drugi put | `modules/payment/gift-card-purchasing/gift-cards/gift-cards.ts:224-243`, `backend/Modules/Payment/Payment.Application/AdminWallet/AdminWalletService.cs:28-36` | `prototip/5-neizvesna-kupovina.patch` (ovaj deo je proveren samo u kodu) |
| N2 | Prijava i registracija uvek vode na početnu, i kada je korisnik došao sa ture. **Uživo** (prijava) | `core/auth/login/login.ts:39`, `core/auth/register/register.ts:34` | `prototip/1-istekla-sesija.patch` |
| N1 | Sa isteklom sesijom početna krivi server i ne nudi prijavu | `core/auth/auth.ts:18-31`, `core/home/dashboard/dashboard.html:120-127` | Grana za 401; traku pokriva prototip 1 |
| N4 | Spisak učita 20 najnovijih tura, a pretraga i sortiranje rade samo nad njima | `modules/exploration/tour-browsing/tour-list/tour-list.ts:28` | „Load more" i poruka „20 of N" iz `totalCount`; pretraga na serveru kasnije |
| N5 | Privatne poruke nemaju sanduče ni obaveštenje, pa primalac ne zna da su stigle | `backend/Modules/Chats/Chats/Core/ChatMessaging/ChatMessagingService.cs:22-33` | Nov tip obaveštenja; traži platformu i ograničenje broja |
| N6 | Blog ne pokazuje autora, pa čitalac ne može da ga prati | `modules/social/blog-reading/blog-detail/blog-detail.html:52-63` | Ime autora u DTO, u oba sloja |
| F3 | Slika preko 4000 px odbija se tek pošto je korisnik izabere, a ograničenja nigde ne pišu unapred | `backend/Modules/Media/Media/Core/ImageFile.cs:27` | Rečenica uz izbor slike |
| F5 | Objava ture trajno zaključava cenu i tačke bez upozorenja | `modules/exploration/tour-authoring/create-tour/create-tour.html:446` | Potvrda koja kaže šta se zaključava |
| F7 | Uklanjanje pitanja iz kviza i arhiviranje rade na jedan klik | `modules/games/quiz-authoring/edit-quiz/edit-quiz.html:81,262` | Potvrda u redu pitanja |
| D1 | Svaka izmena lokacijskog izazova briše napredak lovova u toku. Ako nov broj tačaka nije veći od broja već nađenih, lov ne može da se završi dok administrator ne doda tačke ili ne obriše izazov | `backend/Modules/Games/Games.Domain/LocationChallenges/LocationChallenge.cs:47-48`, `LocationChallengeParticipation.cs:48-50` | Odmah: upozorenje iznad „Save". Trajno: zadržati ID nepromenjenih tačaka i pri izmeni ponovo proveriti da li je lov završen |
| K2 | Tokom šetnje se ne vidi priča tačke, a „You reached X" nestane za oko 10 s | `modules/exploration/tour-executing/active-tour/active-tour.ts:119` | Prikazati opis dostignute tačke, koji je kod kupljene ture već učitan |
| P2 | Prsten fokusa jedva vidljiv: 1,79:1 svetla, 2,35:1 tamna tema (traži se 3:1) | `frontend/src/styles/_base.scss:104-107` | `--color-focus` umesto `--line-strong`, i bez `outline: none` u menijima (`prototip/4-mapa-tastaturom.patch`) |
| P3 | Kviz: posle „Next" fokus se ne pomera i novo pitanje se ne najavi | `modules/games/quiz-playing/play-quiz/play-quiz.ts:164` | Fokus na naslov pitanja |
| P4 | Isti naslov kartice svuda („Explorer"), fokus se ne pomera, nema skoka na sadržaj. **Uživo** (naslov) | `frontend/src/index.html:5`, `app.html:3` | `title` u rutama; odluka platforme |
| P5 | Greška polja nije vezana za polje (`aria-invalid` se ne koristi nigde) | `core/auth/login/login.html:10-13` | `aria-describedby` i `aria-invalid` |
| P6 | Neuspela prijava, registracija i slanje poruke ne najavljuju se čitaču | `core/auth/login/login.html:29` | `role="alert"` (`prototip/4-mapa-tastaturom.patch`) |

## Težina 2 i 1

Obrazloženja i rešenja su u izveštajima.

- **Navigacija (2):** N3 gost ne vidi nijednu turu, iako ga početna poziva da je izabere (zatvoreno
  namerno, postoji test) · N8 kraj ture ne vodi na recenziju · N10 „Back to challenges" otvara kvizove ·
  N11 filteri se gube na Back · N12 bez dovoljno EC zaglavlje vodi na novčanik koji ne kaže kako do EC ·
  N14 ulaz u čet društvenog izazova ima samo administrator. **(1):** N9, N13, N15, N16.
- **Stanja (2):** S6 jedan neuspeo upit skriva ceo čet · S7 dupli klik šalje dva komentara ·
  S8 izmena komentara briše započet nov komentar · S9 greška izgleda kao činjenica („No tour in
  progress") · S10 posle registracije nema živih obaveštenja · S11 hronika tvrdi da je prazna dok se
  učitava · S12 mapa za početak ture otvori se van vidokruga · S13 svaka greška nacrta kaže „It may not
  exist" · S14 radnja u redu zamenjuje ceo spisak. **(1):** S15.
- **Forme (2):** F4 naziv preko 200 znakova daje „An unexpected error occurred." · F6 kupon se ne može
  povući · F8 „Save" ugašen bez razloga · F9 Enter u naslovu objavljuje blog (**uživo**) · F10 obavezna
  slika kluba nije označena · F11 pravila lozinke tek posle odbijanja · F12 uklanjanje člana na jedan
  klik · F13 izabrana slika se tiho gubi · F15 potvrde ne kažu posledicu · F16 jednokratna proba nije
  najavljena.
- **Pristupačnost (2):** P7 fokus posle brisanja · P8 nove poruke u četu se ne najavljuju · P9 ista
  imena dugmadi u svakom redu · P10 beli tekst preko slike (verovatno) · P11 Escape ne vraća fokus ·
  P12 cifre 1–4 odmah šalju odgovor · P13 otvorena kartica označena samo izgledom · P14 ivica polja 1,51:1.
- **Konzistentnost (2):** K3 „Archive" je povratno za turu, a konačno za paket · K4 „Save draft"
  zaključava podatke (strana to piše, ali ne pored dugmeta) ·
  K7 mapa hvata skrol jednim prstom (verovatno) · K9 My trips /
  purchased tours, tourist / explorer / visitor · K10 formati datuma i vremenska zona · K11 EC nigde nije
  objašnjen. **(1):** K6, K8, K12, K14, K15.
- **Dopuna, runda 4 (2):** D2 „Save" na novom lokacijskom izazovu odmah ga objavljuje · D3 uspešno
  čuvanje kviza i tematskog izazova ne potvrđuje se · D4 kartica igre nudi mapu posle svakog odbijanja.
  **(1):** D5, D6, D7.
- **Dopuna, runda 5 (2):** E1 tura može da se objavi bez ijedne vidljive tačke, bez upozorenja ·
  E2 vreme prevoza se zaključa pri prvom čuvanju, a to nigde ne piše. **(1):** E3.

## Šta je dobro

- Učitavanje, greška i prazan spisak imaju zajedničke, dosledne klase, sa akcijom koja odgovara uzroku.
- Kupovina se potvrđuje iznosom i rečenicom „This cannot be undone", a server odbija promenjenu cenu.
- Tura štiti nesačuvan rad i pri odlasku i pri osvežavanju. To je gotov uzor za F1.
- Nema linkova ka nepostojećim rutama ni zaklonjenih ruta.
- Na 12 proverenih strana na 320 px samo trake sa karticama prelaze širinu, i one se skroluju.

## Odbačeno

Lažni nalazi su sačuvani jer pokazuju zašto je bila potrebna druga runda.

- „Gost na turi vidi cenu, ali nema dugme": greška lažnog API-ja, koji je puštao gosta. Pravi server
  traži prijavu (`TourBrowsingController.cs:12`).
- „8 linkova bez imena na svakoj strani": merenje je brojalo stavke zatvorenog menija.
- K13 „mapa je skrivena dok server ne odbije": mapa je otvorena pri svakoj poseti (`games-home.ts:219`).
- K4, scenario sa kratkim opisom: forma takav nacrt uopšte ne može da sačuva.

## Granice analize

- PostgreSQL nije bio dostupan, pa je sve „uživo" gledano nad lažnim API-jem, ne nad pravim serverom.
- Nije bilo pravih korisnika, telefona ni čitača ekrana. Učestalost problema nije poznata.
- Analiziran je radni direktorijum sa nekomitovanim izmenama (grana `platforma/tours-izgled`,
  25. 12. 2026), pa se brojevi redova mogu razlikovati od grane `development`.
