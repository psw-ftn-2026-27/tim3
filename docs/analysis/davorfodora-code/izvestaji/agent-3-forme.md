# Deo 3: Forme, sprečavanje grešaka i oporavak

**Obim.** Pročitani su šabloni i komponente formi i akcija u modulima Exploration, Games, Social i Payment i u `core/`, zajedno sa odgovarajućim domenskim klasama i konfiguracijama baze (radno stablo, sa nekomitovanim izmenama). U ovom delu aplikacija nije pokretana. Merenja uživo (F1, F2 i F9, blog) uradio je koordinator analize i tako je i označeno.

Skraćenica: `FA/` = `frontend/src/app/`.

**Glavni zaključak.** Poruke servera su uglavnom jasne i neuspelo slanje ne briše unos. Slabo mesto je sve oko toga: zaštićen je samo rad na turi, istekla sesija izgleda kao nejasna greška i ne može da se obnovi bez gubitka unosa, a nekoliko trajnih radnji ne kaže da su trajne.

## Pregled nalaza

| ID | Naslov | Ozbiljnost | Tok |
|---|---|---|---|
| F1 | Sve duge forme osim ture gube unos pri odlasku ili osvežavanju | 4 | T4, T6, T7 |
| F2 | Istekla sesija: nejasna greška, a prijava briše formu | 4 | svi |
| F3 | Slika šira od 4000 px odbija se tek posle slanja | 3 | T4, T6, T7 |
| F4 | Naziv duži od 200 znakova daje „An unexpected error occurred.” | 3 | T4, T6, T7 |
| F5 | Objava ture trajno zaključava cenu i tačke bez upozorenja | 3 | T4 |
| F6 | Kupon se ne može povući, a forma to ne kaže | 3 | T4 |
| F7 | Kviz: arhiviranje i uklanjanje pitanja na jedan klik; objava trajno zaključava | 3 | T7 |
| F8 | Hronika: Save je ugašen bez objašnjenja kad fali plasman | 3 | T6 |
| F9 | Enter u naslovu bloga objavljuje blog | 2 | T6 |
| F10 | Klub: slika je obavezna, a forma to ne kaže | 2 | T6 |
| F11 | Registracija: pravila lozinke vide se tek posle odbijanja | 2 | T1 |
| F12 | Članovi kluba: uklanjanje i unapređenje na jedan klik | 2 | T6 |
| F13 | Tematski izazov: izabrana slika i izmene se tiho gube | 2 | T7 |
| F14 | Izmena ili brisanje komentara briše započet novi komentar | 2 | T6 |
| F15 | Potvrde su nedosledne i često ne kažu posledicu | 2 | T4, T7 |
| F16 | Jednokratne prilike (proba ture, kviz u lancu) nisu najavljene | 2 | T3, T5 |

## Duge forme: zaštita od gubitka

„Neuspelo slanje” znači da greška servera ne briše unos.

| Forma | Odlazak na drugu stranu | Osvežavanje/zatvaranje | Neuspelo slanje čuva unos |
|---|---|---|---|
| Tura sa tačkama (`create`, `mine/:id/edit`) | **da** | **da** | da |
| Novi blog | ne | ne | da |
| Izmena bloga | ne | ne | da |
| Klub (novi i izmena) | ne | ne | da |
| Zapis u hronici | ne | ne | da |
| Paket tura | ne („Cancel” odbacuje bez pitanja) | ne | da |
| Kviz: detalji | ne | ne | da |
| Kviz: pitanje sa odgovorima | ne | ne | da |
| Lokacijski izazov | ne | ne | da |
| Društveni izazov | ne | ne | da |
| Tematski izazov | ne (i „Add quiz…” vodi sa strane) | ne | da |
| Recenzija ture | ne | ne | da |
| Kupon, poklon kartica (kratke) | ne | ne | da |

Dokaz: pretraga celog `FA/` za `canDeactivate` i `beforeunload` daje samo `FA/modules/exploration/exploration.routes.ts:18,20` i `FA/modules/exploration/tour-authoring/create-tour/create-tour.ts:46`.

## Nepovratne i skupe radnje

| Radnja | Potvrda | Kaže posledicu |
|---|---|---|
| Kupovina iz korpe i iz zaglavlja | da | da („This cannot be undone”) |
| Kupovina poklon kartice | da | da (primalac, iznos, stanje) |
| Uplata administratora (povratna 24 h) | da, dijalog | da |
| Poništavanje uplate | da | delimično |
| Kreiranje kupona | **ne** | **ne** |
| Objava ture | **ne** | **ne** |
| Arhiviranje ture (povratno) | da | da |
| Napuštanje aktivne ture | da | da |
| Objava bloga | **ne** | ne |
| Arhiviranje bloga | da | da |
| Brisanje svog komentara (prvih 15 min) | **ne** | ne |
| Brisanje kluba | da | da |
| Uklanjanje člana kluba | **ne** | ne |
| Unapređenje u moderatora | **ne** | ne |
| Prenos vlasništva kluba | da | da |
| Brisanje zapisa / sebe iz hronike | da | da |
| Uklanjanje pratioca, prekid praćenja | **ne** | ne |
| Objava kviza | **ne** | ne |
| Arhiviranje kviza | **ne** | **ne** |
| Brisanje kviza | da | da |
| Uklanjanje pitanja iz kviza | **ne** | ne |
| Objava društvenog izazova | **ne** | ne |
| Arhiviranje/brisanje društvenog izazova | da | **ne** |
| Objava/brisanje tematskog izazova | da | **ne** |
| Brisanje lokacijskog izazova | da | **ne** |
| Brisanje igre iz lanca | da | da |
| Paket: objava, brisanje, arhiviranje | da | delimično |
| Početak probe ture | **ne** | **ne** |
| Pražnjenje keša | ne | nije potrebno, keš se sam puni |
| Brisanje obaveštenja ili poruke u ćaskanju | **ne** | ne |

## Nalazi

### F1. Sve duge forme osim ture gube unos pri odlasku ili osvežavanju
- **Ozbiljnost:** 4 (trajan gubitak rada). **Sigurnost:** potvrđeno u kodu; za blog i izmereno uživo (koordinator): odlazak sa strane briše tekst bez pitanja. **Tok:** T4, T6, T7.
- **Dokaz:** zaštita postoji samo na `frontend/src/app/modules/exploration/exploration.routes.ts:18,20` i `frontend/src/app/modules/exploration/tour-authoring/create-tour/create-tour.ts:46`. Primeri bez nje: `frontend/src/app/modules/social/blog-authoring/create-blog/create-blog.ts:126-185`, `frontend/src/app/modules/payment/bundle-authoring/bundle-form/bundle-form.html:154` („Cancel” je običan link).
- **Scenario:** autor piše dug blog i klikne na obaveštenje u zaglavlju. Kad se vrati, forma je prazna.
- **Posledica:** ceo tekst je izgubljen. Korisnik koji je video zaštitu kod ture očekuje je i ovde.
- **Najmanja popravka:** dva koraka.
  1. `host: { '(window:beforeunload)': … }` u stranici, kao u `create-tour`. Pokriva osvežavanje i zatvaranje kartice. Prvo blog i pitanje kviza.
  2. Za odlazak unutar aplikacije treba `canDeactivate` + `canLeave()`. **To je odluka platforme** (`frontend/AGENTS.md:170-173`), pa je treba tražiti pre izmene.
- **Vlasnik:** Social, Games, Payment, Exploration (recenzija), svako za svoju formu; odluka: platforma.

### F2. Istekla sesija: nejasna greška, a prijava briše formu
- **Ozbiljnost:** 4 (blokira). **Sigurnost:** potvrđeno u kodu i izmereno uživo za blog (koordinator): piše samo „Could not create the blog.”, bez linka za prijavu. **Tok:** svi sa prijavom.
- **Dokaz:**
  - `frontend/src/app/shared/util/server-message.ts:4-12` ne gleda status, pa 401 daje opštu poruku.
  - `frontend/src/app/core/auth/auth.ts:40` čita token iz `localStorage` samo jednom, a `:44` smatra korisnika prijavljenim i posle isteka.
  - `frontend/src/app/core/auth/login/login.ts` posle prijave uvek vodi na `/`.
  - Trajanje: 60 min u razvoju (`backend/Host.Api/appsettings.Development.json:12`), 360 min inače (`backend/Host.Api/appsettings.json:19`).
- **Scenario:** autor dugo piše i klikne Save. Dobije opštu grešku i pokušava ponovo. Ako se prijavi u drugoj kartici, stara i dalje šalje stari token. Ako ode na prijavu u istoj, forma nestaje.
- **Posledica:** nema puta kojim se unos sačuva, osim ručnog kopiranja teksta. Po kodu ovo pogađa i jedinu zaštićenu formu, turu. Stranice koje samo čitaju podatke dobro objašnjavaju 401; snimanje ne.
- **Najmanja popravka:**
  1. `serverMessage` za status 401 vraća „Your session has expired. Log in again in another tab, then come back and save.”
  2. Da bi taj savet bio tačan, `Auth` mora ponovo da pročita token iz `localStorage`, npr. na događaj `storage`.
- **Vlasnik:** platforma.

### F3. Slika šira od 4000 px odbija se tek posle slanja
- **Ozbiljnost:** 3. **Sigurnost:** pravilo potvrđeno u kodu; da pogađa obične fotografije je verovatno. **Tok:** T4, T6, T7.
- **Dokaz:** `backend/Modules/Media/Media/Core/ImageFile.cs:8,27-29`. `frontend/src/app/shared/images/image-picker/image-picker.ts:37-46` proverava samo tip i 5 MB, a `frontend/src/app/shared/images/image-picker/image-picker.html:1-10` ne navodi ograničenja.
- **Scenario:** autor dodaje fotografiju od 12 MP (4032 × 3024) i posle slanja dobija „The image is larger than 4000 x 4000 pixels.”
- **Posledica:** slika je obavezna za ključnu tačku, klub i lokacijski izazov, pa korisnik mora sam da nađe program za smanjivanje.
- **Najmanja popravka:** rečenica u biraču: „JPEG, PNG or WebP, up to 5 MB and 4000 × 4000 pixels.” Bolje: podići granicu iznad 4032.
- **Vlasnik:** platforma.

### F4. Naziv duži od 200 znakova daje „An unexpected error occurred.”
- **Ozbiljnost:** 3. **Sigurnost:** potvrđeno u kodu, nije isprobano. **Tok:** T4, T6, T7.
- **Dokaz:** `HasMaxLength(200)` u `backend/Modules/Social/Social.Infrastructure/Persistence/Blogs/BlogConfiguration.cs:17`, `backend/Modules/Exploration/Exploration.Infrastructure/Persistence/Tours/TourConfiguration.cs:17,44`, `backend/Modules/Games/Games.Infrastructure/Persistence/Quizzes/QuizConfiguration.cs:22`, i za klub, hroniku i sva tri izazova. Na klijentu `maxLength` koriste samo ćaskanje i poklon kartica. Greške baze hvataju samo `PaymentDbContext` i `MapsDbContext`, pa `backend/Host.Api/ExceptionHandlingMiddleware.cs` vraća 500 sa opštom porukom.
- **Scenario:** autor zalepi prvi pasus u polje za naslov i sačuva.
- **Posledica:** izgleda kao kvar servera, ponavljanje ne pomaže, a poruka ne kaže koje je polje krivo. Dešava se retko.
- **Najmanja popravka:** `maxLength(path.title, 200, { message: 'Title must be at most 200 characters.' })` u svakoj formi, zatim ista provera u domenu.
- **Vlasnik:** Exploration, Social, Games.

### F5. Objava ture trajno zaključava cenu i tačke bez upozorenja
- **Ozbiljnost:** 3. **Sigurnost:** potvrđeno u kodu. **Tok:** T4.
- **Dokaz:** `frontend/src/app/modules/exploration/tour-authoring/create-tour/create-tour.html:446-453` objavljuje na jedan klik; o ceni piše samo „The price is set when you publish” (`:421`). `backend/Modules/Exploration/Exploration.Domain/Tours/Tour.cs:82-85` dozvoljava izmenu tačaka samo u nacrtu, a `Reactivate` (`:138-147`) vraća u Published, ne u nacrt. Putanja za naknadnu izmenu cene nije nađena.
- **Scenario:** autor upiše 50 umesto 500 EC i objavi.
- **Posledica:** jedini izlaz je arhiviranje i nova tura ispočetka. Isti ekran upozorava da su osnovni podaci zaključani posle čuvanja (`:195`), pa izostanak upozorenja ovde zavarava.
- **Najmanja popravka:** rečenica uz dugme: „After publishing you cannot change the price or the key points.” Bolje: potvrda sa cenom, kao u korpi.
- **Vlasnik:** Exploration.

### F6. Kupon se ne može povući, a forma to ne kaže
- **Ozbiljnost:** 3. **Sigurnost:** potvrđeno u kodu. **Tok:** T4.
- **Dokaz:** `backend/Modules/Payment/Payment.Api/CouponAuthoringController.cs:22-34` ima samo dva GET i jedan POST. `frontend/src/app/modules/payment/coupon-authoring/my-coupons/my-coupons.html:121-132` pravi kupon na jedan klik i ne pominje da je trajan.
- **Scenario:** autor ostavi „All my products” i pogrešan datum, pa podeli kod.
- **Posledica:** popust važi do isteka na svim njegovim turama, bez izlaza.
- **Najmanja popravka:** rečenica iznad dugmeta: „A coupon cannot be changed or withdrawn once it is created.” Povlačenje kupona je nova funkcija i dogovara se posebno.
- **Vlasnik:** Payment.

### F7. Kviz: arhiviranje i uklanjanje pitanja na jedan klik; objava trajno zaključava
- **Ozbiljnost:** 3. **Sigurnost:** potvrđeno u kodu. **Tok:** T7.
- **Dokaz:** u `frontend/src/app/modules/games/quiz-authoring/edit-quiz/edit-quiz.html` Archive (`:81-85`) i Remove (`:262-269`) rade odmah, bez poništavanja. Iz Archived nema povratka (`backend/Modules/Games/Games.Domain/Quizzes/Quiz.cs:60-67,85-87`), a objavljen kviz se više nikad ne menja, ni kad je povučen (`:144-150`). Strana to ne kaže pre objave.
- **Scenario:** administrator hoće „Edit”, a pogodi susedno „Remove”. Ili posle objave nađe slovnu grešku i mora da pravi nov kviz.
- **Posledica:** gubi se unet sadržaj. Brisanje kviza na istoj strani pita i objašnjava.
- **Najmanja popravka:** isti blok potvrde (`:99-116`) za Archive i Remove; uz Publish „A published quiz can no longer be edited.”
- **Vlasnik:** Games.

### F8. Hronika: Save je ugašen bez objašnjenja kad fali plasman
- **Ozbiljnost:** 3. **Sigurnost:** potvrđeno u kodu. **Tok:** T6.
- **Dokaz:** `frontend/src/app/modules/social/club-chronicle/chronicle-entry-form/chronicle-entry-form.ts:54-57` traži plasman, ali `frontend/src/app/modules/social/club-chronicle/chronicle-entry-form/chronicle-entry-form.html:16-38` ne prikazuje njegovu grešku; dugme je na `:130` samo ugašeno. Bar jednog učesnika, datum koji nije u budućnosti i najviše pet slika proverava samo server (`backend/Modules/Social/Social.Domain/ChronicleEntries/ChronicleEntryDetails.cs:72-75,85-88,95-98`).
- **Scenario:** korisnik izabere „Competition”, popuni ostalo i ne primeti plasman. Save je siv i ne kaže zašto.
- **Posledica:** zaglavljen je dok sam ne pogodi. Posle toga može dobiti još odbijanja, jedno po jedno; te poruke su jasne.
- **Najmanja popravka:** ispisati grešku plasmana **bez** uslova `touched()`, jer polje nije ni dotaknuto. Uz „Participants” dodati „Choose at least one.”
- **Vlasnik:** Social.

### F9. Enter u naslovu bloga objavljuje blog
- **Ozbiljnost:** 2. **Sigurnost:** potvrđeno u kodu i uživo (koordinator): Enter u naslovu poslao je i kreiranje i objavu. **Tok:** T6.
- **Dokaz:** u `frontend/src/app/modules/social/blog-authoring/create-blog/create-blog.html` naslov je običan `input` (`:15`), a jedino dugme `submit` je „Publish” (`:143-149`). `create-blog.ts:126-129` zove `save(true)`. Povratka u nacrt nema (`backend/Modules/Social/Social.Domain/Blogs/Blog.cs:86-94`).
- **Scenario:** autor napiše tekst, doradi naslov i pritisne Enter.
- **Posledica:** nedovršen blog je javan. Može se menjati ili zauvek arhivirati, ali ne i vratiti u nacrt.
- **Najmanja popravka:** „Publish” kao `type="button"`, a „Save draft” kao `type="submit"`.
- **Vlasnik:** Social.

### F10. Klub: slika je obavezna, a forma to ne kaže
- **Ozbiljnost:** 2. **Sigurnost:** potvrđeno u kodu. **Tok:** T6.
- **Dokaz:** `frontend/src/app/modules/social/club-management/club-form/club-form.html:28-50` ne pominje obavezu, `club-form.ts:32-35` ne proverava slike, a server odbija (`backend/Modules/Social/Social.Domain/Clubs/Club.cs:267`).
- **Scenario:** korisnik popuni naziv i opis, Save je aktivan, a server odbije.
- **Posledica:** suvišan krug; poruka je jasna i unos ostaje.
- **Najmanja popravka:** „Add 1 to 5 images. The first one is the cover.”
- **Vlasnik:** Social.

### F11. Registracija: pravila lozinke vide se tek posle odbijanja
- **Ozbiljnost:** 2. **Sigurnost:** potvrđeno u kodu. **Tok:** T1.
- **Dokaz:** `frontend/src/app/core/auth/register/register.ts:21-22` traži samo 6 znakova, a `register.html:18-26` nema uputstvo. `backend/Modules/Identity/Identity/Infrastructure/IdentityModuleExtensions.cs:23` ostavlja podrazumevana pravila ASP.NET Identity: i cifra, veliko i malo slovo i poseban znak.
- **Scenario:** gost unese „planina1”; forma je ispravna, a server je odbije.
- **Posledica:** prvi kontakt sa aplikacijom je odbijanje, ispravljivo u drugom pokušaju.
- **Najmanja popravka:** ispod polja: „At least 6 characters, with an upper-case and a lower-case letter, a digit and a symbol.”
- **Vlasnik:** platforma.

### F12. Članovi kluba: uklanjanje i unapređenje na jedan klik
- **Ozbiljnost:** 2. **Sigurnost:** potvrđeno u kodu. **Tok:** T6.
- **Dokaz:** `frontend/src/app/modules/social/club-membership/club-members/club-members.html:150-157,160-167` (Remove) i `:132-141` (Make moderator). Domen ima samo unapređenje (`backend/Modules/Social/Social.Domain/Clubs/Club.cs:146-156`).
- **Scenario:** vlasnik hoće „Make owner”, a pogodi susedno „Remove”.
- **Posledica:** član mora ponovo da pristupi. Moderatoru se uloga ne može direktno oduzeti.
- **Najmanja popravka:** postojeći blok potvrde (`:113-129`) i za ove dve radnje.
- **Vlasnik:** Social.

### F13. Tematski izazov: izabrana slika i izmene se tiho gube
- **Ozbiljnost:** 2. **Sigurnost:** potvrđeno u kodu. **Tok:** T7.
- **Dokaz:** `frontend/src/app/modules/games/thematic-challenge-authoring/thematic-challenge-form/thematic-challenge-form.html:58-63` traži poseban klik na „Upload”, a Save (`:74-80`) ne gleda da li je izabrana slika poslata. U `frontend/src/app/modules/games/thematic-challenge-authoring/edit-thematic-challenge/edit-thematic-challenge.html:144-160` linkovi „Add quiz…” napuštaju stranu sa nesačuvanim izmenama.
- **Scenario:** administrator izabere sliku, vidi je i klikne Save. Izazov je sačuvan bez slike.
- **Posledica:** misli da je slika sačuvana. Uputstvo postoji (`:55`), ali ostale autorske forme sliku šalju odmah.
- **Najmanja popravka:** `[sendOnChoose]="true"`; uz linkove „Save your changes before you add a challenge.”
- **Vlasnik:** Games.

### F14. Izmena ili brisanje komentara briše započet novi komentar
- **Ozbiljnost:** 2. **Sigurnost:** potvrđeno u kodu. **Tok:** T6.
- **Dokaz:** efekat u konstruktoru `frontend/src/app/modules/social/blog-reading/blog-comments/blog-comments.ts` prazni obe forme na svaki uspeh; `frontend/src/app/modules/social/blog-reading/blog-detail/blog-detail.ts:79,93,107` isti brojač uvećava za sve tri radnje.
- **Scenario:** čitalac kuca drugi komentar, pa ispravi grešku u prvom. Započeti tekst nestaje.
- **Posledica:** gubitak kratkog teksta bez objašnjenja.
- **Najmanja popravka:** novi komentar prazniti samo posle dodavanja.
- **Vlasnik:** Social.

### F15. Potvrde su nedosledne i često ne kažu posledicu
- **Ozbiljnost:** 2. **Sigurnost:** potvrđeno u kodu. **Tok:** T4, T7.
- **Dokaz:** samo zamena dugmadi, bez teksta: `frontend/src/app/modules/games/social-challenge-authoring/social-challenge-list/social-challenge-list.html:92-112`, `frontend/src/app/modules/games/thematic-challenge-authoring/thematic-challenge-list/thematic-challenge-list.html:157-190`, `frontend/src/app/modules/games/location-challenge-authoring/edit-location-challenge/edit-location-challenge.html:79-101`. Paket pita (`frontend/src/app/modules/payment/bundle-authoring/bundle-card/bundle-card.html:23-31`), ali ne kaže da se objavljen ne menja, a arhiviran ne vraća (`backend/Modules/Payment/Payment.Domain/Bundles/Bundle.cs:33-65`).
- **Scenario:** administrator potvrdi brisanje tematskog izazova, a ne zna da sa njim nestaje i ceo lanac.
- **Posledica:** potvrda uspori klik, ali ne pomaže u odluci. „Archive” je kod ture povratno, a kod bloga, kviza i paketa trajno.
- **Najmanja popravka:** jedna rečenica po uzoru na `frontend/src/app/modules/social/blog-authoring/my-blogs/my-blogs.html:151-154`.
- **Vlasnik:** Games, Payment.

### F16. Jednokratne prilike nisu najavljene
- **Ozbiljnost:** 2. **Sigurnost:** proba potvrđena u kodu; za kviz u lancu oslonjeno na komentar u šablonu. **Tok:** T3, T5.
- **Dokaz:** stranica probe (`frontend/src/app/modules/payment/tour-trial/trial-page/trial-page.html:67-100`) ne kaže da je moguća samo jednom, a server drugu odbija (`backend/Modules/Payment/Payment.Domain/Trials/TrialStart.cs:23`). `frontend/src/app/modules/games/quiz-playing/play-quiz/play-quiz.html:136` („A quiz in a chain is played once”) je samo komentar, a odgovor se šalje odmah, klikom ili tasterom 1 do 4.
- **Scenario:** istraživač uključi probu pre puta; kad stigne, istekla je.
- **Posledica:** prilika je potrošena bez znanja korisnika.
- **Najmanja popravka:** „You can try each tour only once.” i „You answer each question once.”
- **Vlasnik:** Payment, Games.

## Sitnije (ozbiljnost 1)
- „Reverse” stoji i uz uplate starije od 24 h, koje server odbija; rok nije naveden (`frontend/src/app/modules/payment/own-wallet/wallet-history/wallet-history.html:71-86`). Payment.
- Poruka upućuje na „My club invitations”, stranu koje više nema (`backend/Modules/Social/Social.Domain/Clubs/Club.cs:198`). Social.
- Rok za novi zahtev za praćenje je sirovo UTC vreme (`backend/Modules/Social/Social.Domain/Profiles/Profile.cs:83`). Social.
- Odnos poluprečnika i broja ljudi kaže tek server (`backend/Modules/Games/Games.Domain/SocialChallenges/Gathering.cs:30`). Games.
- Da su za objavu paketa potrebne dve ture piše tek u odbijanju (`backend/Modules/Payment/Payment.Domain/Bundles/Bundle.cs:45-50`). Payment.

## Šta je dobro urađeno
1. **Pravljenje ture** je uzor: pita pre odlaska, čuva od osvežavanja, spisak uslova vodi na polje koje fali, uklonjena tačka može da se vrati.
2. **Potrošnja novca je čuvana:** korpa, kupovina iz zaglavlja i poklon kartica pitaju i navode iznos. Promena korpe zatvara pitanje, a server odbija promenjen iznos.
3. **Uplata administratora** pokazuje primaoca i novo stanje, a iznos piše i na dugmetu.
4. **Domenske greške su razumljive** i stižu istim putem; neuspelo slanje ne briše unos.
5. **Najbolje potvrde kažu posledicu:** arhiviranje bloga, napuštanje ture, brisanje igre iz lanca.

## Razmotreno i odbačeno
- **Pražnjenje keša bez potvrde:** keš se sam puni, a strana javlja uspeh.
- **Poklon kartica menja poruku odbijanja:** pretraga već isključuje kupca, pa je promenjeno stanje najverovatniji uzrok.
- **Izlazak usred kviza:** odgovori se šalju jedan po jedan i kviz se nastavlja.

## Šta nije provereno
- Ovaj deo nije pokretao aplikaciju ni testove. Uživo su izmereni samo blog sa isteklom sesijom i Enter u naslovu bloga (koordinator); prijava u drugoj kartici i ostale forme zaključeni su iz koda.
- F3 sa pravom fotografijom i F4 sa stvarnim dugim nazivom nisu isprobani.
- Koliko se često ove greške dešavaju; nema podataka o upotrebi.
