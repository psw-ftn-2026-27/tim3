# Sekcija 5: konzistentnost, jezik, telefon i kognitivno opterećenje

Metod: statičko čitanje šablona, komponenti i stilova u `frontend/src` (sa nekomitovanim izmenama), uz proveru ponašanja u backendu i u izvornom kodu Angulara. U ovoj sekciji ništa nije pokretano. Jedini podatak izmeren uživo dolazi od koordinatora: na 20 proverenih ruta nema vodoravnog prelivanja na 320 i 375 px (sa malo podataka u spiskovima).

Putanje su od korena repozitorijuma. Skraćenica `app/` znači `frontend/src/app/`. Kada je u nalazu data puna putanja, dalje se navodi samo ime datoteke.

## Zaključak

Najviše problema je u obilasku ture na telefonu (T3). Mapa se na svakih 10 sekundi vraća na početni prikaz i gubi rutu. Poruka o dostignutoj tački nestaje posle desetak sekundi, a tajna stoji ispod mape. Priča tačke se u obilasku ne prikazuje, iako je kod kupljene ture stranica već ima učitanu.

Drugi po važnosti je autor (T4): detalji ture se trajno zaključavaju pri prvom čuvanju nacrta, a „Archive“ u jednom modulu može da se poništi, a u drugima ne.

| ID | Nalaz | Težina | Tok |
|---|---|---|---|
| K1 | Mapa se tokom obilaska resetuje na 10 s | 3 | T3 |
| K2 | U obilasku nema priče, a tajna i potvrda se lako propuste | 3 | T3 |
| K3 | „Archive“ znači i privremeno i trajno; blog posle toga piše „Closed“ | 3 | T4, T6 |
| K4 | Prvo čuvanje nacrta trajno zaključava detalje, a cena se ne čuva | 3 | T4 |
| K5 | Manjak EC u brzoj korpi vodi u novčanik gde nema rešenja | 3 | T2 |
| K6 | Pozicija se postavlja samo dodirom mape, a to nije objašnjeno | 2 | T3, T5 |
| K7 | Mapa od 55vh hvata listanje jednim prstom | 2 | T3, T5 |
| K8 | Ista stvar: key point, stop, point, place | 2 | T3, T4, T5 |
| K9 | Kupljene ture i ljudi menjaju ime od stranice do stranice | 2 | T2, T3, T4 |
| K10 | Datumi u više zapisa; doba dana izazova bez zone | 2 | svi, T5 |
| K11 | EC se nigde ne objašnjava i piše se na tri načina | 2 | T2 |
| K12 | Poruke servera sa GUID-ovima i rečju „execution“ | 2 | T5, T6 |
| K13 | Mapa potrebna za početak igre je sakrivena | 2 | T5 |
| K14 | Probni period se posle objave ne pominje | 2 | T4 |
| K15 | Sitne razlike u nazivima radnji i dužinama | 1 | T2, T4, T6 |

## Nalazi

### K1. Mapa se tokom obilaska resetuje na svakih 10 sekundi
- **Težina:** 3 · **Sigurnost:** potvrđeno u kodu (izgled treperenja treba videti na ekranu) · **Tok:** T3
- **Vlasnik:** exploration (`active-tour`); `location-map` je platforma
- **Dokaz:**
  - `app/modules/exploration/tour-executing/active-tour/active-tour.ts:141`: tajmer na 10 s poziva `check()`, a ona na kraju ponovo učitava aktivnu turu.
  - `active-tour.ts:79-89`: `locations` posle svakog učitavanja vraća nov niz, i kada je sledeća tačka ista.
  - `app/shared/map/location-map/location-map.ts:299`: mapa poredi nizove po identitetu; kada je niz nov, `:201-202` poziva `frame()`, a `:324` radi `fitBounds`.
  - `location-map.ts:119-124`: isti signal pokreće i zahtev za rutu. `httpResource` za nov zahtev odbacuje staru vrednost (provereno u `node_modules/@angular`), pa linija rute nestaje, a pojavljuje se „Finding a route along the streets…“ (`location-map.html:5-6`).
- **Scenario:** istraživač na ulici zumira mapu da vidi gde da skrene. Posle najviše 10 s prikaz se sam vraća, ruta nestane i ponovo se crta.
- **Posledica:** mapa ne može mirno da se gleda duže od 10 s, baš u toku kome je najpotrebnija. Uz to ide nov zahtev za rutu na svakih 10 s.
- **Najmanja izmena:** u `active-tour.ts` izdvojiti geografsku širinu i dužinu sledeće tačke u dva `computed` signala, pa `locations` graditi iz njih. Brojevi se porede po vrednosti, pa se niz menja samo kada se tačka ili pozicija promene. Isti obrazac stranica već koristi za `purchasedTourId` (`:32-38`). Deljena komponenta se ne menja.

### K2. U obilasku nema priče, a tajna i potvrda se lako propuste
- **Težina:** 3 · **Sigurnost:** potvrđeno u kodu; položaj na ekranu verovatno · **Tok:** T3
- **Vlasnik:** exploration
- **Dokaz:**
  - `app/core/home/landing/landing.html:22` obećava: „Every key point you reach reveals its secret and the next part of the story.“
  - `active-tour.html:55-104` za sledeću tačku prikazuje ime, udaljenost i smer. `walk-stops.html:2-14` za dostignutu prikazuje ime, vreme i tajnu. Opisa i slike nema.
  - Podaci kod kupljene ture već postoje: `active-tour.ts:46-48` učitava `keyPoints`, a `app/modules/exploration/api/exploration-api-types.ts:98-103` pokazuje da imaju `description` i `imageAddress`. Stranica od njih koristi samo imena i broj.
  - `active-tour.ts:119-129` i `:210`: „You reached X.“ važi samo do sledeće provere, oko 10 s.
  - `active-tour.html:115-143` i `active-tour.scss:31-45`: na uskom ekranu je „Your walk“, gde je tajna, ispod mape visoke 55vh.
- **Scenario:** istraživač stigne na tačku i pogleda telefon posle pola minuta. Vidi već sledeću tačku. Da prethodna ima tajnu sazna tek ako prelista ispod mape. Priču mora da traži na stranici kupljene ture.
- **Posledica:** propušta sadržaj zbog kog je kupio turu.
- **Najmanja izmena:** iznad mape trajno prikazati poslednju dostignutu tačku, sa opisom i tajnom, umesto poruke koja nestaje. Opis i slika se uzimaju iz već učitanih `stops()`. Na probnom periodu tih podataka nema, pa tu ostaju ime i tajna; za više je potrebna izmena DTO-a.

### K3. „Archive“ je negde privremeno, a negde trajno
- **Težina:** 3 · **Sigurnost:** potvrđeno u kodu · **Tok:** T4, T6
- **Vlasnik:** payment (paket), social (blog)
- **Dokaz:**
  - Tura može da se vrati: `app/modules/exploration/tour-authoring/key-points/key-points.html:137` „You can publish it again at any time.“
  - Paket ne može, a to ne piše: `app/modules/payment/bundle-authoring/bundle-card/bundle-card.html:30` pita samo „Archive this bundle and remove it from sale?“. `backend/Modules/Payment/Payment.Domain/Bundles/Bundle.cs` objavljuje samo nacrt (`EnsureDraft` u `Publish`), pa posle `Archive()` (`:56`) nema puta nazad.
  - Blog ne može, i to piše (`app/modules/social/blog-authoring/my-blogs/my-blogs.html:152`), ali status posle toga glasi „Closed“ (`:111`, `:124`).
  - Kviz i društveni izazov imaju i „Retire“, koji je kod njih privremeni korak (`edit-quiz.html:77-83`).
- **Scenario:** autor arhivira turu preko zime i na proleće je vrati. Isto uradi sa paketom. Dugmeta za povratak nema.
- **Posledica:** paket mora da pravi ispočetka. Pravilo naučeno u jednom modulu u drugom pravi štetu.
- **Najmanja izmena:** u `bundle-card.html:30` dopisati „It cannot be published again.“ Kod bloga dugme i pitanje preimenovati u „Close blog“, da se slažu sa statusom.

### K4. Prvo čuvanje nacrta trajno zaključava detalje, a cena se ne čuva
- **Težina:** 3 · **Sigurnost:** potvrđeno u kodu · **Tok:** T4
- **Vlasnik:** exploration
- **Dokaz:**
  - `app/modules/exploration/tour-authoring/create-tour/create-tour.html:195` i `:91`: posle čuvanja se detalji ne mogu menjati.
  - `create-tour.html:87`: ako je sačuvani opis kraći od 100 znakova, tura ne može da se objavi i poruka glasi „Create a new tour instead“.
  - `create-tour.html:421`: „The price is set when you publish. It is not saved with a draft.“ `create-tour.ts:274-284` namerno izostavlja cenu iz pitanja pre napuštanja stranice.
- **Scenario:** autor sačuva nacrt sa kratkim opisom da ne izgubi rad, pa doda šest tačaka. Pri povratku sazna da tura ne može da se objavi i da sve mora ponovo.
- **Posledica:** „Save draft“ obično znači „nastaviću kasnije“, a ovde je konačna odluka. Upozorenje postoji i to ublažava nalaz, ali prekratak opis se u nacrt ipak prima.
- **Najmanja izmena:** pre prvog čuvanja, ako je opis kraći od 100 znakova, pitati: „This description is too short to publish and cannot be changed later. Save anyway?“ Pravo rešenje je izmena detalja nacrta, ali ono traži izmenu backenda i odluku tima.

### K5. Manjak EC u brzoj korpi vodi u novčanik gde nema rešenja
- **Težina:** 3 · **Sigurnost:** potvrđeno u kodu · **Tok:** T2
- **Vlasnik:** platforma (`core/header`)
- **Dokaz:**
  - `app/core/header/cart-preview/cart-preview.html:136-137`: „You need X EC more for this order.“ i glavno dugme „Open my wallet“.
  - `app/modules/payment/shopping-cart/cart-page/cart-page.html:282-283` za isti slučaj kaže: „An administrator can add funds to your wallet.“
  - U šablonima `app/modules/payment/own-wallet/` administrator se pominje samo u administratorskim prikazima, pa istraživač u novčaniku ne saznaje kako da dobije EC.
- **Scenario:** istraživaču fali 200 EC. Klikne na jedino istaknuto dugme, otvori novčanik i traži dopunu koje nema.
- **Posledica:** kupovina staje, a objašnjenje postoji samo na drugom putu do iste kupovine.
- **Najmanja izmena:** u `cart-preview.html:136` dodati istu rečenicu o administratoru. Usput izjednačiti dugmad: u zaglavlju su „Yes, buy“, „Not yet“ i „Get it for free“ (`:148`, `:151`, `:164`), a na stranici korpe „Confirm purchase“, „Cancel“ i „Complete purchase“ (`cart-page.html:309`, `:329`).

### K6. Pozicija se postavlja samo dodirom mape, a to nije objašnjeno
- **Težina:** 2 (poznato ograničenje projekta) · **Sigurnost:** potvrđeno u kodu · **Tok:** T3, T5
- **Vlasnik:** exploration, games
- **Dokaz:** `active-tour.html:126` „Click the map to set your position.“ i `:73`; `app/modules/games/games-home/games-home.html:155`. U `app/` nema poziva `navigator.geolocation`. Dodir mape odmah šalje poziciju (`active-tour.ts:156-164`), a tačka se računa kao dostignuta na 50 m (`backend/Modules/Exploration/Exploration.Domain/TourExecutions/TourProgress.cs:11`, `:32`).
- **Napomena:** simulirana pozicija je svesna odluka (`.workspace/specs/platforma-simulator-pozicije.md`). Nalaz je to što korisnik za nju ne zna.
- **Scenario:** istraživač na ulici čeka da telefon prati kretanje. Ili slučajno dodirne mapu blizu sledeće tačke, pa mu se ona pri sledećoj proveri upiše kao dostignuta.
- **Posledica:** pogrešno razume kako obilazak radi, a napredak iz slučajnog dodira ne može da vrati.
- **Najmanja izmena:** tekst „Your phone does not track you here. Tap the map to move your position.“

### K7. Mapa od 55vh hvata listanje jednim prstom
- **Težina:** 2 · **Sigurnost:** verovatno, treba videti na uređaju · **Tok:** T3, T5
- **Vlasnik:** platforma (`shared/map`), exploration
- **Dokaz:** `location-map.ts:277` pravi mapu bez opcija, pa važi Leafletovo podrazumevano pomeranje prstom. `active-tour.scss:43-45` daje joj 55vh. Preko dna stoji fiksna traka od 4rem (`frontend/src/styles/_tokens.scss:125`, `app/core/header/header.scss:235-243`), a zaglavlje ostaje zalepljeno na vrhu (`header.scss:13`).
- **Scenario:** istraživač povlači nagore da vidi „Your walk“, prst mu je na mapi i pomera se mapa umesto stranice.
- **Posledica:** teže stiže do tajni i dugmeta „Leave tour“. Pojačava K2.
- **Najmanja izmena:** na ≤40rem smanjiti visinu mape na 40vh u `active-tour.scss`, da oko nje ostane mesta za prst.

### K8. Ista stvar ima više imena: key point, stop, point, place
- **Težina:** 2 · **Sigurnost:** potvrđeno u kodu · **Tok:** T3, T4, T5
- **Vlasnik:** exploration; games; platforma (dashboard)
- **Dokaz:** na jednoj stranici: `active-tour.html:56` „Next stop“, `:91` „No next key point“, `:96` „stops reached“, `:136` „No key points reached yet“. Obrazac autora: `create-tour.html:240` „New key point“, `:243` „Point name“, `:299` „this stop“, `:305` „Add point“. Početna: `app/core/home/dashboard/dashboard.html:12` „points in“, `:14` „Next stop“. Igra: `location-challenge-hunt.html:136` „Hidden points“, `:151` „Place 1“. „Points“ su i glasovi na blogu (`blog-card.ts:41`).
- **Posledica:** nov korisnik ne zna da li su „stops“ i „key points“ isti spisak. Na početnoj „points“ liči na bodove.
- **Najmanja izmena:** „key point“ u tekstovima Exploration modula i na početnoj; „hidden place“ u igri; „votes“ na blogu.

### K9. Kupljene ture i ljudi menjaju ime od stranice do stranice
- **Težina:** 2 · **Sigurnost:** potvrđeno u kodu · **Tok:** T2, T3, T4
- **Vlasnik:** exploration, payment, games
- **Dokaz:**
  - Ture: `app/core/header/header.ts:80` „My trips“ (kupljene) i `:87` „My tours“ (napravljene). `active-tour.html:34` „Open one of your purchased tours“, a dugme ispod (`:36`) glasi „My trips“. Kod paketa je „My bundles“ ono što je napravljeno (`header.ts:95`), a kupljeno je „Purchased bundles“ (`purchased-bundles.html:3`).
  - Ljudi: „Tourists“ (`tour-preview.html:62`), „Explorers“ (`key-points.html:125`), „Visitors“ (`create-tour.html:299`), „players“ (`all-quizzes.html:31`).
- **Posledica:** „My trips“ i „My tours“ se razlikuju za jednu reč, a znače suprotno (kupac i autor).
- **Najmanja izmena:** „explorers“ za korisnike, „visitors“ samo za neprijavljene. U tekstu pored dugmeta koristiti ime sa dugmeta: „Open a tour from My trips“.

### K10. Datumi u više zapisa, a doba dana izazova bez vremenske zone
- **Težina:** 2 · **Sigurnost:** razlika u kodu potvrđena; da li pravi grešku zavisi od zone servera · **Tok:** svi, najviše T5
- **Vlasnik:** platforma (zajednički zapis), pa svaki modul
- **Dokaz:** potpun spisak je u odeljku „Zapisi“. Za vreme: `games-home.html:301-303` i `:313` prikazuju doba dana bez zone. Klijent „otvoreno sada“ računa po satu pregledača (`games-home.ts:259-262`), a server po svom lokalnom satu (`backend/Modules/Games/Games.Domain/SocialChallenges/ActivePeriod.cs`, metoda `Contains`).
- **Scenario:** ako server radi u UTC, izazov „18:00 – 20:00“ istraživaču iz Srbije u 18:30 piše kao otvoren, a server ga odbija jer „nije aktivan u ovo doba dana“. Kada su oba sata u istoj zoni, problema nema.
- **Posledica:** „15 Nov 2026“ na turi i „Nov 15, 2026“ na blogu je sitno; pogrešno „open now“ nije.
- **Najmanja izmena:** platforma dodaje u `shared/util/` dve obične funkcije (datum; datum i vreme) sa jednim jezikom, a moduli zamenjuju svoje pozive. Za izazov: dogovoriti zonu servera i ispisati je uz vreme.

### K11. EC se nigde ne objašnjava i piše se na tri načina
- **Težina:** 2 · **Sigurnost:** potvrđeno u kodu · **Tok:** T2
- **Vlasnik:** payment, platforma
- **Dokaz:** pretraga za „Explorer Coin“ u `frontend/src` i `backend/Modules` ne nalazi ništa. „1,200 EC“ preko `toLocaleString` (`wallet-history.html`) i preko `| number` (`bundle-catalog-card.html:17`), a „1200 EC“ bez razdvajanja u korpi i zaglavlju (`cart-page.html:300`, `:331`; `cart-preview.html:165`; `status-chips.html:36`). Na telefonu u zaglavlju nestaje i oznaka EC (`status-chips.scss`, `@media (max-width: 40rem)`), pa ostaje samo broj.
- **Posledica:** nov istraživač ne zna šta je EC ni kako se dobija (vidi K5).
- **Najmanja izmena:** rečenica u novčaniku: „EC is the currency of Explorer. An administrator adds it to your wallet.“ U korpi koristiti `| number`, kao kod paketa.

### K12. Poruke servera sa GUID-ovima i internim rečima
- **Težina:** 2 · **Sigurnost:** potvrđeno u kodu; verovatno se vide retko · **Tok:** T5, T6
- **Vlasnik:** games, social (poruke); platforma (`server-message.ts`)
- **Dokaz:**
  - `backend/Host.Api/ExceptionHandlingMiddleware.cs` stavlja tekst izuzetka u naslov odgovora, a `app/shared/util/server-message.ts` ga prikazuje. Primeri: `QuizPlayingService.cs:65` „You have not started quiz {quizId}.“, `BlogVotingService.cs:23` „Blog {blogId} does not exist.“, `ClubMembershipService.cs:55` „Club {clubId} does not exist.“
  - `play-social-challenge.html:119` „The execution has expired“, `:140` „The execution was deactivated“.
  - Isti uzrok, različite poruke: „Set your position on the map first.“ (`LocationChallengeSolvingService.cs:83`) i „Unable to access your location.“ (`QuizPlayingService.cs:45`). „You're too far away.“ ne kaže koliko (`QuizPlay.cs:34`).
- **Scenario:** istraživač glasa za blog koji je u međuvremenu obrisan i dobije rečenicu sa identifikatorom od 36 znakova.
- **Ograničenje:** neuspelo učitavanje cele stranice ima svoje, dobre tekstove. GUID se vidi samo kod neuspele radnje.
- **Najmanja izmena:** izbaciti id iz teksta („This blog no longer exists.“), „execution“ zameniti sa „gathering“, a kviz neka koristi istu poruku o poziciji kao ostale igre.

### K13. Mapa potrebna za početak igre je sakrivena
- **Težina:** 2 · **Sigurnost:** potvrđeno u kodu · **Tok:** T5
- **Vlasnik:** games
- **Dokaz:** `games-home.html:125-127` kaže „Set your position on the map.“, ali mapa je iza dugmeta „Show map“ (`:144-147`, `:152`). Dugme „Set your position on the map“ se na kartici pojavljuje tek posle odbijanja (`game-card.html:36-41`). Za kviz i društveni izazov pozicija mora biti mlađa od 30 s (`backend/Modules/Games/Games.Domain/Locations/Position.cs:9`), a stranica obnavlja samo onu koja je postavljena na njoj (`games-home.ts:285-287`).
- **Scenario:** istraživač je poziciju postavio na aktivnoj turi, klikne na kviz i dobije „Please update your location.“ Tek tada mu se nudi mapa.
- **Posledica:** prvi pokušaj lako propada, a pravilo o 30 s nigde ne piše. Oporavak je dobar, jer dugme otvara mapu.
- **Najmanja izmena:** tekst u `:126` pretvoriti u dugme koje zove postojeći `goToMap()` (`games-home.ts:280`).

### K14. Probni period se posle objave ne pominje
- **Težina:** 2 · **Sigurnost:** potvrđeno u kodu · **Tok:** T4
- **Vlasnik:** exploration
- **Dokaz:** `create-tour.ts` posle objave vodi na javnu stranicu ture (`?from=mine`). Tamo autor od radnji nad turom ima samo „Manage tour“ (`tour-preview.html:148`). Probni period je poslednji odeljak te stranice, posle tačaka, statusa i vremena prevoza (`key-points.html:61`, `:112`, `:195`, `:261`), i dostupan je samo za objavljenu turu koja se plaća (`:265-271`).
- **Posledica:** autor za probni period sazna slučajno.
- **Najmanja izmena:** na javnoj stranici sopstvene plaćene ture dodati rečenicu „Want more buyers? Turn on a free trial.“ sa linkom na istu stranicu.

### K15. Sitne razlike u nazivima radnji i dužinama
- **Težina:** 1 · **Sigurnost:** potvrđeno u kodu · **Tok:** T2, T4, T6
- **Vlasnik:** payment, social, exploration
- **Dokaz:**
  - „Sign in“ u tekstu, „Log in“ na dugmetu: `bundle-list.html:114`, `bundle-preview.html:16`, `bundle-builder.html:18,25`, `bundle-details.html:16,23`, `my-bundles.html:27,34`; slično `tour-list.html:90`.
  - „Reject“ u klubu (`club-members.html:84`), „Decline“ na profilu i u klubovima (`profile.html:69`, `club-list.html:52`, `club-detail.html:155`).
  - „stories“ i „blogs“: `tour-preview.html:160` „Read stories about this tour“, a sa cilja se vraća na „Back to blogs“ (`tour-blogs.html:3`).
  - Procenjena dužina iste ture: autor vidi dve decimale (`create-tour.html:230`, `key-points.ts:89`), kupac jednu (`tour-preview.ts:112`).
- **Najmanja izmena:** izmena samih reči; za dužinu preuzeti pravilo iz `tour-preview.ts:112-113`.

## Rečnik pojmova koji se sudaraju

| Pojam | Reči u upotrebi | Gde | Predlog |
|---|---|---|---|
| Tačka ture | key point, stop, point | `active-tour.html:56,91,96,136`; `create-tour.html:240,243,299,305`; `dashboard.html:12,14` | key point |
| Skriveno mesto u igri | hidden point, place | `location-challenge-hunt.html:62,136,151` | hidden place |
| „points“ | tačke ture; glasovi na blogu | `dashboard.html:12`; `blog-card.ts:41` | key points; votes |
| Iskustvo | XP; Experience points (XP) | obrasci kviza; ostatak | XP |
| Kupljene ture | My trips; purchased tours | `header.ts:80`; `active-tour.html:34` | My trips |
| Paketi | My bundles (napravljeni); Purchased bundles | `header.ts:95`; `purchased-bundles.html:3` | ostaviti; drugačiji obrazac nego kod tura |
| Korisnik | tourist, explorer, visitor, player | `tour-preview.html:62`; `key-points.html:125`; `create-tour.html:299`; `all-quizzes.html:31` | explorer; visitor samo za gosta |
| Archive | privremeno (tura); trajno (paket, blog) | `key-points.html:137`; `bundle-card.html:30`; `my-blogs.html:152` | upozoriti ili preimenovati trajno |
| Arhiviran blog | Archive, pa „Closed“ | `my-blogs.html:144,124` | Close / Closed |
| Privremeno povlačenje | Archive (tura); Retire (igre) | `key-points.html:180`; `edit-quiz.html:78` | dogovor timova |
| Izazov | game, challenge, quiz | `games-home.html:47`; `dashboard.html` („Current challenge“ je tematski) | challenge, sa vrstom |
| Tekst zajednice | blog, story | `tour-preview.html:160`; `tour-blogs.html:3` | blog |
| Prijava | Log in, Sign in | vidi K15 | Log in |
| Odbijanje | Reject, Decline | `club-members.html:84`; `profile.html:69` | Decline |
| Odustajanje od ture | Leave tour; „abandon“ u poruci servera | `active-tour.html:170`; `TourStart.cs:19` | leave |
| Potvrda kupovine | Yes, buy; Confirm purchase | `cart-preview.html:148`; `cart-page.html:309` | jedna reč na oba mesta |
| Valuta | EC, bez punog naziva | svuda | objasniti u novčaniku |

„Trail“ se kao reč za turu javlja samo u praznom stanju razgovora (`message-list.html:40`). Mešanje srpskog i engleskog u šablonima nije nađeno.

## Zapisi: različite implementacije koje su nađene

**Datum i vreme**

| Zapis | Mesta |
|---|---|
| `en-GB` („15 Nov 2026“) | exploration: `active-tour.ts:199`, `walk-stops.ts:21`, `tour-execution.ts:44`, `tour-reviews.ts:59`, `tour-preview.ts:132`, `my-tours.ts:53`; payment: `gift-card-face.ts:29`, `wallet-history.ts:26,55`, `cart-gift-card.ts:51`, `coupon-ticket.ts:23`; games: `thematic-challenge-list.ts:103`, `goal-card.ts:51`, `my-progress.ts:101,105` |
| `en-US` („Nov 15, 2026“) | core: `message-list.ts:39`, `notification-list.ts:69-70`; social: `profile.ts:284`, `club-activity.ts:32`, `club-detail.ts:91`, `blog-card.ts:23`, `blog-comments.ts:55`, `blog-detail.ts:143`, `my-blogs.ts:73`, `chronicle-timeline.ts:79,112,127` |
| `en`, bez godine | `dashboard.ts:96` |
| Angular `date` | `purchased-bundles.html:55` (`d MMM y`), `purchased-bundle-details.html:51` (`d MMMM y`) |
| Relativno | `blog-comments.ts:68` |
| UTC prinudno | `club-activity.ts:35`, `club-detail.ts:95`, `chronicle-timeline.ts:81,116`, `coupon-ticket.ts:25` (kod kupona opravdano: dan bez vremena) |
| `yyyy-MM-dd HH:mm UTC` u poruci servera | `Social.Domain/Profiles/Profile.cs:83` |
| Samo `HH:mm`, bez zone | `games-home.html:301-313`, `social-challenge-list.html` |

**Novac:** `toLocaleString('en-GB')` (novčanik, `bundle-preview.ts:43`, `bundle-details.ts:30`); `| number` (paketi); goli broj (korpa, zaglavlje).

**Procenat:** `1.0-0` (`bundle-catalog-card.html:7`), `1.0-2` (`bundle-card.html:15`, `bundle-details.html:66`, `bundle-form.html:136`), `toFixed(0)` (`my-progress.ts:205`).

**Udaljenost:** m, pa km sa jednom decimalom (`active-tour.ts:99` i `location-challenge-solving.ts:32`, dve kopije); sopstveno zaokruživanje (`bundle-list.ts:87`); jedna ili dve decimale (`tour-preview.ts:112-113`); uvek dve (`key-points.ts:89`, `create-tour.html:230`).

**Trajanje:** „2 h 30 min“ (`tour-glance.ts`); „5.0 h“ i „2.5 days“ (`my-progress.ts:215`); „3 d 4 h left“ (`goal-card.ts`); „3 days left“ (`time-left.ts`).

**Nema vrednosti:** „N/A“ (`my-progress.ts:205`) i „—“ (analitika probnog perioda, keševi).

**Množina:** uglavnom ispravna. `games-home.html:304` nema jedninu za „people required“. „1 questions“ ne može da se vidi, jer objava traži najmanje 3 pitanja (`Quiz.cs:9`).

## Broj koraka

Jedan klik ili jedno polje je jedan korak. Brojano iz šablona, nije mereno sa korisnicima.

| Tok | Koraci | Broj |
|---|---|---|
| T2 kratko | Add to cart → ikona korpe → Buy → Yes, buy → Open my trips → tura → Start tour | 7 |
| T2 sa kuponom | Add to cart → ikona korpe → full cart → Add a coupon code → kod → Apply → Buy → Confirm purchase → Open your tour → Start tour | 10 |
| T2 sa poklon karticom | isto, ali jedan klik „Use“ umesto tri koraka za kupon | 8 |
| T4 najmanja tura | otvoriti obrazac (1); ime, opis, oznake, grupa od, grupa do (5); dve tačke po mapa, ime, opis, slika, Add point (10); vreme prevoza (1); cena (1-2); Publish tour (1) | 19-20 |
| T4 paket | My bundles → Create bundle → ime → opis → Add ×2 → cena → Save draft → Publish → Confirm publish | 10 |
| T4 kupon | My coupons → Create coupon → procenat → datum → proizvod → Create coupon → Copy | 7 |

**Šta korisnik mora da pamti između ekrana**
- cenu ture, od nacrta do objave (K4);
- kod kupona, osim ako ga je kopirao;
- da se kupon ne unosi u korpi u zaglavlju, nego tek u punoj korpi;
- priču tačke, jer je u obilasku nema (K2).

## Opterećenje po stranici

| Stranica (broj linija šablona) | Glavni posao | Šta mu konkuriše | Šta odložiti |
|---|---|---|---|
| `create-tour` (479) | objaviti turu | četiri dela, pregled i spisak uslova; na ≤64rem spisak i dugmad (`:425-455`) dolaze posle svega | ništa; dugmad podići na telefonu |
| `profile` (447) | videti osobu | zahtevi, četiri kartice ljudi, blogovi | redosled je dobar |
| `games-home` (428) | početi igru | nedeljni i mesečni izazov, tri kartice, pravilo, skrivena mapa | vidi K13 |
| `my-progress` (379) | dokle sam stigao | ciljevi, istorija titula, XP-a i ciljeva, statistika; nov korisnik vidi više praznih stanja zaredom | istorije sakriti dok su prazne |
| `key-points` (375) | izmeniti tačke | status, prevoz, probni period | vidi K14 |
| `chronicle-timeline` (356) | čitati hroniku | malo; veći deo šablona su stanja | ništa |
| `cart-page` (352) | platiti | kupon, poklon kartica, zbir, stanje novčanika | dobro: kupon je sklopljen |
| `club-members` (301) | članovi | zahtevi i pozivanje, samo za vlasnika | ništa |
| `edit-quiz` (296) | pitanja | detalji, mapa i spisak uslova sa strane | ništa; spisak uslova pomaže |
| `gift-cards` (289) | iskoristiti karticu | kupovina i poslate kartice | dobro: obrazac se otvara na klik |

## Šta je dobro

1. **Stanja stranica.** Učitavanje, prazno i greška rade po istom obrascu u pročitanim šablonima, a 401, 403 i 404 imaju svoj tekst i sledeći korak.
2. **Spisak uslova pre objave.** Kod ture vodi do polja koje nedostaje, a kod kviza pokazuje šta fali.
3. **Oporavak od „nemaš poziciju“.** Stranica kupljene ture nudi mapu na licu mesta, a kartica igre je otvara jednim klikom (`game-card.html:39-41`).
4. **Nepovratne radnje uglavnom kažu posledicu:** kupovina („This cannot be undone“, `cart-page.html:300`), arhiviranje bloga, napuštanje ture (`active-tour.html:149`).
5. **Osnova za telefon je dobra.** Nema vodoravnog prelivanja na 320 i 375 px na 20 ruta (izmerio koordinator uživo), donja traka ima rezervisan prostor (`app/app.scss:3-5`), prozor za uplatu ne prelazi visinu ekrana, a savet za tastaturu u kvizu se krije na dodirnim uređajima (`play-quiz.scss:194`).

## Razmotreno i odbačeno

- Prelivanje na uskom ekranu: fiksne širine u nekim mrežama su izgledale sumnjivo, ali merenje uživo ga nije našlo.
- Stranice `/map` i `/images` imaju tehničke tekstove, ali do njih nije nađen nijedan link.
- Tabele na telefonu: jedina je u keševima i ima svoj okvir za listanje.
- Statusi „Draft“, „Published“, „Owner“, kao i „City“ i „Country“, dolaze sa servera, ali su obične reči.
- Osam različitih granica širine (34 do 64rem) je pitanje održavanja; nije nađen scenario u kome smeta korisniku.

## Šta nije moglo da se proveri

- Ponašanje prsta na mapi (K7) i kako izgleda treperenje rute (K1).
- Koliko ekrana telefona zajedno uzimaju zaglavlje i donja traka, i širina poruke na mapi (`location-map.scss:22` joj na uskoj mapi ostavlja malo mesta).
- Prelivanje sa dugim nazivima i punim spiskovima; merenje je rađeno sa malo podataka.
- Šta radi tajmer od 10 s kada se telefon zaključa ili je kartica u pozadini.
- Vremenska zona servera na kom se aplikacija izvršava (K10).
- Koliko se često poruke sa GUID-ovima zaista pojave.
- Brojevi koraka nisu provereni sa stvarnim korisnicima.
