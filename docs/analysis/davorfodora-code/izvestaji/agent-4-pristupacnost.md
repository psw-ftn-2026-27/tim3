# Sekcija 4: Pristupačnost (WCAG 2.2 AA)

Opseg: `frontend/src` u radnom direktorijumu, uključujući nekomitovane izmene. Analiza je rađena čitanjem koda (šabloni, komponente, stilovi, izvorni kod Leaflet-a 1.9.4 i Angular Signal Forms) i skriptom za kontrast. Aplikaciju nisam pokretao i čitač ekrana nije korišćen; dva merenja u pregledaču preuzeta su od koordinatora i tako su označena. Putanje su od korena repozitorijuma; `F/` = `frontend/src/app/`.

Težina: 4 blokira, 3 ozbiljno, 2 umereno, 1 sitno.

## Zaključak

Osnova je dobra: nativne kontrole, sva polja imaju labelu, animacije poštuju `prefers-reduced-motion`, kontrast običnog teksta skoro svuda prolazi. Tri stvari ipak isključuju ljude:

1. **Bez miša ili dodira ne može se izabrati mesto na mapi**, pa se ne mogu proći šetnja, izrada ture ni igre po lokaciji.
2. **Fokus tastature se jedva vidi** (1,8:1 u svetloj temi), a u meniju naloga praktično nikako.
3. **Korisnik čitača ekrana ne saznaje šta se desilo**: neuspela prijava, greška u polju, sledeće pitanje kviza, promena stranice i nova poruka u četu nemaju najavu.

P1, P2, P4 i obrazac za P5 su u platformskim fajlovima, pa jedna izmena pomaže svim modulima.

---

## Nalazi

### P1. Mesto na mapi može da se izabere samo mišem ili dodirom; pinovi su lažna dugmad
- **Težina:** 4 (za korisnike tastature i čitača ekrana) · **Sigurnost:** potvrđeno u kodu · **Tokovi:** T3, T4, T5, T7
- **WCAG:** 2.1.1 Tastatura, 4.1.2 Ime, uloga, vrednost
- **Dokaz:**
  - `F/shared/map/location-map/location-map.ts:281`: jedini ulaz je `map.on('click', …)`. Leaflet-ov rukovalac tastature samo pomera (strelice) i zumira (+/−).
  - `location-map.ts:350` i `:363`: pinovi reaguju samo na `click`. Leaflet im daje `tabIndex=0` i `role="button"`, ali Enter na `div`-u ne pravi `click`. Čitač zato najavljuje dugme „Location 1: drag to move, click to open“ koje ne radi ništa.
  - `location-map.ts:382`: pin položaja ima `interactive: false`, ali i dalje dobija fokus i ulogu dugmeta.
  - Nema druge mogućnosti: nema polja za koordinate ni adresu, a `navigator.geolocation` se ne koristi nigde.
  - Mesta gde je klik jedini put: `F/modules/exploration/tour-browsing/start-position/start-position.html:10`, `F/modules/exploration/tour-executing/active-tour/active-tour.html:116`, `F/modules/exploration/tour-authoring/create-tour/create-tour.html:216`, `F/modules/games/games-home/games-home.html:157`, `F/modules/games/location-challenge-solving/location-challenge-hunt/location-challenge-hunt.html:75`, `F/modules/games/thematic-challenge-solving/thematic-challenge-play/thematic-challenge-play.html:197`, `F/modules/games/social-challenge-playing/play-social-challenge/play-social-challenge.html:85`, administratorske forme (`location-challenge-form.html:33`, `social-challenge-form.html:71`, `edit-quiz.html:187`) i filter `F/modules/payment/bundle-catalog/bundle-list/bundle-list.html:94`.
- **Scenario:** Korisnik kupi turu i stigne do „Where are you now?“. Tabom dođe do mape, strelicama je pomeri, pritisne Enter: ništa. Dugme za početak ostaje onemogućeno.
- **Posledica:** Kupljena tura ne može da se započne, autor ne može da doda ključnu tačku, a kviz vezan za mesto ne može da se otvori.
- **Pokušaj obaranja:** Liste pored mape imaju dugmad za izmenu, brisanje i redosled, ali rade tek kad tačka već postoji. Prvo postavljanje nema zamenu.
- **Najmanja popravka:** Samo u `LocationMap`: Enter na fokusiranoj mapi poziva `onMapClick(map.getCenter())`, uz vidljiv nišan u sredini dok je mapa u fokusu i rečenicu „Arrows move the map, Enter chooses the middle“. Enter na pinu poziva isto što i klik. Pinovi koji ne primaju klik dobijaju `keyboard: false`, a mapa `aria-label`.
- **Vlasnik:** platforma

### P2. Prsten fokusa je gotovo nevidljiv, a u menijima ga nema
- **Težina:** 3 · **Sigurnost:** potvrđeno u kodu, odnosi izračunati · **Tokovi:** svi
- **WCAG:** 2.4.7 Vidljiv fokus, 1.4.11 Kontrast elemenata koji nisu tekst
- **Dokaz:**
  - `frontend/src/styles/_base.scss:104-107`: `outline: 2px solid var(--line-strong)`. Odnos prema pozadini je **1,79:1** u svetloj i **2,35:1** u tamnoj temi; potrebno je 3:1.
  - `F/core/header/header.scss:89` gasi prsten na glavnim linkovima. Ostaje pilula boje `--line`: **1,32:1** svetla, **1,48:1** tamna.
  - `F/core/header/user-menu/user-menu.scss:94` isto; pilula `--color-fill` prema panelu: **1,00:1** svetla, **1,24:1** tamna.
  - `F/modules/social/blog-authoring/my-blogs/my-blogs.scss:54,79`: samo obod `--glow-social`, **1,96:1** u svetloj temi.
- **Scenario:** Korisnik Tabom prolazi kroz meni naloga i ne vidi na kojoj je stavci.
- **Posledica:** Ko ne koristi miš, pogađa gde se nalazi.
- **Pokušaj obaranja:** Polja, pretraga i cele kartice koriste jak `--color-focus` i u redu su. U redu stranica modula (`header.scss:224`) pilula ima boju modula, pa je tamo stanje bolje.
- **Najmanja popravka:** U `_base.scss` `var(--color-focus)` umesto `var(--line-strong)` (najgore 5,34:1 svetla, 8,80:1 tamna) i brisanje `outline: none` u `header.scss` i `user-menu.scss`.
- **Vlasnik:** platforma; `my-blogs.scss` tim Social

### P3. Kviz: posle „Next“ fokus nestaje, a novo pitanje se ne najavljuje
- **Težina:** 3 (čitač ekrana) · **Sigurnost:** u kodu potvrđeno da se fokus ne pomera; tačna najava zavisi od čitača · **Tok:** T5
- **WCAG:** 2.4.3 Redosled fokusa, 4.1.3 Statusne poruke
- **Dokaz:** `F/modules/games/quiz-playing/play-quiz/play-quiz.html:80-108`: `@for (…; track question.id)` pravi novu `<section>` za svako pitanje, a „Next“ je unutar rezultata koji nestaje. `F/modules/games/quiz-playing/play-quiz/play-quiz.ts:164` (`next()`) ne pomera fokus. Posle odgovora se sva dugmad odgovora onemoguće (`play-quiz.html:91`).
- **Scenario:** Slepi korisnik odgovori, pritisne „Next“ i ne čuje ništa. Mora sam da traži novo pitanje.
- **Pokušaj obaranja:** Korisnik koji vidi ekran može dalje tasterima 1–4 i Enter, jer se slušaju na celom dokumentu. Problem zato pogađa pre svega čitače ekrana.
- **Najmanja popravka:** `id="question-title"` i `tabindex="-1"` na `h2` pitanja, pa `focusElement('question-title')` u `next()`; posle odgovora `focusElement` na dugme „Next“.
- **Vlasnik:** Games

### P4. Promena stranice: isti naslov kartice, fokus se ne pomera, nema preskoka menija
- **Težina:** 3 · **Sigurnost:** potvrđeno u kodu; naslov potvrđen i uživo · **Tokovi:** svi
- **WCAG:** 2.4.2 Naslov stranice, 2.4.1 Preskakanje blokova, 2.4.3
- **Dokaz:** Koordinator je u pregledaču izmerio da je `document.title` „Explorer“ na svih 20 proverenih ruta. U kodu: `frontend/src/index.html:5`, nijedna ruta nema `title`, a `setTitle` i `TitleStrategy` se ne koriste. `F/app.html:3`: `<main>` nema `id` ni `tabindex`, a ispred zaglavlja nema linka za preskok.
- **Scenario:** Korisnik čitača otvori turu iz liste. Promena se ne najavi, a do sadržaja se ponovo ide kroz celo zaglavlje. U istoriji pregledača svaka stranica se zove „Explorer“.
- **Najmanja popravka:** U `app.html` link „Skip to content“ i `<main id="content" tabindex="-1">`; pri `(activate)`, osim pri prvom učitavanju, fokus na `main`, pazeći da se ne pokvari fokus koji stranica sama postavlja. Naslov rute (`title`) nije u opisanom Angular podskupu, pa traži **odluku platforme**.
- **Vlasnik:** platforma; naslovi u `*.routes.ts` svaki tim

### P5. Greška u polju nije povezana sa poljem
- **Težina:** 3 · **Sigurnost:** potvrđeno u kodu · **Tokovi:** T1, T2, T4, T6, T7
- **WCAG:** 3.3.1 Prepoznavanje greške, 1.3.1 Informacije i odnosi
- **Dokaz:** `aria-invalid` se u šablonima pojavljuje **0 puta**, a Signal Forms ga ne dodaje sam. `aria-describedby` se koristi samo za pomoćne tekstove. Primeri: `F/core/auth/login/login.html:10-13`, `F/core/auth/register/register.html:12-13`, `F/core/chat/chat.html:93`. Obrazac potiče iz `frontend/src/styles/README.md`.
- **Scenario:** Korisnik čitača unese pogrešan email i pređe dalje. Greška se vidi, ali se ne čita ni kad se vrati u polje. Dugme za slanje je onemogućeno, pa ne zna ni zašto ne može dalje.
- **Najmanja popravka:** Dopuniti primer u README-u: `id` na poruci, `[attr.aria-invalid]` i `[attr.aria-describedby]` na polju. Prvo prijava, registracija i nova tura, ostalo usput.
- **Vlasnik:** platforma (obrazac, prijava), zatim svaki tim

### P6. Neuspela prijava, registracija i slanje poruke se ne najavljuju
- **Težina:** 3 · **Sigurnost:** potvrđeno u kodu · **Tokovi:** T1, T6
- **WCAG:** 4.1.3 Statusne poruke
- **Dokaz:** greška komande bez `role="alert"`, suprotno pravilu iz `frontend/AGENTS.md`: `F/core/auth/login/login.html:29`, `F/core/auth/register/register.html:29`, `F/core/chat/chat.html:39,99`, `F/shared/images/image-picker/image-picker.html:33`. Isto važi za greške učitavanja `F/core/chat/chat.html:53` i `F/modules/social/blog-authoring/tour-pick/tour-pick.html:11`.
- **Scenario:** Pogrešna lozinka: pojavi se crvena poruka, a čitač ćuti. Korisnik misli da se prijava još izvršava.
- **Najmanja popravka:** `role="alert"` na navedene pasuse. Usput `autocomplete` na prijavi i registraciji (WCAG 1.3.5), kog sada nema.
- **Vlasnik:** platforma; `tour-pick` tim Social

### P7. Posle brisanja ili potvrde u listama fokus nestaje, često i bez poruke o uspehu
- **Težina:** 2 · **Sigurnost:** potvrđeno u kodu; gde pregledač nastavlja posle toga treba videti na ekranu · **Tokovi:** T6, T7
- **WCAG:** 2.4.3, 4.1.3
- **Dokaz:**
  - `F/modules/social/club-chronicle/chronicle-timeline/chronicle-timeline.ts:150-190`: pitanje zameni dugme „Delete“, bez fokusa i bez poruke o uspehu.
  - `F/modules/social/club-membership/club-members/club-members.ts:88-131`: prihvatanje, odbijanje i uklanjanje člana.
  - `F/modules/social/follow-management/profile/profile.ts:192-262`: red nestane.
  - `F/modules/games/quiz-authoring/edit-quiz/edit-quiz.ts:151-187,250-257`: čuvanje i uklanjanje pitanja, pitanje pre brisanja kviza.
  - `F/modules/games/social-challenge-authoring/social-challenge-list/social-challenge-list.ts:88-96`: potvrda bez fokusa; uz to se cela lista zameni skeletom pri svakom osvežavanju (`social-challenge-list.html:16`).
  - `F/modules/social/blog-reading/blog-comments/blog-comments.ts:119`: „Edit“ otvara polje, ali ga ne fokusira.
- **Scenario:** Vlasnik kluba tastaturom odbija tri zahteva. Posle svakog izgubi mesto i ne čuje da li je uspelo.
- **Pokušaj obaranja:** Lista društvenih izazova ima poruku `role="status"`, pa je tamo ishod najavljen; ostaje gubitak fokusa.
- **Najmanja popravka:** Postojeći obrazac iz korpe (`F/modules/payment/shopping-cart/cart-page/cart-page.ts`): pri otvaranju pitanja `focusElement` na potvrdu, posle uspeha na naslov liste, plus `.success` poruka.
- **Vlasnik:** Social, Games

### P8. Nova poruka u četu se ne najavljuje
- **Težina:** 2 · **Sigurnost:** potvrđeno u kodu · **Tokovi:** T5, T6
- **WCAG:** 4.1.3
- **Dokaz:** `F/core/chat/message-list/message-list.html:1` `<ul class="messages">` nema `role="log"` ni `aria-live`, a `F/core/chat/chat.ts:84-88` ga sam osvežava.
- **Scenario:** Ekipa se dogovara za društveni izazov; slepi član ne zna da je stigao odgovor.
- **Najmanja popravka:** Omotač liste sa `role="log"` i `aria-label="Messages"`, prisutan i pre učitavanja. Ne stavljati ulogu na sam `<ul>`, jer bi izgubio značenje liste.
- **Vlasnik:** platforma

### P9. Ista imena dugmadi u svakom redu liste
- **Težina:** 2 · **Sigurnost:** potvrđeno u kodu · **Tokovi:** T6, T7
- **WCAG:** 2.4.6 Naslovi i labele
- **Dokaz:** `F/modules/social/club-membership/club-members/club-members.html:70-85` („Accept“, „Reject“), `F/modules/social/club-chronicle/chronicle-timeline/chronicle-timeline.html:243-320` („Confirm“, „Cancel“, „Edit“, „Delete“), `F/modules/social/blog-reading/blog-comments/blog-comments.html:52-53`, `F/modules/games/social-challenge-authoring/social-challenge-list/social-challenge-list.html:93-170`, `F/modules/games/quiz-authoring/edit-quiz/edit-quiz.html:254,262`, `F/core/chat/message-list/message-list.html:17-35`, `F/core/caches/caches.html:82`.
- **Scenario:** Administrator u spisku dugmadi čitača vidi mnogo puta „Delete“ i ne zna koji izazov briše.
- **Najmanja popravka:** `[attr.aria-label]="'Delete ' + challenge.name"`, kao što već rade `key-point-rows` i korpa. Ime mora početi vidljivim tekstom (2.5.3).
- **Vlasnik:** Social, Games, platforma

### P10. Beo tekst na početnoj strani gubi kontrast ka desnom kraju redova
- **Težina:** 2 · **Sigurnost:** verovatno (izračunato bez senke teksta; treba videti na ekranu) · **Tok:** T1
- **WCAG:** 1.4.3 Kontrast
- **Dokaz:** `F/core/home/landing/landing.scss:18`: zatamnjenje opada od `--picture-shade` do providnog na 62% širine. Pasusi su 20px, široki do 30rem (`landing.scss`, `.step p`). Po računici iz stilova, na ekranu od 1440px idu od oko 9% do 42% širine. Kod 40% odnos belog teksta je **3,33:1** (srednje nebo, zora), **2,18:1** (donje nebo, zora), **3,15:1** i **2,02:1** (dan). Za ovu veličinu treba 4,5:1.
- **Scenario:** Gost sa slabijim vidom čita uvodni tekst preko svetlog neba i gubi krajeve redova.
- **Pokušaj obaranja:** `text-shadow` pomaže, a na telefonu je zatamnjenje drugačije (`landing.scss:177`). Zato nije označeno kao potvrđeno.
- **Najmanja popravka:** Zadržati punu senku duže: `linear-gradient(90deg, var(--picture-shade) 45%, transparent 75%)`.
- **Vlasnik:** platforma

### P11. Escape zatvara korpu i meni naloga, ali se fokus ne vraća na dugme
- **Težina:** 2 · **Sigurnost:** potvrđeno da kod ne vraća fokus; posledicu treba videti na ekranu · **Tokovi:** T1, T2
- **WCAG:** 2.4.3
- **Dokaz:** `F/core/header/cart-preview/cart-preview.ts:16,68-71` i `F/core/header/user-menu/user-menu.ts:11,49-51`: `close()` ne pomera fokus, a panel postaje `inert`. Uz to na `/payment/cart` dugme korpe ne radi ništa (`cart-preview.ts:54-58`), a i dalje najavljuje `aria-expanded`.
- **Scenario:** Korisnik Tabom uđe u korpu, pritisne Escape i izgubi mesto u zaglavlju.
- **Najmanja popravka:** `id` na dugmetu i `focusElement(id)`, ali samo kad je panel bio otvoren i zatvoren tasterom Escape. Escape se sluša na celom dokumentu, pa bi bez te provere krao fokus.
- **Vlasnik:** platforma

### P12. Slučajno pritisnuta cifra odmah šalje odgovor u kvizu
- **Težina:** 2 · **Sigurnost:** potvrđeno u kodu · **Tok:** T5
- **WCAG:** 2.1.4 Prečice od jednog znaka
- **Dokaz:** `F/modules/games/quiz-playing/play-quiz/play-quiz.ts:21` sluša `document:keydown`, a `pressKey` (`:179`) za cifre 1–4 odmah poziva `answer(...)`. Prečica ne može da se isključi. Komentar kaže da taster na linku ili dugmetu zadržava uobičajeno značenje, ali se za cifre proverava samo `input`.
- **Scenario:** Korisnik glasovnog unosa ili drhtave ruke pošalje „2“ greškom. Kviz u tematskom lancu se igra samo jednom.
- **Pokušaj obaranja:** Natpis „Press 1 to 4…“ upozorava, a običan kviz može kasnije da se popravi.
- **Najmanja popravka:** Cifra samo fokusira odgovor, a Enter ga šalje.
- **Vlasnik:** Games

### P13. Otvoren tab na početnoj strani igara prikazan je samo izgledom
- **Težina:** 2 · **Sigurnost:** potvrđeno u kodu · **Tok:** T5
- **WCAG:** 4.1.2, 1.3.1
- **Dokaz:** `F/modules/games/games-home/games-home.html:60-107`: samo `[class.tab--active]` i ukrasna pilula sa `aria-hidden`.
- **Srodan slučaj (težina 1):** `F/modules/social/blog-authoring/create-blog/create-blog.html:123-134`: ispunjen uslov za objavu pokazan je samo klasom `.done` i skrivenom ikonom. `edit-quiz` isto rešava tekstom „(done)“ i „(missing)“.
- **Scenario:** Korisnik čitača ne zna da li gleda kvizove ili izazove po lokaciji.
- **Najmanja popravka:** `[attr.aria-pressed]="tab() === 'quizzes'"`, kao na ostalim tabovima u aplikaciji.
- **Vlasnik:** Games; `create-blog` tim Social

### P14. Ivica polja za unos se slabo vidi
- **Težina:** 2 · **Sigurnost:** odnosi izračunati; utisak treba videti na ekranu · **Tokovi:** T1, T4, T7
- **WCAG:** 1.4.11
- **Dokaz:** `--color-border` prema `--color-surface` (`frontend/src/styles/_tokens.scss`): **1,51:1** u obe teme. Ivica odgovora u kvizu (`--color-hairline`): 1,26:1 i 1,22:1.
- **Scenario:** Osoba slabijeg vida na beloj kartici vidi labelu, ali ne i gde polje počinje.
- **Najmanja popravka:** Poseban, tamniji token samo za ivicu polja (najmanje 3:1), da kartice i linije ostanu nežne.
- **Vlasnik:** platforma

---

## Kontrast: izračunate vrednosti

Skripta: `/private/tmp/claude-501/s/177468270902/scratchpad/contrast.mjs`. Poluprovidne boje su složene preko podloge; za pozadinu je uzeta najgora od osnovne boje i tri mrlje u punoj jačini.

| Par | Svetla | Tamna | Potrebno | Ishod |
|---|---|---|---|---|
| tekst / pozadina | 14,14 | 13,01 | 4,5 | prolazi |
| prigušen tekst / pozadina | 5,58 | 7,50 | 4,5 | prolazi |
| prigušen tekst / hairline | 5,29 | 7,36 | 4,5 | prolazi |
| crvena / njena podloga | 4,83 | 5,77 | 4,5 | prolazi |
| zelena / njena podloga | 4,73 | 6,47 | 4,5 | prolazi |
| zelena / najtamnija mrlja pozadine | 4,46 | 6,39 | 4,5 | granično (samo u centru mrlje) |
| mastilo Games / ton Games | 4,75 | 7,58 | 4,5 | prolazi |
| mastilo Tours / ton Tours | 5,21 | 7,16 | 4,5 | prolazi |
| tekst na glavnom dugmetu (Games) | 6,12 | 9,93 | 4,5 | prolazi |
| naslov Games u gradijentu | 4,82 | 6,25 | 3 | prolazi |
| **prsten fokusa / pozadina** | **1,79** | **2,35** | 3 | pada (P2) |
| **pilula glavnog menija / staklo** | **1,32** | **1,48** | 3 | pada (P2) |
| **pilula menija naloga / panel** | **1,00** | **1,24** | 3 | pada (P2) |
| **ivica polja / kartica** | **1,51** | **1,51** | 3 | pada (P14) |
| beo tekst / puna senka preko bele slike | 7,49 | 7,49 | 4,5 | prolazi |

## Sitna zapažanja, nisu posebni nalazi

- **Širina 320px:** koordinator uživo nije našao vodoravno prelivanje ni na jednoj od 20 ruta, pa ovo nije nalaz. Ostaje jedna provera okom: `F/modules/games/games-home/games-home.scss:125` traži kolonu od 320px, a kontejner ima 288px. `body` ima `overflow-x: clip` (`frontend/src/styles/_base.scss:32`), pa bi se višak odsekao, a merenje širine stranice ga možda ne bi pokazalo.
- Ukrasne animacije (oblaci, voda) na prijavi, registraciji i praznim stanjima traju stalno, a zaustavlja ih samo sistemsko podešavanje (WCAG 2.2.2), na primer `F/core/auth/login/login.html:2`.
- `F/modules/payment/tour-trial/trial-page/trial-page.html` nema `h1`; naslov sadržaja je `h2` (`:69`).
- Neizabran pin na mapi je 18×18px (`location-map.ts`, `pickablePinIcon`), ispod 24px; moguć je izuzetak zbog razmaka.

## Šta je dobro urađeno

1. **Manje pokreta:** `_base.scss` gasi animacije, prelaze i view transitions za `prefers-reduced-motion`, a podržan je i `prefers-reduced-transparency`.
2. **Nativne kontrole:** pravi `<select>`, radio dugmad i `<dialog>`. Prozor za uplatu koristi `showModal()` i vraća fokus na dugme (`F/modules/payment/own-wallet/payment-home/payment-home.ts`).
3. **Sva polja imaju ime:** pretraga šablona nije našla nijedno polje bez labele.
4. **Korpa i izrada ture vode fokus** kroz `focusElement`, a redosled ključnih tačaka može da se menja dugmadima, ne samo prevlačenjem.
5. **Kontrast teksta** na običnim podlogama prolazi AA u obe teme, osim jednog graničnog slučaja.

## Predloženi redosled

1. P6 i P13: nekoliko atributa.
2. P2: jedan token i dva brisanja, važi za celu aplikaciju.
3. P1: jedna komponenta, najveći dobitak.
4. P4 i P5: prvo odluka platforme o obrascu.
5. P3 i P7: postojećim `focusElement`.

## Šta nije moglo da se proveri

- Stvarno čitanje u VoiceOver-u ili NVDA-u, posebno da li se `role="status"` ubačen zajedno sa tekstom najavi (rezultat kviza).
- Gde pregledač nastavlja Tab posle nestanka fokusiranog elementa (P3, P7, P11).
- Odsecanje kartica kvizova na 320px i zum od 400%.
- Kontrast preko fotografija koje korisnici otpreme i tačan položaj teksta na početnoj strani (P10).
- Stvarne veličine meta na dodir; procenjene su iz stilova.
