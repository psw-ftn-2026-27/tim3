# Sekcija 1: Navigacija, pronalaženje i uloge

Metod: statičko čitanje svih `*.routes.ts`, svih `routerLink` / `router.navigate` poziva, stranica u ključnim tokovima i svih `[Authorize]` atributa. Aplikacija nije pokretana. Putanje su od korena repozitorijuma; `F/` = `frontend/src/app/`, `B/` = `backend/Modules/`.

## Zaključak

Nijedan statički napisan link ne vodi na nepostojeću rutu, a skoro svaka stranica ima link nazad i dugme koje odgovara uzroku greške. Problemi su na prelazima: prijava uvek vraća na početnu, istekla sesija izgleda kao kvar servera, a završetak ture, poruke i blog ne vode na sledeći logičan korak.

## Pregled nalaza

| ID | Nalaz | Težina | Sigurnost | Tok |
|---|---|---|---|---|
| N1 | Istekla sesija: početna glumi prijavljenog korisnika i tvrdi da je server pokvaren | 3 | potvrđeno u kodu | svi |
| N2 | Prijava i registracija uvek vode na početnu, ne na započeto | 3 | potvrđeno u kodu; prijava i uživo (koordinator) | T1, T2 |
| N3 | Gost ne može da vidi nijednu turu, a početna ga poziva da bira | 3 | potvrđeno u kodu | T1 |
| N4 | Spisak nudi samo 20 najnovijih tura; ostale se ne mogu naći | 3 | potvrđeno u kodu | T1, T2, T5 |
| N5 | Privatna poruka nema prijemno sanduče ni obaveštenje | 3 | potvrđeno u kodu | T6 |
| N6 | Blog ne kaže ko ga je napisao, pa autor ne može da se zaprati | 3 | potvrđeno u kodu | T6 |
| N7 | Istek sesije usred forme: poruka ne kaže da se treba prijaviti | 3 | potvrđeno u kodu | T2, T4, T6 |
| N8 | Kraj ture ne vodi ni na ocenu ni na blog o toj turi | 2 | potvrđeno u kodu | T3 |
| N9 | Napušten aktivan društveni izazov nema „Continue" | 2 | potvrđeno u kodu | T5 |
| N10 | Povratak iz društvenog izazova otvara karticu kvizova | 2 | potvrđeno u kodu | T5 |
| N11 | Filteri, strana i kartica se gube na Back | 2 | potvrđeno (skrol: videti na ekranu) | T1, T5, T6 |
| N12 | Nedostaje EC: „Open my wallet" vodi u ćorsokak | 2 | potvrđeno u kodu | T2 |
| N13 | Administrator vidi „My blogs" i „Create blog", a server ga odbija | 2 | potvrđeno u kodu | T7 |
| N14 | Chat društvenog izazova dostupan je samo administratoru | 2 | potvrđeno u kodu | T5 |
| N15 | U paketu, korpi, probi i novčaniku glavni meni ne pokazuje gde si | 2 | verovatno | T2 |
| N16 | Razvojne stranice `/images` i `/map` su javne siročad | 1 | potvrđeno u kodu | - |

## Nalazi

### N1. Istekla sesija: početna glumi prijavljenog korisnika i tvrdi da je server pokvaren
- **Težina 3, potvrđeno u kodu. Vlasnik: platforma.**
- **Dokaz:** `F/core/auth/auth.ts:18-31` čita token, ali ne gleda `exp`; `auth.ts:40,43-44` token iz `localStorage` zato važi kao prijava i posle isteka. `F/core/home/home.html:1-5` tada bira dashboard. `F/core/home/dashboard/dashboard.html:120-127` i `153-160` na svaku grešku, i na 401, kažu „Something went wrong on our side" i nude samo „Try again". `dashboard.html:18-19`: kada aktivna tura ne može da se učita, piše „No tour in progress". `F/core/header/header.html:28,67-90`: „Log in" se ne prikazuje dok `auth.user()` postoji.
- **Trajanje tokena:** 60 min u razvoju (`backend/Host.Api/appsettings.Development.json:12`), 360 min u osnovnoj konfiguraciji (`backend/Host.Api/appsettings.json:19`).
- **Scenario:** Istraživač sutradan otvori sajt. Vidi „Good morning, ana", „No tour in progress" iako je na turi, i dve greške servera. „Try again" ne može da uspe.
- **Posledica:** Pogrešno razume stanje i na toj stranici nema link za prijavu. Zaobilaznica: Log out, ili druga stranica koja prepoznaje 401.
- **Pokušaj obaranja:** jedina dva interceptora (`F/core/auth/auth-interceptor.ts`, `F/core/header/status-interceptor.ts`) ne obrađuju 401. Ostale stranice uglavnom imaju granu za 401; dashboard nema.
- **Najmanja izmena:** u `decodeUser` vratiti `null` kada je `payload.exp * 1000 <= Date.now()`. To pokriva ponovno otvaranje aplikacije. Za istek dok je otvorena, dodati granu 401 sa „Log in" u dve sekcije dashboarda.

### N2. Prijava i registracija uvek vode na početnu, ne na započeto
- **Težina 3, potvrđeno u kodu. Vlasnik: platforma.**
- **Dokaz:** `F/core/auth/login/login.ts:39` i `F/core/auth/register/register.ts:34` rade `navigate(['/'])`. Linkovi ka `/login` ne nose adresu, npr. `F/modules/exploration/tour-browsing/tour-preview/tour-preview.html:36`. Pretraga za `returnUrl` u `frontend/src/app` nema pogodaka. Koordinator analize je isto izmerio i uživo: posle prijave korisnik uvek završi na `/`.
- **Scenario:** Gost dobije link ka turi, klikne „Log in", prijavi se i završi na početnoj. Isto važi za `/payment/cart?tourId=...`, pozivnicu za klub i svaku stranicu posle isteka sesije.
- **Posledica:** T1 se prekida na poslednjem koraku; turu mora ponovo da traži, a zbog N4 možda je neće naći.
- **Najmanja izmena:** ne dirati desetine linkova. Pri otvaranju `Login` i `Register` pročitati prethodnu adresu iz `Router` (`lastSuccessfulNavigation()?.finalUrl`, signal koji već koristi `F/shared/analytics/analytics.ts:42`), zapamtiti je u `Auth` ako nije `/login` ni `/register`, pa posle uspeha pozvati `navigateByUrl`. Adresa dolazi iz rutera, pa nema preusmerenja na tuđ sajt. Čitanje rutera na još jednom mestu je platformska odluka; trenutak čitanja treba proveriti pokretanjem.

### N3. Gost ne može da vidi nijednu turu, a početna ga poziva da bira
- **Težina 3, potvrđeno u kodu. Vlasnici: platforma (početna), exploration (spisak i server).**
- **Dokaz:** `F/core/home/landing/landing.html:46-54` nudi osam vrsta dana; svaka pločica vodi na isto `/exploration` (red 49), bez izbora. `B/Exploration/Exploration.Api/TourBrowsingController.cs:12` traži prijavu za ceo kontroler. `F/modules/exploration/tour-browsing/tour-list/tour-list.html:3-76` gostu ipak crta pretragu i filtere, a ispod `:87-94` „Log in to see tours", bez „Register".
- **Scenario:** Gost klikne „Between vineyards", dobije praznu pretragu i zahtev za prijavu. Izbor vinograda je izgubljen.
- **Posledica:** Tok T1 (spisak, pregled, pa registracija) gost ne može da prođe: mora da se registruje pre nego što vidi ijednu turu.
- **Ograda:** zaključavanje može biti namerno; u pročitanim uputstvima nije opisano. Otvaranje pregleda gostima je odluka tima.
- **Najmanja izmena:** u karticu za 401 dodati „Create a free account", sakriti pretragu i filtere na 401, a pločice na početnoj voditi na `/register` ili ih prikazati kao slike bez linka.

### N4. Spisak nudi samo 20 najnovijih tura; ostale se ne mogu naći
- **Težina 3 (kada ima više od 20 stavki), potvrđeno u kodu. Vlasnici: exploration, games, social.**
- **Dokaz:** `F/modules/exploration/tour-browsing/tour-list/tour-list.ts:28` traži `page=1&pageSize=20`; pretraga, teme i sortiranje rade samo nad tim (`tour-list.ts:32-34` i `visibleTours`). `tour-list.html:142-144` ispisuje broj učitanih kao da je ukupan, a straničenja nema. Server vraća najnovije prvo (`B/Exploration/Exploration.Infrastructure/Persistence/Tours/TourReadRepository.cs:133-135`).
- **Isti obrazac:** kvizovi i društveni izazovi (`F/modules/games/games-home/games-home.ts:84,116`; izazovi mesta na istoj stranici imaju strane), blogovi o turi (`F/modules/social/blog-reading/tour-blogs/tour-blogs.ts:18`), obaveštenja (`F/core/notifications/notifications.ts:29`) i chat (`F/core/chat/chat.ts:57`, starije od 20 poruka se ne može otvoriti).
- **Scenario:** Postoji 35 tura. Istraživač traži po tačnom imenu turu objavljenu pre dva meseca i dobija „No tours match these filters". „Lowest price" ne daje najjeftiniju turu.
- **Posledica:** Korisnik zaključi da tura ne postoji, a autor starije ture gubi kupce.
- **Najmanja izmena:** tražiti `pageSize=100` (najviše što server daje, već korišćeno u `tour-list.ts:38`) i, kada je `totalCount` veći od broja učitanih, napisati „Showing the 100 newest of N". Trajno rešenje je pretraga na serveru.

### N5. Privatna poruka nema prijemno sanduče ni obaveštenje
- **Težina 3, potvrđeno u kodu. Vlasnik: platforma (Chats, obaveštenja), social (ulaz).**
- **Dokaz:** jedini linkovi ka `/chat/users/...` su u `F/modules/social/follow-management/profile/profile.html:159,220,397` (pratioci, praćeni, pretraga). `B/Chats/Chats/Core/ChatMessaging/ChatMessagingService.cs:22-33` sačuva poruku i ne šalje obaveštenje; obaveštenja se šalju samo za utišavanje (`B/Chats/Chats/Core/ChatModeration/ChatModerationService.cs:60-84`). Endpoint za spisak razgovora ne postoji (`B/Chats/Chats/Api/ChatMessagingController.cs`).
- **Scenario:** Ana nađe Marka pretragom i pošalje „Hoćeš na turu u subotu?". Marko se prijavi, a zvonce je prazno. Poruku vidi samo ako sam potraži Anu i otvori razgovor.
- **Posledica:** Poruke ostaju nepročitane, a pošiljalac to ne zna.
- **Srodno:** ni zahtev za praćenje, ni pozivnica u klub, ni poklon kartica ne šalju obaveštenje; Chats je jedini modul koji poziva `INotificationsApi`.
- **Najmanja izmena:** iz `SendMessageAsync` za razgovor dva korisnika poslati obaveštenje primaocu sa linkom koji `ChatPageLink` već pravi. Frontend se ne menja. Spisak razgovora je zasebna funkcija.

### N6. Blog ne kaže ko ga je napisao, pa autor ne može da se zaprati
- **Težina 3, potvrđeno u kodu. Vlasnik: social.**
- **Dokaz:** `F/modules/social/blog-reading/blog-detail/blog-detail.html:52-63` prikazuje naslov, datum i vreme čitanja, bez autora; ni kartica ga nema (`F/modules/social/blog-reading/blog-card/blog-card.html:15-35`). `BlogDto` nosi samo `authorId` (`F/modules/social/api/social-api-types.ts:17-31`). Prazan spisak praćenih kaže „Follow people whose blogs you want to read" (`profile.html:204-205`), a pretraga traži korisničko ime.
- **Scenario:** Istraživaču se dopadne blog i želi da prati autora. Imena nema, pa nema šta da ukuca u „Find people".
- **Posledica:** Veza čitanje, praćenje, „From people you follow" je prekinuta. Zaobilaznica postoji samo ako je autor komentarisao svoj blog, jer komentari imaju ime.
- **Najmanja izmena:** dodati `authorDisplayName` u `BlogDto` (kao u `CommentDto`), ispisati ga pored datuma i dodati link ka `/social/users`. Menja DTO na obe strane.

### N7. Istek sesije usred forme: poruka ne kaže da se treba prijaviti
- **Težina 3, potvrđeno u kodu. Vlasnik: platforma.**
- **Dokaz:** `F/shared/util/server-message.ts:4-12` vraća rezervni tekst kada odgovor nema `title`. JWT konfiguracija ne dodaje telo na 401 (`backend/Host.Api/Program.cs:50-74`). Zato `F/modules/social/blog-authoring/create-blog/create-blog.ts:179` prikazuje „Could not create the blog.", a `F/core/header/cart-preview/cart-preview.ts:128` „Could not complete the purchase."
- **Scenario:** Autor piše blog 70 minuta i klikne objavljivanje. Dobije „Could not create the blog." i pokušava ponovo bez uspeha.
- **Posledica:** Ne zna uzrok. Ako pogodi i ode na prijavu, tekst nestaje: `create-blog` nema čuvanje ni pitanje pre odlaska, a N2 ga vraća na početnu.
- **Najmanja izmena:** u `serverMessage` za status 401 vratiti „Your session has expired. Copy your work, then log in again." Jedna izmena pokriva sve komande koje koriste tu funkciju. `commandFailure` u `F/modules/games/quiz-playing/quiz-playing.ts:15-18` 401 obrađuje odvojeno i treba mu ista grana.

### N8. Kraj ture ne vodi ni na ocenu ni na blog o toj turi
- **Težina 2, potvrđeno u kodu. Vlasnik: exploration, uz social za blog.**
- **Dokaz:** `F/modules/exploration/tour-executing/tour-execution/tour-execution.html:100-105` nudi „Find the next tour" i „Write a blog about it", ali drugi link ide na prazno `/social/create`. `create-blog.ts:24-56` nema ulaz za turu. Ocena se piše samo na `purchased-tour-details.html` (dugme „Write a review"), a završna stranica na nju ne vodi. `TourExecutionDto` nema `tourId` (`F/modules/exploration/api/exploration-api-types.ts:160-165`).
- **Scenario:** Istraživač završi turu i klikne „Write a blog about it". Mora ponovo da ukuca ime ture i izabere je iz spiska.
- **Posledica:** Manje ocena i blogova bez veze sa turom, baš kada je korisnik najspremniji da ih napiše.
- **Najmanja izmena:** dodati `tourId` u `TourExecutionDto` i dugme „Rate this tour" ka `/exploration/purchased/:id` (samo ako je tura kupljena, ne na probi). Za blog preneti ime ture kroz query parametar kojim `create-blog` popuni pretragu; to je dogovor dva tima.

### N9. Napušten aktivan društveni izazov nema „Continue"
- **Težina 2, potvrđeno u kodu. Vlasnik: games.**
- **Dokaz:** kviz i izazov mesta šalju `continueLink` (`F/modules/games/games-home/games-home.html:235-237,384-388`), a društveni uvek „Activate" (`:316`). `PublishedSocialChallengeDto` nema stanje istraživača (`F/modules/games/api/games-api-types.ts:217-226`). Ponovna aktivacija proverava period, svežinu položaja i krug (`B/Games/Games.Domain/SocialChallengeExecutions/SocialChallengePlay.cs`, `EnsureCanActivate`), dok je započeto okupljanje smelo da se završi i posle perioda (komentar iznad `Report`).
- **Scenario:** Istraživač čeka ostale, otvori turu pa se vrati u Games. Na kartici piše „Activate". Ako je period upravo prošao, dobija odbijenicu iako okupljanje još traje.
- **Posledica:** Misli da je izgubio mesto. Zaobilaznica je Back u pregledaču. U lancu tematskog izazova „Continue" postoji.
- **Najmanja izmena:** dodati u DTO oznaku da je istraživač u aktivnom izvršavanju i proslediti `continueLink` kao za kviz.

### N10. Povratak iz društvenog izazova otvara karticu kvizova
- **Težina 2, potvrđeno u kodu. Vlasnik: games.**
- **Dokaz:** `F/modules/games/social-challenge-playing/play-social-challenge/play-social-challenge.html:8,42,112,133,151` „Back to challenges" vodi na `/games`, a ta ruta otvara kvizove (`F/modules/games/games.routes.ts`, `path: ''`, `startTab: 'quizzes'`). Izazovi mesta imaju svoju rutu `location-challenges/play`.
- **Scenario:** Izazov istekne, poruka kaže da ga ponovo aktivira, a „Back to challenges" prikaže kvizove.
- **Najmanja izmena:** dodati `{ path: 'challenges/play', component: GamesHome, data: { startTab: 'social' } }` i na nju usmeriti pet linkova. Obrazac već postoji u istom fajlu.

### N11. Filteri, strana i kartica se gube na Back
- **Težina 2. Gubitak filtera potvrđen u kodu; ponašanje skrola treba videti na ekranu. Vlasnik: svaki modul za svoj spisak.**
- **Dokaz:** stanje živi u stranici i nestaje sa njom: `F/modules/exploration/tour-browsing/tour-list/tour-list.ts` (`model`), `F/modules/social/blog-reading/blog-list/blog-list.ts:29,42-44`, `F/modules/payment/bundle-catalog/bundle-list/bundle-list.ts:33,36`, `F/modules/games/games-home/games-home.ts:56,146`, `F/modules/social/follow-management/profile/profile.ts:41-43`. `F/app.config.ts` obećava da Back vraća na isto mesto, ali se podaci tada tek učitavaju, pa vraćanje skrola verovatno promaši.
- **Scenario:** Istraživač izabere „Easy", „Up to 2 hours" i najnižu cenu, otvori turu i vrati se. Svi filteri su poništeni, i tako za svaku turu koju poredi.
- **Najmanja izmena:** početi od spiska tura: model filtera premestiti u postojeći servis grupe `tour-browsing.ts`. Pravilo „State that outlives a page lives in a service" to dozvoljava. „Clear filters" već postoji.

### N12. Nedostaje EC: „Open my wallet" vodi u ćorsokak
- **Težina 2, potvrđeno u kodu. Vlasnici: platforma (pregled korpe), payment (novčanik).**
- **Dokaz:** `F/core/header/cart-preview/cart-preview.html:135-137` kaže koliko EC nedostaje i kao glavno dugme nudi „Open my wallet". Novčanik istraživača nema dopunu ni objašnjenje; jedina radnja je „Find your next tour" (`F/modules/payment/own-wallet/balance-card/balance-card.html:7-9`). Uplatu radi samo administrator (`B/Payment/Payment.Api/AdminWalletController.cs:12`). Nov korisnik ima 0 EC (`B/Payment/Payment.Application/OwnWallet/OwnWalletQueries.cs:21-22`).
- **Scenario:** Nov istraživač doda turu od 200 EC, otvori novčanik i vidi 0 EC i poziv da nađe sledeću turu.
- **Pokušaj obaranja:** puna korpa objašnjava (`F/modules/payment/shopping-cart/cart-page/cart-page.html:280-284`), ali ovaj put je zaobilazi.
- **Najmanja izmena:** istu rečenicu „An administrator can add funds to your wallet." dodati u `cart-preview` i `balance-card`.

### N13. Administrator vidi „My blogs" i „Create blog", a server ga odbija
- **Težina 2, potvrđeno u kodu. Vlasnici: platforma (meni), social (spisak).**
- **Dokaz:** `F/core/header/header.ts:179-184` prikazuje „My blogs" svakom prijavljenom (`shown: loggedIn`); `B/Social/Social.Api/BlogAuthoringController.cs:11` dozvoljava samo ulogu `explorer`. `F/modules/social/blog-authoring/my-blogs/my-blogs.html:6` nudi „Create blog" i iznad poruke 403. `F/modules/social/blog-reading/blog-list/blog-list.html:51,57-60` na praznom spisku proverava prijavu, a ne ulogu, iako red 10 istog fajla proverava ulogu.
- **Scenario:** Administrator iz praznog spiska klikne „Create blog", napiše tekst i tek pri čuvanju bude odbijen.
- **Najmanja izmena:** `shown: explorer` u `header.ts:182`; `isExplorer()` umesto `auth.isLoggedIn()` u `blog-list.html:51,57`.
- **Obrnuto (dozvoljeno, a skriveno):** katalog paketa server dozvoljava svakom prijavljenom (`B/Payment/Payment.Api/BundleCatalogController.cs:12`), a meni ga prikazuje samo istraživaču (`header.ts:75`). Sitno.

### N14. Chat društvenog izazova dostupan je samo administratoru
- **Težina 2, potvrđeno u kodu. Vlasnik: games.**
- **Dokaz:** jedini link ka `/chat/challenges/:id` je na administratorskom spisku (`F/modules/games/social-challenge-authoring/social-challenge-list/social-challenge-list.html:181`). Server ga dozvoljava svakom prijavljenom (`B/Chats/Chats/Api/ChatMessagingController.cs:12,39-52`). Povratak iz tog chata vodi na administratorsku stranicu `/games/challenges` (`F/core/chat/chat.ts:49-51`).
- **Scenario:** Istraživač na stranici izazova vidi „1 / 4 active" i nema gde da pozove ostale, iako chat postoji.
- **Najmanja izmena:** link „Chat about this challenge" na `play-social-challenge.html`. U `chat.ts` povratak izabrati po ulozi, a za istraživača koristiti rutu iz N10.

### N15. U paketu, korpi, probi i novčaniku glavni meni ne pokazuje gde si
- **Težina 2, verovatno (izvedeno iz CSS-a i pravila rutera). Vlasnik: platforma.**
- **Dokaz:** red modula se vidi kada je glavni link aktivan ili kada je aktivan neki link u redu (`F/core/header/header.scss:151-156`). „Bundles" je aktivan samo na tačnoj adresi (`F/core/header/header.ts:72-76`, `exact: true`), a adrese pod `/payment` ne pripadaju nijednom glavnom linku (`header.ts:28-48`).
- **Scenario:** Istraživač iz Tours otvori Bundles, pa jedan paket: red sa stranicama Tours nestaje i ništa u meniju nije označeno. Isto važi za korpu i probu.
- **Ublaženje:** paket i proba imaju link nazad; novčanik ima svoje kartice.
- **Najmanja izmena:** ne stavljati samo `exact: false`, jer bi tada „Bundles" bio označen i na „My bundles" i „Purchased bundles". Za `/payment/bundles/:id`, `/payment/cart` i `/payment/trial` prikazati red Tours bez označene stavke, kao na pregledu ture.

### N16. Razvojne stranice `/images` i `/map` su javne siročad
- **Težina 1, potvrđeno u kodu. Vlasnik: platforma.**
- **Dokaz:** `F/core/app.routes.ts:17-18`; nijedan link ne vodi na njih. `F/core/map/map.html` je probna tabla komponente mape („No limit", „At most 5", „Pick a pin").
- **Posledica:** Ko pogodi adresu vidi nedovršenu stranicu. Bez uticaja na tokove.
- **Najmanja izmena:** ukloniti ih iz ruta kada timu više ne trebaju kao primer.

## Mapa ruta i ulaza

| Rute | Ulaz | Ocena |
|---|---|---|
| `/`, `/login`, `/register`, `/notifications`, `/notifications/settings` | zaglavlje, kartice za 401, stranica obaveštenja | u redu |
| `/admin/caches` | samo kartica na početnoj administratora | u redu, jedan ulaz |
| `/images`, `/map` | nijedan | siročad (N16) |
| `/chat/tours/:id` | pregled ture, kupljena tura, obaveštenje o utišavanju | u redu |
| `/chat/challenges/:id` | administratorski spisak, obaveštenje o utišavanju | N14 |
| `/chat/users/:a/:b` | samo profil, obaveštenje o utišavanju | N5 |
| `/exploration`, `/tours/:id`, `/mine`, `/create`, `/purchased`, `/purchased/:id` | meni, kartice, korpa, novčanik | u redu |
| `/exploration/mine/:id/edit`, `/mine/:id/key-points` | My tours, pregled svoje ture | u redu |
| `/exploration/active` | početna, My trips, stranice ture | u redu |
| `/exploration/executions/:id` | samo automatski, na kraju ture | nema istorije završenih tura |
| `/exploration/:id` | nijedan (dupli put ka pregledu) | bezopasno |
| `/games`, `/games/progress`, `/games/*/play` | meni, kartice, početna | N9, N10 |
| `/games/quizzes`, `/challenges`, `/location-challenges`, `/thematic-challenges` sa pravljenjem i izmenom | meni administratora | u redu |
| `/social`, `/mine`, `/create`, `/clubs/...`, `/profile`, `/tours/:id`, `/:id`, `/:id/edit` | meni, kartice, zaglavlje kluba | N13 |
| `/social/users` | samo povratak iz chata | u redu, ista stranica kao profil |
| `/social/clubs/invitations` | nijedan | bezopasno, isti spisak klubova |
| `/payment`, `/gift-cards`, `/bundles/purchased`, `/cart` | zaglavlje, kartice novčanika, My trips | N12, N15 |
| `/payment/bundles`, `/bundles/:id`, `/bundles/manage/...`, `/coupons`, `/trial-analytics` | red Tours | N15 za `/bundles/:id` |
| `/payment/trial?tourId=` | pregled ture | u redu |

Provera zaklanjanja: `:id` stoji poslednji u `exploration.routes.ts` i `social.routes.ts`, `clubs/invitations` je pre `clubs/:id`, a `bundles/manage` i `bundles/purchased` su pre `bundles/:bundleId`. Nijedna ruta nije zaklonjena. Server u obaveštenjima pravi samo tri oblika adrese (`B/Chats/Chats/Core/ChatModeration/ChatModerationService.cs:97-99`) i sva tri postoje.

## Uloge: poređenje sa serverom

| Uloga | Vidi, a ne sme | Sme, a ne vidi |
|---|---|---|
| Gost | pretragu i filtere tura koje ne može da učita (N3) | - |
| Istraživač | ništa nađeno | chat društvenog izazova (N14) |
| Administrator | „My blogs", „Create blog" (N13) | katalog paketa (sitno) |

## Šta je dobro urađeno

1. **Greška nudi pravu radnju.** Skoro svaka stranica razlikuje 401, 403, 404 i ostalo i za svako nudi drugi izlaz, npr. `F/modules/exploration/tour-executing/active-tour/active-tour.html:12-49`. Zato se dashboard (N1) ističe kao izuzetak.
2. **Kupovina ima jasan nastavak.** Račun vodi pravo na kupljenu turu, na My trips ili na pakete, prema sadržaju korpe (`F/modules/payment/shopping-cart/purchase-receipt/purchase-receipt.html:55-67`).
3. **Povratak zna odakle je korisnik došao.** Pregled svoje ture vraća na My tours preko `?from=mine` (`tour-preview.html:4-12`), a kviz i izazovi iz lanca vraćaju na taj tematski izazov.
4. **Aktivna tura se lako nastavlja:** sa početne, iz My trips i sa stranice te ture.
5. **Meni prati ulogu.** Administrator u Games odmah dobija kvizove kojima upravlja, a autorske stranice su odvojene od putničkih (`header.ts:50-205`).

## Šta nije provereno

- Ništa nije pokretano: vraćanje skrola (N11), izgled menija (N15) i trenutak čitanja prethodne adrese (N2) treba potvrditi u pregledaču.
- Ne zna se koliko tura i igara stvarno ima u bazi, pa ni da li se N4 već vidi.
- Nije utvrđeno da li je zatvorenost za goste (N3) svesna odluka.
- Ponašanje naloga sa obe uloge nije ispitano.
