# Runda 2: unakrsna provera nalaza o formama (F1-F8, F16)

Svaki nalaz iz `agent-3-forme.md` pokušano je da se obori čitanjem koda. Aplikacija nije pokretana. `FA/` = `frontend/src/app/`.

**Ishod:** nijedan nalaz nije oboren. Pet dobija ispravku opisa ili popravke bez promene težine (F1, F2, F3, F7, F16), a za tri predlažem težinu 2 umesto 3 (F4, F6, F8). F5 stoji bez izmene.

| ID | Presuda | Težina |
|---|---|---|
| F1 | stoji uz ispravku | 4 za nov blog, 3 za ostale forme |
| F2 | stoji uz ispravku popravke | 4 |
| F3 | stoji uz ispravku | 3 |
| F4 | stoji, težina treba da bude niža | 2 |
| F5 | stoji | 3 |
| F6 | stoji uz ispravku, težina niža | 2 |
| F7 | stoji uz ispravku | 3 |
| F8 | stoji, težina treba da bude niža | 2 |
| F16 | stoji, sigurnost viša | 2 |

## F1. Duge forme gube unos: stoji uz ispravku
- **Presudno:** `FA/modules/exploration/exploration.routes.ts:18,20` su jedine rute sa `canDeactivate`, a `FA/modules/exploration/tour-authoring/create-tour/create-tour.ts:46` jedini `beforeunload`. Gubitak bloga je izmeren uživo (koordinator).
- **Ispravka težine:** 4 važi za nov blog, gde nestaje ceo tekst. Kod kviza se pitanja šalju serveru jedno po jedno, a izmene polaze od sačuvanog sadržaja, pa se gubi samo poslednji deo: 3.
- **Popravka:** korak 1 (`beforeunload`) je dozvoljen, ali **ne rešava scenario iz nalaza**. Klik na obaveštenje u zaglavlju je prelaz unutar aplikacije i ne izaziva `beforeunload`. Taj scenario rešava samo korak 2, `canDeactivate` + `canLeave()`, koji je prema `frontend/AGENTS.md` odluka platforme. U izveštaju korak 2 treba da bude glavna popravka, a korak 1 dopuna. Oba traže i proveru ima li nesačuvanih izmena, uključujući slike van modela forme.

## F2. Istekla sesija: stoji uz ispravku popravke
- **Presudno:** `FA/shared/util/server-message.ts:4-12` ne razlikuje 401; `FA/core/auth/auth.ts:40` čita token samo pri pokretanju.
- **Težina 4 stoji:** ko posluša jedini put koji aplikacija nudi (prijava u istoj kartici) gubi ceo tekst. Moj N7 opisuje isti problem sa težinom 3; treba ih spojiti pod F2 sa 4.
- **Popravka radi samo ako se urade oba dela.** Događaj `storage` stiže u druge kartice istog sajta, a interceptor čita token pri svakom zahtevu (`FA/core/auth/auth-interceptor.ts`), pa ponovljeno Save šalje nov token. Bez drugog dela poruka daje pogrešan savet.
- **Rupa u popravci:** `commandFailure` (`FA/modules/games/quiz-playing/quiz-playing.ts:15-18`) za 401 uopšte ne zove `serverMessage`, pa pokretanje igara ostaje na „Something went wrong". Treba dodati 401 i tamo.
- **Pravila:** slušanje kroz `host` je dozvoljeno i već se koristi; `Auth` menja platforma. Treba odlučiti šta se dešava kada se u drugoj kartici prijavi **drugi** korisnik: forma bi se tada sačuvala pod njim.

## F3. Slika preko 4000 px: stoji uz ispravku
- **Presudno:** `backend/Modules/Media/Media/Core/ImageFile.cs:8,27-29`; `FA/shared/images/image-picker/image-picker.ts:37-46` ne proverava dimenzije.
- **Ispravka opisa:** „tek posle slanja" ne znači posle slanja forme. Sve forme osim tematskog izazova imaju `[sendOnChoose]="true"`, pa odbijanje stiže odmah po izboru slike, sa jasnom porukom i bez gubitka unosa.
- **Težina 3 ostaje, na granici sa 2:** poruka je jasna, ali je slika na nekim formama obavezna i smanjuje se u drugom programu. Učestalost nije izmerena.
- **Popravka:** rečenica u biraču radi. Podizanje granice radi, ali traži izmenu `backend/Modules/Media/Media.Tests/Unit/ImageFileTests.cs:13-15,28`, koji proverava baš 4000/4001, i teksta poruke.

## F4. Naziv preko 200 znakova: stoji, težina 2
- **Presudno:** `backend/Modules/Social/Social.Infrastructure/Persistence/Blogs/BlogConfiguration.cs:17`; atributi `MaxLength`/`StringLength` nisu nađeni u modulima, a `backend/Host.Api/ExceptionHandlingMiddleware.cs` grešku baze pretvara u 500 sa opštom porukom.
- **Zašto 2:** posledica je zbunjujuća, ali naziv duži od 200 znakova je redak, unos ostaje i skraćivanje rešava problem. Sam nalaz kaže „Dešava se retko".
- **Popravka radi, ali drugačije nego što je opisano:** `maxLength` je već u upotrebi (`FA/core/chat/chat.ts:94`). Angular ga prenosi i na samo tekstualno polje kao `maxlength` (`frontend/node_modules/@angular/forms/fesm2022/signals.mjs:782,1401`). Pregledač zato pri lepljenju tiho skrati tekst na 200, pa se poruka uglavnom neće videti. Bolje je uz polje napisati „Up to 200 characters."

## F5. Objava ture zaključava cenu i tačke: stoji, 3
- **Presudno:** `backend/Modules/Exploration/Exploration.Domain/Tours/Tour.cs:138-147` vraća arhiviranu turu u Published, a ne u nacrt; `backend/Modules/Payment/Payment.Domain/Products/Product.cs:13` ima privatan `set` i nijednu metodu za promenu cene.
- **Pokušaj obaranja:** ni `IPaymentApi` ni spisak kontrolera u Exploration i Payment ne nude promenu cene. Stranica objavljene ture cenu samo prikazuje (`FA/modules/exploration/tour-authoring/key-points/key-points.html:113-115`).
- **Popravka:** rečenica uz dugme radi i ne uvodi ništa novo. Potvrda kao u korpi je takođe postojeći obrazac.

## F6. Kupon se ne može povući: stoji uz ispravku, težina 2
- **Presudno:** `backend/Modules/Payment/Payment.Api/CouponAuthoringController.cs:22-34` (GET, GET, POST) i `backend/Modules/Payment/Payment.Domain/Coupons/Coupon.cs`, koji nema metodu za izmenu ni povlačenje.
- **Zašto 2:** kod nastaje tek posle čuvanja i ne važi dok ga autor ne podeli, pa grešku primećenu odmah rešava nov kupon. Pre čuvanja se uživo vide popust, proizvod i datum (`FA/modules/payment/coupon-authoring/my-coupons/my-coupons.html:34-46`).
- **Ispravka:** „bez izlaza" je prejako. Autor može da arhivira turu i tako zaustavi prodaju, što je skupo, ali postoji. Ako tim smatra da je podeljen pogrešan kod čest slučaj, 3 je odbranjivo.
- **Popravka:** rečenica iznad dugmeta radi i u skladu je sa pravilima.

## F7. Kviz: stoji uz ispravku, 3
- **Presudno:** `FA/modules/games/quiz-authoring/edit-quiz/edit-quiz.ts:173-187` odmah šalje brisanje pitanja; `backend/Modules/Games/Games.Domain/Quizzes/Quiz.cs:60-67,85-87` ne dozvoljava povratak iz Archived.
- **Ispravka:** posledice nisu iste. Remove briše jedno pitanje, i to samo u nacrtu. Archive je dostupan tek posle Retire, pa do njega vode dva svesna koraka, i ne briše sadržaj, već trajno sprečava objavu. Tekst „gubi se unet sadržaj" važi samo za Remove.
- **Popravka:** za Archive postojeći blok na vrhu strane odgovara. Za Remove ne odgovara, jer bi pitanje iskočilo daleko od kliknute stavke; potvrda treba da stoji u samoj stavci, uz signal sa ID-jem pitanja, kao kod `removeError`.

## F8. Ugašen Save bez plasmana: stoji, težina 2
- **Presudno:** `FA/modules/social/club-chronicle/chronicle-entry-form/chronicle-entry-form.html:16-38` ne ispisuje grešku plasmana, a `:130` gasi dugme.
- **Zašto 2:** izbor „Placement" se pojavi odmah ispod kliknutog „Competition" i nijedna opcija nije izabrana. Korisnik zastane, ali se sam oporavi i ništa ne gubi.
- **Širi uzrok:** isto važi za svako obavezno polje koje korisnik nije dotakao, jer sve poruke čekaju `touched()`.
- **Popravka radi:** bez `touched()` poruka se pojavi čim se izabere „Competition", što je prihvatljivo. Dugme koje ostaje aktivno i na klik pokaže sve greške rešilo bi i ostala polja; taj obrazac već postoji u `create-tour` (`showErrors`).

## F16. Jednokratne prilike: stoji, 2, sada potvrđeno i za kviz
- **Presudno za probu:** `backend/Modules/Payment/Payment.Domain/Trials/TrialStart.cs` odbija drugu probu („You have already tried this tour.").
- **Presudno za kviz u lancu:** kraj prvog prolaza označava kviz rešenim (`backend/Modules/Games/Games.Domain/QuizParticipations/QuizPlay.cs`, `Answer`), a ponovna aktivacija se odbija sa „This challenge is already solved." (`backend/Modules/Games/Games.Domain/ThematicChallengeParticipations/ThematicChallengeParticipation.cs:51`). Sigurnost zato može biti „potvrđeno u kodu".
- **Dopuna posledice:** XP se računa po udelu tačnih odgovora u prvom prolazu, pa pogrešan klik trajno smanjuje nagradu.
- **Ispravka popravke:** „You answer each question once." sme da se prikaže samo kada postoji `thematicChallengeId`. Običan kviz može da se popravlja, pa bi tamo rečenica bila netačna.

## Nije provereno
- Prijava u drugoj kartici i događaj `storage`, tiho skraćivanje pri lepljenju (F4) i ponašanje birača slika na telefonu zaključeni su iz koda i poznatog ponašanja pregledača, bez pokretanja.
