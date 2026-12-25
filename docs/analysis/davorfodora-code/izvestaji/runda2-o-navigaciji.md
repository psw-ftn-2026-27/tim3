# Runda 2: unakrsna provera navigacije (N1, N3, N5, N6, N8–N15)

Metod: čitanje koda, bez pokretanja aplikacije. `F/` = `frontend/src/app/`, `B/` = `backend/Modules/`.

## Zaključak

Nijedan nalaz nije oboren. Pet stoji kako je napisano ili sa sitnom dopunom (N1, N6, N10, N11, N13), a sedam traži ispravku. Najvažnije ispravke su u **predlozima rešenja**:

- **N14:** link ka četu na stranici aktivnog izazova prekinuo bi okupljanje, jer se položaj šalje samo dok je ta stranica otvorena.
- **N5:** predlog ne radi kako je opisan. Tip obaveštenja mora prvo da se registruje.
- **N15:** predlog nema mehanizam u postojećem kodu; „exact: false“ je dobro odbačen.
- **N9:** oznaka u DTO mora da uzme u obzir istek od 5 minuta.

## Presude

| ID | Presuda | Težina (bila → predlog) | Popravka |
|---|---|---|---|
| N1 | stoji | 3 → 3 | radi, u skladu sa pravilima |
| N3 | stoji uz ispravku | 3 → 2 | radi |
| N5 | stoji uz ispravku | 3 → 3 | ne radi kako je opisana |
| N6 | stoji | 3 → 3 | radi, menja DTO |
| N8 | stoji uz ispravku | 2 → 2 | ocena radi; blog traži dogovor |
| N9 | stoji uz ispravku | 2 → 1 | radi samo ako poštuje istek |
| N10 | stoji | 2 → 2 | radi, obrazac postoji |
| N11 | stoji | 2 → 2 | radi, ali se kosi sa jednim pravilom |
| N12 | stoji uz ispravku | 2 → 2 | radi |
| N13 | stoji | 2 → 1 | radi |
| N14 | stoji uz ispravku | 2 → 2 | na predloženom mestu štetna |
| N15 | stoji uz ispravku | 2 → 1 | nedorečena |

## Obrazloženja

### N1. Istekla sesija: stoji, težina 3
- **Presudno:** `F/core/auth/auth.ts:18-35` ne čita `exp`, a `F/core/home/dashboard/dashboard.html:120-127,153-160` ima samo „Try again“. `F/core/home/dashboard/dashboard.ts:42-43` svaku grešku aktivne ture pretvara u `null`, pa piše „No tour in progress“.
- **Pokušaj obaranja:** Nijedan interceptor ne obrađuje 401, a „Log in“ se ne prikazuje dok `auth.user()` postoji (`F/core/header/header.html:28`). Nije oboreno.
- **Popravka:** Radi. `user` je `computed` koji zavisi samo od tokena, pa se `Date.now()` ne prati: provera važi pri učitavanju, kao što nalaz i kaže. Zato je i grana za 401 na dashboardu neophodna. Mana: pogrešan sat na računaru korisnika mogao bi odmah da ga „odjavi“.

### N3. Gost ne vidi ture: stoji uz ispravku, težina 2
- **Presudno:** `B/Exploration/Exploration.Tests/Integration/TourBrowsing/TourBrowsingQueryTests.cs:230-238` ima test `Anonymous_user_cannot_preview_a_tour`.
- **Zašto:** Zatvorenost pregleda ture je dakle namerna, što je nalaz ostavio otvorenim. Stranica jasno kaže „Log in to see tours“, a glavno dugme početne već vodi na registraciju. Ostaje stvaran, ali blaži problem: pločice obećavaju izbor koji se gubi, a gost vidi filtere bez sadržaja.
- **Popravka:** Radi i u skladu je sa pravilima. Najbolji deo je „Create a free account“ u kartici za 401.

### N5. Poruke bez obaveštenja: stoji uz ispravku, težina 3
- **Presudno:** `B/Chats/Chats/Core/ChatMessaging/ChatMessagingService.cs:22-33` samo čuva poruku. Jedini ulazi su `F/modules/social/follow-management/profile/profile.html:159,220,397`.
- **Popravka ne radi kako je opisana:**
  - `B/Notifications/Notifications/Core/Notifications/NotificationTypeRegistry.cs:9-12` poznaje samo `chats.moderation`; neregistrovan tip baca `DomainException`. Potreban je nov tip, npr. `chats.message`, uz pregled platforme.
  - Korišćenje tipa `chats.moderation` bilo bi pogrešno: ko isključi obaveštenja o moderaciji, izgubio bi i poruke.
  - `ChatPageLink` je privatna metoda drugog servisa (`ChatModerationService.cs:93`), a `ChatMessagingService` nema `INotificationsApi`.
  - Svaka poruka bi napravila zasebno obaveštenje, pa treba odlučiti kako se to ograničava.
- **Tačno je:** frontend se ne menja; podešavanja se učitavaju sa servera.

### N6. Blog bez autora: stoji, težina 3
- **Presudno:** `F/modules/social/blog-reading/blog-detail/blog-detail.html:52-58` i `F/modules/social/blog-reading/blog-card/blog-card.html:15-35` nemaju autora, a `BlogDto` nosi samo `authorId`.
- **Pokušaj obaranja:** Oznaka autora postoji samo uz njegov sopstveni komentar (`blog-comments.html:17`). Nije oboreno.
- **Popravka:** Radi. Isti upit već dohvata imena za komentare (`B/Social/Social.Application/BlogReading/BlogReadingQueries.cs:38-47`), a ime je jedinstveno i izvedeno iz korisničkog imena, pa pretraga po njemu ima smisla. DTO se menja na obe strane u istom commitu. Za spisak blogova imena treba dohvatiti jednim pozivom, ne po blogu. Link ka `/social/users` ne popunjava pretragu, pa ime mora biti ispisano.

### N8. Kraj ture: stoji uz ispravku, težina 2
- **Presudno:** `F/modules/exploration/tour-executing/tour-execution/tour-execution.html:100-105`; `TourExecutionDto` zaista nema `tourId`.
- **Ispravka:** Stranica ima „Back to My trips“ (`:3-5`), pa se do ocene stiže kroz tu listu i kupljenu turu. Sa druge strane, nalaz nije pomenuo rok: ocena je moguća samo **7 dana** od poslednje aktivnosti (`B/Exploration/Exploration.Domain/Reviews/ReviewPolicy.cs:13,52`). Zato propušten podsetnik ima trajnu posledicu i težina 2 je opravdana.
- **Popravka:** Dugme za ocenu radi. Uslov treba da prati server: puna kupovina i **više od 35%** ture, ne samo status „Completed“. Za blog, samo popunjena pretraga ne povezuje turu; korisnik i dalje mora da je izabere (`create-blog.ts`, `effectiveTour`). Prenos početne vrednosti u formu nije opisan u `frontend/AGENTS.md`, pa prvo treba pitati platformu.

### N9. Nema „Continue“: stoji uz ispravku, težina 1
- **Presudno:** `F/modules/games/games-home/games-home.html:316` uvek nudi „Activate“.
- **Ispravka:** „Activate“ u toku perioda ne kvari ništa: server vraća istraživača u postojeće okupljanje i ne dodaje ga dvaput (`SocialChallengePlay.cs:24-48`, `SocialChallengeExecution.cs`, `Join`). Odbijenica nastaje samo ako je period u međuvremenu istekao, ako položaj više nije svež ili je van kruga. Uz to okupljanje ističe posle 5 minuta bez ijednog izveštaja (`SocialChallengeExecution.cs:11`), pa je prozor za grešku mali.
- **Popravka:** Radi samo ako oznaka važi za izvršavanje koje **nije isteklo** (`IsExpired`). Status u bazi ostaje „Active“ i posle isteka, pa bi „Continue“ inače vodio na istekao izazov.

### N10. Povratak na pogrešnu karticu: stoji, težina 2
- **Presudno:** `F/modules/games/social-challenge-playing/play-social-challenge/play-social-challenge.html:8,42,112,133,151` vode na `/games`, a `F/modules/games/games.routes.ts` tu otvara `quizzes`.
- **Ispravka obima:** U tematskom lancu povratak je već ispravan (`:3-6`).
- **Popravka:** Radi. Isti obrazac postoji za `location-challenges/play`, a nova putanja se ne sudara sa `challenges/:id/play`.

### N11. Gube se filteri: stoji, težina 2
- **Presudno:** `F/modules/exploration/tour-browsing/tour-list/tour-list.ts`: `model` je signal stranice, pa nestaje sa njom.
- **Popravka:** Tehnički radi, jer je servis `providedIn: 'root'`. Pravila se ovde ukrštaju: „State that outlives a page lives in a service“ to dozvoljava, ali servis grupe sadrži „its commands, nothing else“, a grupa ima najviše jedan servis. Treba **odluka platforme**. Filteri bi preživeli i odjavu, pa ih tada treba poništiti ili svesno ostaviti.

### N12. „Open my wallet“: stoji uz ispravku, težina 2
- **Presudno:** `F/core/header/cart-preview/cart-preview.html:135-137`, dok objašnjenje postoji samo u `F/modules/payment/shopping-cart/cart-page/cart-page.html:280-284`.
- **Ispravka:** Nije potpun ćorsokak. Ispod istog dugmeta stoji link „Use a coupon or gift card in the full cart“ (`cart-preview.html:169-171`), koji vodi baš na stranicu sa objašnjenjem. Glavno dugme ipak vodi na pogrešnu stranu.
- **Popravka:** Radi; dve rečenice, bez novih pojmova. Rečenica u `cart-preview` je dovoljna za ovaj scenario, a u `balance-card` je korisna kada je stanje 0.

### N13. Administrator i blogovi: stoji, težina 1
- **Presudno:** `F/core/header/header.ts:182` (`shown: loggedIn`) prema `B/Social/Social.Api/BlogAuthoringController.cs:11`.
- **Zašto 1:** „My blogs“ administratoru jasno kaže „Only explorers can write blogs“ i nudi izlaz (`my-blogs.html:28-35`). Poziv iz spiska blogova pojavljuje se samo kad nema nijednog bloga. Napisan tekst se gubi samo ako ipak klikne „Create blog“ iznad te poruke.
- **Popravka:** Radi. Dodati i sakrivanje dugmeta u `my-blogs.html:6`, jer adresa ostaje dostupna.

### N14. Čet izazova: stoji uz ispravku, težina 2
- **Presudno:** Jedini link je `F/modules/games/social-challenge-authoring/social-challenge-list/social-challenge-list.html:181`, a `F/core/chat/chat.ts:49-51` vraća na administratorsku stranicu.
- **Popravka je na predloženom mestu štetna:** Stranica izazova šalje položaj na 10 sekundi i prestaje kad se napusti (`play-social-challenge.ts:94-99`). Istraživač koji ode u čet posle 30 sekundi više se ne broji, a ako niko ne šalje položaj, okupljanje ističe posle 5 minuta (`SocialChallengeExecution.cs:10-11`). Klik na „Chat“ bi tako pokvario ono zbog čega čet služi.
- **Bolje:** Link staviti na karticu izazova na početnoj strani igara, pre aktivacije. Ako mora i na aktivnoj stranici, otvoriti ga u novoj kartici i proveriti da pregledač ne usporava slanje iz pozadine. Povratak po ulozi je lak, jer `chat.ts:28` već ima `Auth`; zavisi od rute iz N10.

### N15. Meni ne pokazuje gde si: stoji uz ispravku, težina 1
- **Presudno:** `F/core/header/header.ts:72-76` (`exact: true`) i `F/core/header/header.scss:147-156`. Ovo se vidi iz koda, pa sigurnost može biti „potvrđeno u kodu“.
- **Zašto 1:** Paket i proba imaju link nazad, novčanik ima kartice, a korpa dugme u zaglavlju. Korisnik gubi oznaku, ne i put.
- **Popravka je nedorečena:** „Prikazati red bez označene stavke“ ne može samo stilom, jer CSS ne zna adresu ako nijedan link nije aktivan. Zaglavlje bi moralo da čita `Router.lastSuccessfulNavigation()`, što je sada dozvoljeno samo servisu za analitiku, pa je to **odluka platforme**. Upozorenje protiv `exact: false` je tačno.

## Šta nije provereno

Ništa nije pokretano. U pregledaču ostaje da se potvrdi vraćanje skrola (N11), usporavanje tajmera u pozadinskoj kartici (N14) i izgled menija (N15).
