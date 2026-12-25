# Runda 6: pokušaj obaranja prototipova 3, 4 i 5

Samo čitanje: zakrpe, kopije i beleške autora. Ništa nije pokrenuto ni viđeno u pregledaču. Putanje su u odnosu na `frontend/src/app/` u odgovarajućoj kopiji. Navedeno je samo ono što autori nisu naveli. Težina 1–4 kao u `kriterijumi.md`.

**Ishod:** nijedan prototip nije oboren. Pre preuzimanja treba ispraviti 4-A, 3-A i 5-A; ostalo je sitno.

## Zakrpa 3: nov blog

**3-A. Pitanje „Leave without saving?” dok objava već traje. Težina 2, potvrđeno u kodu.**
`modules/social/blog-authoring/create-blog/create-blog.ts:137-151, 192-206`
- Scenario: „Publish”, spora veza, klik na „Clubs” pre odgovora. `savedContents` se menja tek posle odgovora (:202), pa se otvara dijalog koji kaže da će izmene biti izgubljene. Korisnik bira „Leave without saving”.
- Posledica: zahtev nije prekinut. Blog bude sačuvan i javno objavljen, a poruka je tvrdila suprotno. Zatim :206 odvede korisnika na blog; to vraćanje je postojalo i ranije, pogrešna poruka nije.
- Autor navodi samo kucanje tokom čuvanja; ovde ništa nije kucano.
- Ispravka: u dijalogu, dok je `pending()`, drugi tekst: „Your blog is still being saved. If you leave now, it may still be saved or published.” i dugme „Leave”.

**3-B. „since the last save” kad čuvanja nije bilo. Težina 1, potvrđeno.**
`create-blog.html`, tekst u `#leave-dialog`. Prepisano sa ture. Za nov blog je po pravilu netačno i može da navede na pomisao da nešto jeste sačuvano. Ispravka: „What you wrote here has not been saved and will be lost.”

**3-C. Stara poruka sada protivreči dijalogu. Težina 2, potvrđeno; greška je postojala i pre zakrpe.**
`create-blog.ts:211-214`. Objava ne uspe, nacrt postoji, korisnik menja tekst i ponovo klikne „Publish”, a `update` ne uspe. Piše „It is saved as a draft in My blogs.”, iako nove izmene nisu sačuvane. Dijalog ih posle ispravno prijavi kao nesačuvane. Ispravka: rečenicu dodati samo kad je `!this.hasUnsavedChanges()`, inače „Your latest changes are not saved.”

Provereno i čisto: odjava (`core/header/header.ts:214-217` prvo navigira i staje na „ostani”), neuspela objava bez novih izmena, slika (šalje se odmah po izboru), završetak čuvanja dok je dijalog otvoren. Odstupanje od pravila o `canDeactivate` autor je prijavio.

## Zakrpa 4: mapa tastaturom

**4-A. Na aktivnoj turi sredina mape pobegne, pa Enter čuva pogrešan položaj. Težina 3 bez zakrpe 2, 2 sa njom. Potvrđeno u kodu, nije viđeno uživo.**
`shared/map/location-map/location-map.ts:210-228` (`chooseCentre`), `:248-250` (uslov za `frame`); `modules/exploration/tour-executing/active-tour/active-tour.ts`, `locations`
- **Bez zakrpe 2:** svaka provera na 10 s pravi nov niz `locations`, pa `keepsView` vraća `false` i mapa se ponovo uokviri. Ko strelicama traži mesto gubi ga, a Enter bira novu sredinu.
- **I sa zakrpom 2:** posle uspešnog Entera menja se položaj, a time i `locations` (`[position, next]`). `fitBounds` stavlja sredinu između korisnika i sledeće tačke. Drugi Enter bez pomeranja čuva to mesto kao položaj.
- Mišem se ovo ne dešava na isti način, jer se cilja vidljivo mesto. Zaštita od drugog Entera postoji samo za pinove u nizu.
- Kopija `kopija-p1` već sadrži zakrpu 2 u `active-tour`, pa proba u njoj ne bi pokazala prvi slučaj. Beleška tu zavisnost ne pominje.
- Ispravka: ne uokviravati dok je nišan vidljiv, osim pri prvom crtanju:
  `if (!this.keepsView(...) && (this.previouslyShown === null || !this.host.matches(':focus-visible')))`.
  Rešava oba slučaja i bez zakrpe 2. Cena: nova sledeća tačka može ostati van kadra dok se ne klikne „Show all”.

Drugo nije nađeno. Provereno: Enter na dugmetu ili pinu unutar mape, držanje tastera, mapa samo za čitanje, `maxPins`, prvo postavljanje položaja i centar kruga (sredina ostaje na izabranom mestu). Neprijavljeno kršenje `frontend/AGENTS.md` nije nađeno.

## Zakrpa 5: neizvesna kupovina

**5-A. Poklon kartica: upozorenje nestaje baš pred ponovnu kupovinu. Težina 2, potvrđeno.**
`modules/payment/gift-card-purchasing/gift-cards/gift-cards.ts:189` (`askToBuy` briše `buyError`), isto `:171`
- Scenario: neizvestan ishod, forma ostaje popunjena, a „Buy gift card for 50 EC” je odmah ispod poruke. Klik briše upozorenje i ostavlja samo „Send a 50 EC gift card…? Confirm purchase”.
- Posledica: druga kartica se plaća bez upozorenja u trenutku odluke. Na strani korpe i u zaglavlju upozorenje pravilno ostaje do same kupovine.
- Nije gore nego pre zakrpe, ali zaštita popušta na najvažnijem mestu.
- Ispravka: zaseban signal `purchaseUnconfirmed`, kao u `cart-page.ts:134`, koji briše tek `buy()`.

**5-B. Upozorenje u zaglavlju zastareva. Težina 1, potvrđeno.**
`core/header/cart-preview/cart-preview.ts:77-80, 124`. Briše se samo klikom na link u samoj poruci ili novom kupovinom u panelu. Ko proveri „My trips” iz glavnog menija, ili posle uspešno kupi na strani korpe, i dalje vidi „We could not confirm your purchase”. Obrnuto, klik na „My trips” briše i link ka novčaniku pre nego što je provera gotova. Ispravka: umesto brisanja na klik linka dodati dugme „Dismiss”.

**5-C. Neizvesna kupovina iz zaglavlja ne vidi se na strani korpe. Težina 1, potvrđeno.**
`cart-preview.ts:58-62`: na `/payment/cart` panel se ne otvara, a strana ima svoj signal. Ko posle neizvesne kupovine u panelu ode na stranu korpe, vidi praznu korpu bez objašnjenja, dakle prvobitni S3. Ispravka: jedan signal u servisu `Cart` koji čitaju zaglavlje i strana nije dozvoljen modulu (`AGENTS.md`: modul ne ubrizgava `Cart`), pa je najmanje da se ovo upiše kao poznata rupa.

**5-D. Upozorenje o uplati ostaje i posle poništavanja. Težina 1, potvrđeno.**
`modules/payment/own-wallet/payment-home/payment-home.ts:208-212`. Administrator nađe uplatu u istoriji i poništi je; stoje i „Reversed the 500 EC deposit” i „We could not confirm the deposit… before you deposit again”. Ispravka: `this.depositUnconfirmed.set(null)` u `startReversal`.

Provereno i čisto: 4xx se ne prikazuje kao neizvesno, poruka je iznad svih grana korpe i ostaje tokom pitanja „Buy”, dijalog uplate se zatvara pre poruke. Rečenicu iz `AGENTS.md` o osvežavanju zaglavlja autor je prijavio.
