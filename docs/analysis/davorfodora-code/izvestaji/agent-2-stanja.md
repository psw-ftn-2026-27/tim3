# Sekcija 2: povratna informacija i stanje sistema

Metod: statičko čitanje frontenda (sa nekomitovanim izmenama), uz proveru ponašanja u backendu i u izvoru Angular `httpResource`. Ovaj agent nije pokretao aplikaciju; jedino je S1 izmeren uživo, i to merenje je preuzeto od koordinatora. Skraćenica `app/` znači `frontend/src/app/`.

Dve činjenice o `httpResource` na kojima počiva više nalaza (`frontend/node_modules/@angular/core/fesm2022/_resource-chunk.mjs`):
- neuspeo `reload()` briše staru vrednost: `hasValue()` postaje `false`, a `value()` baca izuzetak;
- kada se promeni signal koji zahtev čita, stara vrednost nestaje odmah, a ne tek kad stigne nova.

## Pregled

| ID | Nalaz | Težina | Sigurnost | Tok | Vlasnik |
|---|---|---|---|---|---|
| S1 | Jedan neuspeo upit gasi stranicu aktivne ture i zaustavlja provere | 3 | potvrđeno u kodu i uživo (koordinator) | T3 | exploration |
| S2 | Mapa aktivne ture se na 10 s vraća na početni kadar i ponovo traži rutu | 3 | potvrđeno u kodu | T3 | exploration |
| S3 | Kupovina sa izgubljenim odgovorom završava kao „Your cart is empty" | 3 | potvrđeno u kodu | T2 | payment, platforma |
| S4 | Uplata i poklon kartica traže „Try again" i kad ishod nije poznat | 3 | potvrđeno u kodu | T2, T7 | payment |
| S5 | Liste prećutno staju na 20 stavki, a filter traži samo među njima | 3 | potvrđeno u kodu | T1, T5 | exploration, games, platforma |
| S6 | Čet sakrije sve poruke posle jednog neuspelog osvežavanja | 2 | potvrđeno u kodu; tačan prikaz verovatno | T6 | platforma |
| S7 | Komentar i glas na blogu nemaju stanje „u toku" | 2 | potvrđeno u kodu | T6 | social |
| S8 | Brisanje ili izmena komentara prazni započet nov komentar | 2 | potvrđeno u kodu | T6 | social |
| S9 | Neuspeh pomoćnog upita postaje pogrešna tvrdnja | 2 | potvrđeno u kodu | T1, T2, T3 | platforma, exploration |
| S10 | Obaveštenja uživo ne rade posle registracije ni posle neuspele veze | 2 | potvrđeno u kodu | T1, T6 | platforma |
| S11 | Hronika kluba tokom učitavanja tvrdi da je prazna | 2 | potvrđeno u kodu | T6 | social |
| S12 | Odbijeno pokretanje ture otvara mapu izvan pogleda | 2 | treba videti na ekranu | T3 | exploration |
| S13 | Svaka greška pri otvaranju nacrta glasi „možda ne postoji" | 2 | potvrđeno u kodu | T4 | exploration |
| S14 | Komanda u listi zamenjuje celu listu skeletom | 2 | kod potvrđen; skok treba videti | T5, T7 | games, exploration |
| S15 | Sitni propusti u potvrdi radnje | 1 | potvrđeno u kodu | više | više timova |

## Nalazi

### S1. Jedan neuspeo upit gasi stranicu aktivne ture i zaustavlja provere
- **Težina:** 3. **Sigurnost:** potvrđeno u kodu; koordinator je isto izmerio uživo na `/exploration/active`. **Tok:** T3. **Vlasnik:** exploration.
- **Dokaz:** `app/modules/exploration/tour-executing/active-tour/active-tour.ts:204-221` (`reload()` u `finally`, rani izlaz kad nema vrednosti), `active-tour.html:11` i `:40-48`. Merenje uživo: jedan neuspeo upit zamenjuje celu stranicu karticom greške, a provera na 10 s se ne nastavlja do klika na „Try again".
- **Scenario:** Istraživač hoda i telefon na nekoliko sekundi izgubi signal. Čitanje ture ne uspe. Umesto mape i sledeće stanice vidi „Could not load your active tour".
- **Posledica:** Kad se signal vrati, ništa se ne oporavlja samo. Tajmer i dalje radi, ali `check()` odmah izlazi jer nema vrednosti. Dok istraživač ne klikne „Try again", stanice pored kojih prođe se ne beleže. Otvoreno pitanje „Leave this tour?" takođe nestaje.
- **Pokušaj obaranja:** `checkError` (`active-tour.html:110`) je predviđen za ovo, ali se vidi samo ako provera padne, a čitanje ture uspe.
- **Najmanja izmena:** Preuzeti obrazac koji već postoji u `app/modules/games/social-challenge-playing/play-social-challenge/play-social-challenge.ts:36-47` i `:87-100`. Poslednje stanje se čuva u signalu, tajmer nastavlja, a poruka kaže da je veza prekinuta i da se pokušava ponovo.

### S2. Mapa aktivne ture se na 10 s vraća na početni kadar i ponovo traži rutu
- **Težina:** 3. **Sigurnost:** potvrđeno u kodu; koliko smeta treba videti na ekranu. **Tok:** T3. **Vlasnik:** exploration.
- **Dokaz:** `active-tour.ts:79-89` (nov niz posle svakog čitanja), `app/shared/map/location-map/location-map.ts:290-303` (poređenje po referenci), `:201-203` i `:324` (`fitBounds`), `:119-131` (nov zahtev za rutu).
- **Scenario:** Istraživač uveća mapu da nađe prolaz do stanice. Posle najviše 10 sekundi mapa se vrati na kadar koji obuhvata njegovu poziciju i stanicu. Linija rute nestane dok se ista ruta ponovo ne učita.
- **Posledica:** Mapa se ne može mirno pregledati tokom hodanja, a to je glavna alatka na toj stranici. Isto ometa i klik kojim se postavlja pozicija.
- **Pokušaj obaranja:** `keepsView` postoji da sačuva pogled, ali posle svakog čitanja dobija nov niz, pa uslov nije ispunjen.
- **Najmanja izmena:** U `active-tour.ts` izdvojiti širinu i dužinu sledeće stanice u dva `computed` broja i iz njih graditi `locations`. Broj koji se nije promenio ne pokreće novo računanje, pa niz ostaje isti.

### S3. Kupovina sa izgubljenim odgovorom završava kao „Your cart is empty"
- **Težina:** 3. **Sigurnost:** potvrđeno u kodu. **Tok:** T2. **Vlasnik:** payment (stranica), platforma (pregled u zaglavlju).
- **Dokaz:** `app/modules/payment/shopping-cart/cart-page/cart-page.ts:357-371`; `cart-page.html:140-152` i `:292-294`; `app/core/header/cart-preview/cart-preview.ts:127-129`; `cart-preview.html:62-69` i `:127-129`.
- **Scenario:** Istraživač potvrdi kupovinu. Server je izvrši, ali odgovor ne stigne. Stranica zapamti grešku i ponovo učita korpu, koja je sada prazna. Greška se crta samo unutar bloka za korpu sa stavkama, pa se ne vidi.
- **Posledica:** Novac je skinut, a korisnik vidi praznu korpu i poziv da pregleda ture. Nema ni potvrde ni objašnjenja. Tura jeste u „My trips", ali ga niko tamo ne šalje. U pregledu u zaglavlju piše „Nothing here yet".
- **Pokušaj obaranja:** Dvostruka naplata nije moguća, jer je korpa ispražnjena, a server proverava viđeni iznos. Zato težina nije 4.
- **Najmanja izmena:** `checkoutError` prikazati iznad oba bloka. Kad odgovor nije 4xx, tekst treba da glasi „We could not confirm the purchase. Check My trips before you buy again.", sa vezom ka „My trips".

### S4. Uplata i poklon kartica traže „Try again" i kad ishod nije poznat
- **Težina:** 3 (retko, ali se radi o novcu). **Sigurnost:** potvrđeno u kodu. **Tok:** T2, T7. **Vlasnik:** payment.
- **Dokaz:** `app/modules/payment/own-wallet/payment-home/payment-home.ts:240-241`; `app/modules/payment/gift-card-purchasing/gift-cards/gift-cards.ts:30`, `:224-226` i `:232-243`. Backend nema zaštitu od ponavljanja: `backend/Modules/Payment/Payment.Application/AdminWallet/AdminWalletService.cs` i `GiftCardPurchasing/GiftCardPurchasingService.cs`.
- **Scenario:** Server izvrši uplatu ili kupovinu kartice, a odgovor se izgubi. Poruka kaže da nije uspelo i traži novi pokušaj. Stanje novčanika i lista kartica se ne osvežavaju. Korisnik klikne ponovo.
- **Posledica:** Dve uplate ili dve kartice. Uplata se može stornirati u roku od 24 h, a kartica ne može.
- **Uz to:** svaki odgovor 400 pri kupovini kartice prikazuje se kao „Your wallet balance changed…" (`gift-cards.ts:237-241`), iako server može odbiti i iz drugog razloga.
- **Najmanja izmena:** Kad greška nije 4xx, osvežiti novčanik i listu i napisati „We could not confirm this. Check the list before you try again.". Za 400 prikazati poruku servera kroz `serverMessage`.

### S5. Liste prećutno staju na 20 stavki, a filter traži samo među njima
- **Težina:** 3. **Sigurnost:** potvrđeno u kodu. **Tok:** T1, T2, T5. **Vlasnik:** exploration, games, platforma.
- **Dokaz:** `app/modules/exploration/tour-browsing/tour-list/tour-list.ts:27-29` i `:84-94`; `tour-list.html:106-109` i `:142-144`; `app/modules/games/games-home/games-home.ts:83-85`, `:103-105` i `:115-117`; `app/core/chat/chat.ts:56-58`; `app/core/notifications/notifications.ts:27-30`.
- **Scenario:** Objavljeno je 35 tura. Gost traži po imenu turu koja je starija od 20 najnovijih i dobija „No tours match these filters". Bez filtera piše „20 tours".
- **Posledica:** Korisnik zaključi da tura ne postoji. U igrama je i broj završenih kvizova računat samo na prvih 20.
- **Pokušaj obaranja:** `totalCount` stiže sa servera, ali ga ove stranice ne koriste. Blogovi i klubovi imaju stranice; tamo pretraga radi samo na učitanoj strani, a to piše samo u `aria-label`.
- **Najmanja izmena:** Dodati straničenje kakvo već imaju kupljene ture i napisati „20 of 35 tours". Kada filter ne nađe ništa, a ima još strana, poruka to treba da kaže.
- **Napomena:** moguće preklapanje sa sekcijom 1.

### S6. Čet sakrije sve poruke posle jednog neuspelog osvežavanja
- **Težina:** 2. **Sigurnost:** kod potvrđen; tačan izgled verovatno. **Tok:** T6. **Vlasnik:** platforma.
- **Dokaz:** `app/core/chat/chat.ts:61-72` (`value()` bez `hasValue()`), `:83-90` (osvežavanje na nekoliko sekundi); `chat.html:42-56`, `:58` i `:79`.
- **Scenario:** Korisnik čita razgovor i jedno osvežavanje padne. Lista nestane i piše „Could not load the messages. Try again.". Uz to `viewerIsPrivileged()` i `viewerIsMuted()` čitaju vrednost neuspelog zahteva, pa šablon baca izuzetak.
- **Posledica:** Razgovor nestaje i vraća se pri slaboj vezi. Ako je sesija istekla, ista poruka stoji stalno i niko ne nudi prijavu.
- **Najmanja izmena:** Čuvati poslednje poruke u signalu, kao u S1, čitati ostalo uz `hasValue()` i dodati granu za 401 sa vezom „Log in".

### S7. Komentar i glas na blogu nemaju stanje „u toku"
- **Težina:** 2. **Sigurnost:** potvrđeno u kodu. **Tok:** T6. **Vlasnik:** social.
- **Dokaz:** `app/modules/social/blog-reading/blog-detail/blog-detail.ts:75-125`; `blog-detail.html:99-128` i `:161-163`; `app/modules/social/blog-reading/blog-comments/blog-comments.html:34`, `:53` i `:88-90`; `CastVote` u `backend/Modules/Social/Social.Domain/Blogs/Blog.cs:129`.
- **Scenario:** Veza je spora i korisnik dvaput klikne „Comment": komentar se objavi dvaput. Ako dvaput klikne strelicu za glas, drugi zahtev poništi prvi, jer server isti glas tretira kao povlačenje.
- **Posledica:** Dupli komentar ili glas koji se nije upisao, bez ikakve poruke. Greška glasa se crta u drugom bloku, a ne pored strelica.
- **Najmanja izmena:** Signal `pending` u `blog-detail.ts`, `[disabled]` na dugmadima i ulaz `pending` u `app-blog-comments`. Poruku o glasu premestiti u `.rail`.

### S8. Brisanje ili izmena komentara prazni započet nov komentar
- **Težina:** 2. **Sigurnost:** potvrđeno u kodu. **Tok:** T6. **Vlasnik:** social.
- **Dokaz:** `blog-detail.ts:93` i `:107` (isti brojač za sve komande), `blog-comments.ts:101-110`.
- **Scenario:** Korisnik napiše duži komentar, primeti grešku u svom prethodnom komentaru i obriše ga pre slanja. Polje za nov komentar se isprazni. Isto važi za započetu izmenu drugog komentara.
- **Posledica:** Otkucan tekst je izgubljen.
- **Najmanja izmena:** Povećavati `commentsSaved` samo u `add`. Formu za izmenu zatvarati samo posle uspešne izmene tog komentara.

### S9. Neuspeh pomoćnog upita postaje pogrešna tvrdnja
- **Težina:** 2. **Sigurnost:** potvrđeno u kodu. **Tok:** T1, T2, T3. **Vlasnik:** platforma, exploration.
- **Dokaz i scenario:**
  - `app/core/home/dashboard/dashboard.ts:38-44` i `dashboard.html:18-23`: dok se aktivna tura učitava, i kad čitanje padne, početna tvrdi „No tour in progress". Istraživač usred ture može da pomisli da je izgubio napredak.
  - `app/modules/exploration/tour-browsing/tour-list/tour-list.ts:37-54` i `tour-preview/tour-preview.ts:75-82` sa `tour-preview.html:121-132`: kad čitanje kupljenih tura padne, kupljena tura se nudi sa „Add to cart".
  - `app/modules/exploration/tour-browsing/purchased-tour-details/purchased-tour-details.ts:63-68`: isto za „Start tour" umesto „Continue tour".
- **Posledica:** Korisnik pogrešno razume stanje. Šteta je ograničena, jer server ima pravilo protiv ponovne kupovine („You already own this tour.") i odbija drugo pokretanje.
- **Najmanja izmena:** Rečenicu „No tour in progress" prikazati samo kad je status 404. Kod kupljenih tura, kad zahtev padne, ne nuditi kupovinu nego kratku poruku sa „Try again".

### S10. Obaveštenja uživo ne rade posle registracije ni posle neuspele veze
- **Težina:** 2. **Sigurnost:** potvrđeno u kodu. **Tok:** T1, T6. **Vlasnik:** platforma.
- **Dokaz:** `app/core/auth/register/register.ts:28-40` prema `app/core/auth/login/login.ts:36-38`; `app/core/notifications/unread-notifications.ts:43-46` i `:62-66`.
- **Scenario:** Nov korisnik se registruje i ostane u aplikaciji. Veza za obaveštenja se ne otvori, pa zvonce miruje do osvežavanja stranice. Isto se dešava ako prvo povezivanje padne, ili ako SignalR potroši svoje pokušaje. Polje `connection` tada ostaje popunjeno, pa sledeći `connect()` odmah izlazi.
- **Posledica:** Propušten poziv u klub ili zahtev za praćenje, bez znaka da nešto ne radi.
- **Najmanja izmena:** Dodati ista dva poziva u `register.ts`. U `catch` grani i u `onclose` vratiti `connection` na `null`.

### S11. Hronika kluba tokom učitavanja tvrdi da je prazna
- **Težina:** 2. **Sigurnost:** potvrđeno u kodu. **Tok:** T6. **Vlasnik:** social.
- **Dokaz:** `app/modules/social/club-chronicle/chronicle-timeline/chronicle-timeline.html:18`, `:51`, `:72` i `:107-155`; `chronicle-timeline.ts:49-53`.
- **Scenario:** Član klikne filter za takmičenja. Dok odgovor ne stigne, piše „No competitions recorded yet.", a moderatoru se nudi „Add entry". Prazno stanje se vidi i pri promeni strane, i kad klub stigne pre hronike.
- **Posledica:** Na sporoj vezi korisnik može da ode misleći da unosa nema.
- **Najmanja izmena:** Dodati granu `chronicle.isLoading() && !chronicle.hasValue()` sa porukom „Loading…" ispred praznih stanja.

### S12. Odbijeno pokretanje ture otvara mapu izvan pogleda
- **Težina:** 2. **Sigurnost:** treba videti na ekranu, naročito na telefonu. **Tok:** T3. **Vlasnik:** exploration.
- **Dokaz:** `purchased-tour-details.ts:120-134`; `purchased-tour-details.html:53-61` (mapa) prema `:71-82` (dugme i greška); isto u `tour-preview.html:68-76` i `:100-111`. Pravilo o `focusElement` je u `frontend/AGENTS.md:183-184`.
- **Scenario:** Istraživač prvi put klikne „Start tour". Server odgovori „Set your position on the map first.". Mapa se pojavi iznad, na vrhu stranice, a poruka stoji ispod dugmeta i ne kaže gde je mapa.
- **Posledica:** Prvo pokretanje ture može da traži pogađanje.
- **Najmanja izmena:** Kad se mapa pojavi, pozvati `focusElement` na njenom bloku, po postojećem pravilu.

### S13. Svaka greška pri otvaranju nacrta glasi „možda ne postoji"
- **Težina:** 2. **Sigurnost:** potvrđeno u kodu. **Tok:** T4. **Vlasnik:** exploration.
- **Dokaz:** `app/modules/exploration/tour-authoring/create-tour/create-tour.ts:63-72`; `create-tour.html:8-25`.
- **Scenario:** Autor otvori svoj nacrt dok server kratko ne odgovara. Vidi „It may not exist, or it belongs to another author." i samo dugme „My tours".
- **Posledica:** Autor može da pomisli da je nacrt izgubljen. Nema dugmeta „Try again".
- **Najmanja izmena:** Postojeći tekst ostaviti za 404 i za nacrt koga nema među autorovim turama. Ostalo dobija „Something went wrong on our side" i „Try again", kao u `key-points/key-points.html:47-55`.

### S14. Komanda u listi zamenjuje celu listu skeletom
- **Težina:** 2. **Sigurnost:** zamena je potvrđena u kodu; skok stranice treba videti na ekranu. **Tok:** T5, T7. **Vlasnik:** games, exploration.
- **Dokaz:** `app/modules/games/thematic-challenge-authoring/thematic-challenge-list/thematic-challenge-list.html:76`; `app/modules/games/social-challenge-authoring/social-challenge-list/social-challenge-list.html:16`; `app/modules/games/experience-progress/my-progress/my-progress.html:72`; `app/modules/exploration/tour-browsing/purchased-tour-details/purchased-tour-details.html:128`.
- **Scenario:** Administrator objavi izazov pri dnu liste. Sve kartice nestanu, pojave se četiri siva reda, pa se lista iscrta ispočetka. Poruka o uspehu stoji iznad liste, verovatno van ekrana.
- **Posledica:** Gubi se mesto u listi i ne vidi se šta je promenjeno.
- **Najmanja izmena:** Uslov `isLoading() && !hasValue()`, koji već koristi `app/modules/games/quiz-authoring/edit-quiz/edit-quiz.html:14`.

### S15. Sitni propusti u potvrdi radnje
- **Težina:** 1. **Sigurnost:** potvrđeno u kodu.
- XP u zaglavlju ostaje star na ekranu sa nagradom do promene stranice: `app/core/header/status-interceptor.ts:10` prati samo `/api/payment/`. Izmena: obuhvatiti i komande iz `/api/games/`. Platforma.
- „You reached X" traje do sledeće provere, oko 10 s: `active-tour.ts:119-129` i `:210`. Lista pređenih stanica ostaje tačna. Exploration.
- Dugme samo posivi, bez teksta „Saving…", na primer u četu (`app/core/chat/chat.html:102-108`) i u listama izazova. Više timova.
- Postavljanje pozicije na mapi ne pokazuje da se čuva: `active-tour.ts:156-164`; `app/modules/games/location-challenge-solving/location-challenge-hunt/location-challenge-hunt.ts:110-118`. Exploration, games.

## Šta je urađeno dobro
1. **Društveni izazov preživljava prekid veze.** Čuva poslednje stanje, nastavlja da javlja poziciju i kaže da pokušava ponovo (`play-social-challenge.ts:36-47` i `:87-100`). To je gotov uzor za S1 i S6.
2. **Kupovina štiti od pogrešne naplate.** Pita pre trošenja i šalje viđeni iznos, a server odbija ako se promenio (`cart-page.ts:301-339`).
3. **Pravljenje ture čuva ono što je uspelo.** Delimičan neuspeh kaže da je nacrt sačuvan, ponovni pokušaj šalje samo ostatak, a uklonjena tačka ima „Undo" (`create-tour.ts:429-440` i `:548-597`).
4. **Greške se razlikuju po uzroku.** Većina pročitanih stranica ima posebne kartice za 401, 403, 404 i ostalo, sa sledećim korakom.
5. **Zaglavlje prati novac.** Posle svake uspešne Payment komande novčanik i korpa se osveže (`status-interceptor.ts:9-22`).

## Provereno i odbačeno
- **Lov na lokacije odbija poziciju stariju od 30 s:** netačno. Svežinu proveravaju samo kviz i društveni izazov (`QuizPlay.cs:31`, `SocialChallengePlay.cs:59` i `:96`).
- **Dvostruka kupovina, uplata ili poklon kartica zbog duplog klika:** sprečeno signalom `pending`. S4 govori o ponavljanju posle izgubljenog odgovora.
- **Dugme ostaje zaključano posle greške:** u pročitanim komandama `pending` se vraća u `finally`.
- **Aktivna tura čita `value()` u stanju greške:** ti `computed` se u šablonu čitaju samo u grani sa vrednošću.

## Šta nije provereno
- Osim S1, ništa nije viđeno na ekranu. Za S2, S6, S12 i S14 treba potvrditi koliko smetaju, najbolje na telefonu i uz usporenu mrežu.
- Izgubljen odgovor (S3, S4) nije izazvan, nego je izveden iz koda.
- Nisu pročitani: forma i kartica cilja, spisak i pravljenje kvizova, pravljenje i izmena lokacijskih, društvenih i tematskih izazova, forme za klub i unos hronike, podešavanja obaveštenja. `edit-quiz.html` je pročitan do reda 200, a `games-home.html` do oko reda 290.
- Testovi, lint i build nisu pokretani.
