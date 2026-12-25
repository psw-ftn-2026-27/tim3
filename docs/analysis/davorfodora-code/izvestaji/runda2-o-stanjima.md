# Runda 2: provera nalaza o stanjima (S3, S4, S6–S14)

Metod: samo čitanje koda, sa ciljem da se nalaz obori. Ništa nisam pokretao. Da je S3 ponovljen uživo preuzeto je od koordinatora, pa sam tu ocenjivao samo težinu i popravku. `app/` = `frontend/src/app/`.

**Ishod:** nijedan nalaz nije oboren. Najviše se menjaju popravke: kod S3, S4, S8, S10 i S12 predlog, onako kako je napisan, ne bi radio ili ne bi radio do kraja.

| ID | Presuda | Težina | Da li predložena popravka radi |
|---|---|---|---|
| S3 | stoji | 3 | delimično: poruka mora van svih grana korpe, i van greške učitavanja |
| S4 | stoji, uz ispravku | 3 | delimično: neuspelo osvežavanje uklanja dijalog zajedno sa porukom |
| S6 | stoji | 2 | da |
| S7 | stoji | 2 | da |
| S8 | stoji | 2 | samo uz poseban signal za zatvaranje izmene |
| S9 | stoji, uz ispravku | 2 | da, uz dopunu za učitavanje |
| S10 | stoji, uz ispravku | 2 | registracija da; vraćanje na `null` samo po sebi ne |
| S11 | stoji | 2 | da |
| S12 | stoji, uz ispravku | 2 | ne odmah posle komande; treba sačekati drugi odgovor |
| S13 | stoji | 2 | da |
| S14 | stoji | 2 | da, uz zaključavanje dugmadi tokom osvežavanja |

## S3. Kupovina sa izgubljenim odgovorom: stoji, težina 3
- **Presudno:** `app/modules/payment/shopping-cart/cart-page/cart-page.html:140-152,292-294`. Greška je unutar bloka za korpu sa stavkama, a posle uspešne kupovine korpa je prazna.
- **Težina:** 3 je tačna. Novac nije izgubljen, tura postoji u „My trips”, a druga kupovina se odbija (`backend/Modules/Payment/Payment.Domain/ShoppingCarts/CartPurchasing.cs:178`).
- **Popravka:** „iznad oba bloka” nije dovoljno precizno. Ako je mreža još u prekidu, i ponovno čitanje korpe pada, pa se crta grana `cart.error()` (`cart-page.html:113`). Poruka mora stajati iznad `@if (cart.isLoading() …)` na `:107`. U zaglavlju isto, iznad grana u `app/core/header/cart-preview/cart-preview.html:61-73`.

## S4. Uplata i poklon kartica: stoji, uz ispravku, težina 3
- **Da li se zaista izvršava dvaput: da, po kodu.**
  - Uplata: `backend/Modules/Payment/Payment.Application/AdminWallet/AdminWalletService.cs:28-36` svaki put učita novčanik, doda iznos i sačuva. Nema ključa zahteva ni provere iste uplate.
  - Kartica: `backend/Modules/Payment/Payment.Application/GiftCardPurchasing/GiftCardPurchasingService.cs:35-40` svaki put pravi novu karticu i ponovo skida EC, ako ga ima dovoljno.
- **Pokušaj obaranja:** novčanik ima verziju reda (`backend/Modules/Payment/Payment.Infrastructure/Persistence/Wallets/WalletConfiguration.cs:19`). Ona odbija samo dva zahteva koja se preklope. Ponovni pokušaj posle greške čita novu verziju i prolazi.
- **Ispravka uz „svaki 400”:** to je sporedno. Pretraga primalaca isključuje kupca (test `GiftCardPurchasingQueryTests.cs:64`), a iznos i poruku proverava forma. Preostali verovatni uzroci jesu promena novčanika. Ne treba ga voditi kao zaseban problem.
- **Popravka:** osvežavanje pomaže, ali dijalog za uplatu postoji samo dok novčanik ima vrednost (`app/modules/payment/own-wallet/payment-home/payment-home.html:97,140-150`). Ako osvežavanje padne, nestaje dijalog, a s njim i poruka. Zato poruku o nepoznatom ishodu treba prikazati na stranici, van te grane. Ovo smanjuje rizik; potpuno ga uklanja tek ključ zahteva na serveru, što je veća izmena.

## S6. Čet: stoji, težina 2
- **Presudno:** `app/core/chat/chat.ts:66-71` čita `messages.value()` bez `hasValue()`, a šablon te vrednosti koristi i u grani greške (`chat.html:58,79`). Vrednost resursa u grešci baca izuzetak (`_resource-chunk.mjs:229-233`).
- **Pokušaj obaranja:** započeta poruka se ne gubi, jer je forma u klasi, a sledeće uspešno čitanje vraća razgovor. Zato 2, a ne 3.
- **Popravka:** radi. Bitno je da se sačuva poslednji ceo odgovor, a ne samo poruke, da bi i utišavanje ostalo tačno.

## S7. Komentar i glas bez stanja „u toku”: stoji, težina 2
- **Presudno:** `app/modules/social/blog-reading/blog-detail/blog-detail.ts:75-87,117-125` nema `pending`; `backend/Modules/Social/Social.Domain/Blogs/Blog.cs:106-111` prima isti tekst dvaput, a `:143-147` drugi isti glas uklanja.
- **Pokušaj obaranja:** polje se prazni tek posle uspeha, pa drugi klik šalje isti tekst.
- **Popravka:** radi. `pending` treba proveriti i u samim metodama, jer dugme postaje onemogućeno tek posle iscrtavanja.

## S8. Komentar koji nestaje: stoji, težina 2
- **Presudno:** `app/modules/social/blog-reading/blog-comments/blog-comments.ts` (efekat u konstruktoru) prazni novi komentar i zatvara izmenu na svaki porast istog brojača (`blog-detail.ts:79,93,107`). Isti nalaz kao moj F14; treba ih spojiti.
- **Popravka:** ako se brojač samo ukloni iz `edit`, forma za izmenu se više ne zatvara posle uspešne izmene, a dodavanje i dalje zatvara tuđu započetu izmenu. Treba dva ulaza: jedan za dodat, drugi za izmenjen komentar.

## S9. Pogrešna tvrdnja posle neuspeha: stoji, uz ispravku, težina 2
- **Presudno:** `app/core/home/dashboard/dashboard.ts:38-44` i `dashboard.html:18-19`. Komentar kaže da svaka greška znači „nema ture”, a to važi samo za 404.
- **Ispravka:** kod kupljenih tura tvrdnja važi samo kad čitanje **padne**. Dok traje učitavanje, kod je već ispravan: `tour-list.ts:47` i `tour-preview.html:123` tada ne nude kupovinu.
- **Popravka:** radi. Za početnu treba i treće stanje, dok se čeka, inače na tom mestu ostaje praznina. Na karticama liste dovoljno je vratiti `'none'`, uz jednu poruku iznad liste umesto na svakoj kartici.

## S10. Obaveštenja uživo: stoji, uz ispravku, težina 2
- **Presudno:** `app/core/auth/register/register.ts:33-34` ne poziva `connect()`, a jedina druga mesta su `app.ts:41` (pri pokretanju) i `login.ts:38`.
- **Ispravka:** popunjeno polje `connection` nije glavni uzrok posle neuspele veze. Odjava ga već vraća na `null` (`unread-notifications.ts:70-72`), a u međuvremenu niko ponovo ne zove `connect()`. Blokira samo ponovnu prijavu bez odjave, na primer posle istekle sesije.
- **Popravka:** dva poziva u `register.ts` rade. Vraćanje na `null` samo po sebi ne obnavlja vezu; treba i neko da ponovo pozove `connect()`, na primer posle uspešnog `reload()` na strani obaveštenja. `withAutomaticReconnect` ne pokriva neuspeh prvog povezivanja.

## S11. Hronika „prazna” tokom učitavanja: stoji, težina 2
- **Presudno:** `app/modules/social/club-chronicle/chronicle-timeline/chronicle-timeline.html:18,107,134`. Čeka se samo klub, a `years()` je prazan dok hronika nema vrednost (`chronicle-timeline.ts:77`).
- **Pokušaj obaranja:** posle brisanja zapisa `reload()` zadržava staru vrednost, pa se tada ne javlja. Kod promene filtera i strane menja se adresa i vrednost nestaje.
- **Popravka:** radi, ako grana stoji ispod kartica filtera, neposredno pre `:107`.

## S12. Mapa izvan pogleda: stoji, uz ispravku, težina 2
- **Presudno:** `app/modules/exploration/tour-browsing/purchased-tour-details/purchased-tour-details.html:53-61` prema `:71-82`. Mapa je iznad dugmeta, a kod nikuda ne vodi korisnika. Koliko je van ekrana treba videti uživo.
- **Ispravka:** poruka servera („Set your position on the map first.”) kaže šta treba, ali ne i gde. Blok mape je sam po sebi jasan („Where are you now?”).
- **Popravka:** `focusElement` pozvan odmah posle odbijanja ne nalazi ništa. Mapa se pojavljuje tek kad novi upit za poziciju vrati 404 (`purchased-tour-details.ts`, `userPosition` i `needsPosition`), a `focusElement` čeka samo jedan `setTimeout`. Potreban je `effect()` na `needsPosition()`, kao što `cart-page.ts` već radi za „Add to cart”, i `id` sa `tabindex="-1"` na bloku.

## S13. „Možda ne postoji”: stoji, težina 2
- **Presudno:** `app/modules/exploration/tour-authoring/create-tour/create-tour.html:17-24` ima jednu poruku za sve osim 401, bez „Try again”.
- **Pokušaj obaranja:** „Could not open the tour” je tačno, ali sledeća rečenica navodi pogrešan uzrok.
- **Popravka:** radi. „Try again” mora ponovo da učita oba resursa (`myTours` i `savedKeyPoints`).

## S14. Skelet umesto liste: stoji, težina 2
- **Presudno:** `app/modules/games/thematic-challenge-authoring/thematic-challenge-list/thematic-challenge-list.html:76` i `app/modules/games/social-challenge-authoring/social-challenge-list/social-challenge-list.html:16`. `isLoading()` je tačno i tokom `reload()`, koji lista poziva posle komande.
- **Popravka:** radi. Pošto `pending` padne pre nego što stigne nova lista, stara dugmad bi kratko bila aktivna na već promenjenim redovima. U `[disabled]` treba dodati i `challenges.isLoading()`.

## Nije provereno
- Dvostruko izvršavanje u S4 zaključeno je iz koda; test koji ponavlja isti zahtev nisam našao niti pokrenuo.
- Tačan izgled četa posle izuzetka (S6), položaj mape na telefonu (S12) i veličina skoka liste (S14).
