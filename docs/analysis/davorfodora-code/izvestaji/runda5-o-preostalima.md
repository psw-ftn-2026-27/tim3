# Runda 5: provera preostalih nalaza (F9-F15, K6-K9, K11, K14, K15, D1-D7)

Metod: čitanje koda sa ciljem da se nalaz obori. Ništa nije pokretano i testovi nisu puštani.
`FA/` = `frontend/src/app/`, `B/` = `backend/Modules/`.

**Ishod:** nijedan od 21 nalaza nije oboren. Za tri predlažem težinu 1 umesto 2 (K6, K8, K14). Najviše
se menjaju popravke: **D1** ostavlja jedan zaglavljen slučaj, **D4** ne može samo promenom teksta, a
predlozi u **F9**, **F14**, **K8** i **K9** traže doradu.

| ID | Presuda | Težina | Da li popravka radi |
|---|---|---|---|
| F9 | stoji | 2 | da, uz zamenu i samih poziva |
| F10 | stoji | 2 | da |
| F11 | stoji | 2 | da |
| F12 | stoji uz ispravku | 2 | da, uz poseban signal |
| F13 | stoji uz ispravku | 2 | da |
| F14 | stoji, duplikat S8 | 2 | samo uz odvojeno zatvaranje izmene |
| F15 | stoji uz ispravku | 2 | da |
| K6 | stoji uz ispravku | 1 umesto 2 | da |
| K7 | stoji, i dalje verovatno | 2 | delimično |
| K8 | stoji uz ispravku | 1 umesto 2 | da, osim reči „votes" |
| K9 | stoji uz ispravku | 2, na donjoj granici | delimično |
| K11 | stoji uz ispravku | 2 | da |
| K14 | stoji uz ispravku | 1 umesto 2 | da, uz uslov |
| K15 | stoji uz ispravku | 1 | da |
| D1 | stoji uz ispravku | 3 | ne do kraja |
| D2 | stoji uz ispravku | 2 | da |
| D3 | stoji | 2 | da, uz brisanje poruke |
| D4 | stoji | 2 | prvi deo da; drugi traži izmenu servera |
| D5 | stoji | 1 | da |
| D6 | stoji | 1 | da |
| D7 | stoji | 1 | da |

## Forme

### F9. Enter objavljuje blog: stoji, 2
- **Presudno:** `FA/modules/social/blog-authoring/create-blog/create-blog.html:143-149` je jedino `submit` dugme, a `create-blog.ts:126-129` zove `save(true)`.
- **Pokušaj obaranja:** Enter ne radi ništa dok forma nije ispravna, jer je dugme tada ugašeno. Čim postoje naslov i tekst, objavljuje. Viđeno i uživo.
- **Popravka:** sama zamena `type` nije dovoljna. `(submit)` mora da zove `save(false)`, a „Publish" svoj `(click)`. Enter tada čuva nacrt i odvodi na „My blogs", što je bezopasno.

### F10. Slika kluba: stoji, 2
- **Presudno:** `B/Social/Social.Domain/Clubs/Club.cs:266-269` traži 1 do 5 slika, a `FA/modules/social/club-management/club-form/club-form.html:30` kaže samo da je prva slika naslovna.
- **Obrazloženje:** Save je aktivan bez slike (`:56-60`), pa korisnik za pravilo sazna tek od servera; poruka je jasna i unos ostaje.
- **Popravka:** radi; broj 5 je tačan (`Club.cs:8`).

### F11. Pravila lozinke: stoji, 2
- **Presudno:** `B/Identity/Identity/Infrastructure/IdentityModuleExtensions.cs:23` menja samo `RequireUniqueEmail`, pa važe podrazumevana pravila; `FA/core/auth/register/register.ts:22` proverava samo dužinu.
- **Popravka:** radi, tekst odgovara podrazumevanim pravilima. Povezati ga sa poljem kroz `aria-describedby`, kao u formi bloga.

### F12. Članovi kluba: stoji uz ispravku, 2
- **Presudno:** `FA/modules/social/club-membership/club-members/club-members.html:133-157` šalje obe komande odmah.
- **Ispravka:** posledice nisu iste. Uklonjeni član može ponovo da bude pozvan. Unapređenje se ne poništava direktno, ali može uklanjanjem i ponovnim pozivom. Potvrda je zato važnija za Remove.
- **Popravka:** radi, ali `confirmingOwnerId` pamti samo vlasništvo. Treba signal koji pamti i radnju i člana.

### F13. Tematski izazov, slika: stoji uz ispravku, 2
- **Presudno:** `FA/modules/games/thematic-challenge-authoring/thematic-challenge-form/thematic-challenge-form.html:74-80` ne gasi Save dok izabrana slika čeka slanje.
- **Ispravka:** uputstvo „upload it before saving" (`:55`) vidi se samo dok izazov nema sliku. Pri **zameni** slike nema ga, pa je taj slučaj teži nego što nalaz kaže.
- **Popravka:** `[sendOnChoose]="true"` radi, jer `sendImage()` već postoji. Rečenica uz linkove samo upozorava; izmene se i dalje gube (F1).

### F14. Komentar: stoji, 2, isto što i S8
- **Presudno:** efekat u konstruktoru `FA/modules/social/blog-reading/blog-comments/blog-comments.ts` prazni obe forme, a `blog-detail.ts:79,93,107` uvećava isti brojač.
- **Popravka:** ako izmena samo prestane da uvećava brojač, njena forma ostaje otvorena posle uspeha. Treba dva ulaza, kako je već zapisano uz S8.

### F15. Potvrde bez posledice: stoji uz ispravku, 2
- **Presudno:** `FA/modules/games/thematic-challenge-authoring/thematic-challenge-list/thematic-challenge-list.html:174-190` nema nijednu rečenicu, a `ThematicChallengeAuthoringService.cs:53-61` briše i ceo lanac.
- **Ispravka:** briše se samo nacrt (`EnsureDeletable`), pa se gubi rad administratora, a ne napredak igrača. Paket i arhiviranje društvenog izazova već pokriva K3; ovde ostaju brisanje i objava u modulu Games.
- **Popravka:** radi, npr. „This also deletes every challenge in its chain."

## Konzistentnost

### K6. Pozicija dodirom mape: stoji uz ispravku, težina 1
- **Presudno:** `FA/modules/exploration/tour-executing/active-tour/active-tour.html:126` i `FA/modules/games/games-home/games-home.html:155` jasno kažu da se pozicija zadaje klikom.
- **Zašto 1:** „nije objašnjeno" je prejako. Fali samo rečenica da telefon ne prati kretanje. Slučajan dodir upisuje tačku samo ako je to baš sledeća tačka, na 50 m, i ako je dostupna (`TourProgress.cs`).
- **Popravka:** radi, jedna rečenica.

### K7. Mapa hvata skrol: stoji, 2, i dalje verovatno
- **Presudno:** `FA/shared/map/location-map/location-map.ts:277` pravi mapu bez opcija, a `active-tour.scss:43-45` joj na ≤64rem daje 55vh.
- **Popravka:** 40vh ostavlja više mesta za prst, ali prst na mapi i dalje pomera mapu. Ublažava, ne rešava. Treba probati na telefonu.

### K8. Nazivi tačke: stoji uz ispravku, težina 1
- **Presudno:** `active-tour.html:56,91,96,136` na istoj strani meša „stop" i „key point".
- **Zašto 1:** brojač, naziv sledeće tačke i spisak stoje jedno uz drugo, pa reč ne vodi u pogrešnu radnju.
- **Ispravka popravke:** „votes" na blogu bilo bi netačno. `blog-card.ts:38-42` prikazuje razliku glasova za i protiv, ne njihov broj. Bolje je „score".

### K9. My trips i My tours: stoji uz ispravku, 2 na donjoj granici
- **Presudno:** `FA/core/header/header.ts:80,87`; tekst „purchased tours" uz dugme „My trips" u `active-tour.html:34-36`.
- **Ispravka:** autorski linkovi su u meniju odvojeni (`authoring`, `header.scss:229`), što ublažava zabunu.
- **Ispravka popravke:** „visitors samo za neprijavljene" ne odgovara aplikaciji, jer gost ne može da otvori nijednu turu. Na mestima o turama (`create-tour.html:299`, `tour-preview.html:62,183`) treba „explorers".
- „Open a tour from My trips" radi.

### K11. EC: stoji uz ispravku, 2
- **Presudno:** nijedno objašnjenje značenja nije nađeno. Kako se EC dobija piše samo kad ga u korpi nema dovoljno (`FA/modules/payment/shopping-cart/cart-page/cart-page.html:280-284`).
- **Ispravka:** korisnik vidi **dva** zapisa, ne tri. `toLocaleString('en-GB')` i `| number` daju isto, „1,200". Bez zareza su korpa i zaglavlje. Na telefonu oznaka EC nestaje sa ekrana, ali ostaje u `aria-label` (`status-chips.html`).
- **Popravka:** radi. Rečenica u novčaniku ujedno rešava N12.

### K14. Probni period: stoji uz ispravku, težina 1
- **Presudno:** `FA/modules/exploration/tour-authoring/create-tour/create-tour.ts:506` vodi na javnu stranu, gde autor vidi samo „Manage tour" (`tour-preview.html:148-150`).
- **Zašto 1:** ništa se ne zaustavlja niti gubi. Probni period ima svoj naslov i objašnjenje na strani na koju to dugme vodi (`key-points.html:261-279`).
- **Popravka:** radi, ali samo za objavljenu turu sa cenom iznad 0 i kad proba još nije uključena. Podatak postoji: server šalje ponuđeni broj tačaka (`TourBrowsingQueries.cs:82-83`).

### K15. Sitne razlike: stoji uz ispravku, 1
- **Presudno:** „Sign in" i „Log in" potvrđeni, npr. `FA/modules/payment/bundle-catalog/bundle-list/bundle-list.html:114`.
- **Ispravka:** dužina se razlikuje samo za procenu pravom linijom. Za izmerenu stazu i kupac vidi dve decimale (`tour-preview.ts:111-113`).
- **Popravka:** radi.

## Dopuna

### D1. Izmena lokacijskog izazova: stoji uz ispravku, 3
- **Presudno:** `B/Games/Games.Domain/LocationChallenges/LocationChallenge.cs:47-48` zamenjuje tačke novim ID-jevima, a `LocationChallengeParticipation.cs:48-50` traži `==`.
- **Potvrđeno računom:** ako je nađeno k od n i broj ostane n, izazov se reši posle n − k ponovo nađenih mesta. Ako novi broj nije veći od k, uslov se više nikad ne ispuni.
- **Ispravka:** brisanje nije jedini izlaz. Administrator može i da sačuva izazov sa više tačaka nego što je igrač već našao.
- **Dopuna:** krug pretrage je zapamćen u učešću i izmena ga ne menja, pa pomerena tačka može da bude van kruga koji igrač vidi.
- **Popravka ne radi do kraja:** rešenost se proverava samo u `Discover`. Ako administrator ukloni jedinu nenađenu tačku, sve trenutne su nađene, ali nema više šta da se otkrije, pa izazov ostaje aktivan. Potrebno je i pravilo za taj slučaj, na primer zabraniti izmenu tačaka dok neko igra.
- **Najmanji korak:** `>=` umesto `==` uklanja trajno zaglavljivanje uz sadašnju zamenu ID-jeva, ali ne i lako rešavanje. Rečenica iznad Save radi odmah.

### D2. Save odmah objavljuje: stoji uz ispravku, 2
- **Presudno:** `LocationChallengeParticipationReadRepository.cs:20-21` prikazuje svaki izazov van lanca.
- **Ispravka:** prazan ili nepotpun izazov ne može da se sačuva; traže se naziv, početak i bar jedna tačka (`location-challenge-form.ts:65-72`). Problem je izazov sa manje tačaka nego što je planirano.
- **Popravka:** radi u `create-location-challenge.html`, gde se već zna da li je izazov u lancu.

### D3. Save bez potvrde: stoji, 2
- **Presudno:** `FA/modules/games/quiz-authoring/edit-quiz/edit-quiz.ts:117-129` posle uspeha samo zove `reload()`.
- **Popravka:** radi. Poruka mora biti uz dugme, jer je `transitionMessage` na vrhu strane (`edit-quiz.html:117`), i mora se obrisati pri sledećoj radnji. Kviz za to ima `clearMessages()`, a tematski izazov nema.

### D4. „Set your position" uz svaku grešku: stoji, 2
- **Presudno:** `FA/modules/games/games-home/game-card/game-card.html:36-43` ne gleda uzrok.
- **Popravka:** „Show the map" radi. Naziv aktivnog izazova u poruci nije samo tekst: `LocationChallengeHunt.cs:86-89` ima samo učešća, bez naziva, pa server mora dodatno da ga učita.

### D5. Posle pravljenja otvara se spisak: stoji, 1
- **Presudno:** `FA/modules/games/thematic-challenge-authoring/create-thematic-challenge/create-thematic-challenge.ts:45-46` odbacuje ID koji servis vraća.
- **Popravka:** radi; ista putanja se već koristi pri dodavanju izazova u lanac.

### D6. Checkbox za jedan tačan odgovor: stoji, 1
- **Presudno:** `FA/modules/games/quiz-authoring/question-form/question-form.html:28-31` prema `B/Games/Games.Domain/Quizzes/Question.cs:56`.
- **Pokušaj obaranja:** uputstvo kaže „mark the correct one", a označen odgovor je istaknut. Zato 1.
- **Popravka:** radi kroz `(change)` koji skida ostale oznake. Čitač ekrana će i dalje najaviti polje za više izbora.

### D7. Zaostala greška slike: stoji, 1
- **Presudno:** `edit-location-challenge.html:76` i `create-location-challenge.html` na `photoUsed` prazne samo adresu.
- **Popravka:** radi. `photoUsed` se šalje pri otvaranju, zatvaranju i izboru slike (`location-challenge-form.ts:148,155,181`), uvek pre novog slanja, pa ne može da obriše svežu grešku.

## Nije provereno
- D1 nije ponovljen nad bazom, a K7 nije proban na telefonu.
- Predložene popravke nisu prevedene ni pokrenute.
