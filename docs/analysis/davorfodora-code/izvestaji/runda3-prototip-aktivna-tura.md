# Runda 3: pokušaj obaranja prototipa za aktivnu turu

Predmet: `active-tour.ts` iz `kopija/frontend/src/app/modules/exploration/tour-executing/active-tour/` i `prototip/2-aktivna-tura.patch`. Metod: čitanje koda, backenda i izvora Angular `httpResource`. Ništa nije pokretano. Uživo izmereni rezultati (zum ostaje, jedan zahtev za rutu, oporavak posle prekida od 12 s) su koordinatorovi i ovde se ne osporavaju.

**Zaključak:** popravka mape (S2) je ispravna. Popravka prekida (S1) radi kad padne provera, ali ima jednu novu grešku (P1) i ne pokriva slučaj kad padne samo čitanje ture (P2). P1 treba ispraviti pre predaje.

## Greške

| ID | Težina | Greška | Mesto | Poreklo |
|---|---|---|---|---|
| P1 | 3 | Svaka greška provere osim 404 glasi „No connection" | `active-tour.ts:234-238` | novo u prototipu |
| P2 | 2 | Kad padne samo čitanje ture, cela stranica i dalje nestaje | `active-tour.ts:242`, `:204`; `active-tour.html:11` | ostatak S1 |
| P3 | 2 | „Your progress is safe" obećava previše | `active-tour.ts:236` | novo u prototipu |
| P4 | 1 | Ponovni pokušaj na 10 s smenjuje karticu greške i skelet | `active-tour.ts:223-224`; `active-tour.html:8` | novo u prototipu |
| P5 | 1 | Dve provere koje se preklope mogu da ponove staru poruku | `active-tour.ts:228`, `:241` | postojalo, ostalo |
| P6 | 1 | Provera u toku može da skrene navigaciju posle napuštanja ture | `active-tour.ts:231-242` | postojalo, ostalo |
| P7 | 1 | Postavljanje pozicije i dalje vraća kadar mape | `active-tour.ts:92-101` | postojalo, ostalo |
| P8 | 1 | Komentari ne odgovaraju kodu | `active-tour.ts:125`, `:214-216` | novo u prototipu |

### P1. Svaka greška provere osim 404 glasi „No connection"
- **401:** provera dobije 401, stranica napiše da nema veze i izađe pre `reload()`. Pre prototipa je `reload()` u `finally` doveo do kartice „Log in". Sada se bez zakrpe 1 ta kartica ne pojavljuje, a poruka se ponavlja dok korisnik ne ode. Sa zakrpom 1 traka za prijavu se pojavi, ali pored nje piše pogrešan razlog.
- **403:** isto, pa se ne vidi „Only explorers can go on tours".
- **400:** server odgovara „Set your position on the map first." (`TourExecutingService.cs`, `GetPositionAsync`). Ta poruka je izgubljena, a jedina kaže šta treba uraditi. Pozicija se proverava pre aktivne ture. Zato korisnik bez pozicije neće saznati ni da je tura napuštena u drugoj kartici.
- **500:** veza postoji, a poruka kaže suprotno.

Najmanja ispravka, umesto `catch` bloka:

```ts
    } catch (failure) {
      const status = failure instanceof HttpErrorResponse ? failure.status : 0;
      // The reload shows why there is nothing to check: no session, no right or no active tour.
      if (![401, 403, 404].includes(status)) {
        this.checkError.set(
          serverMessage(
            failure,
            'The connection was lost, so stops you pass now may not count. Trying again every 10 seconds.',
          ),
        );
        return;
      }
    }
```

`serverMessage` daje tekst servera za 400 i 500, a rezervni tekst kad odgovora nema. Uz zakrpu 1 postoji cena: posle 401 pri čitanju stranica prikaže karticu „Log in", a `:223` namerno ne pokušava ponovo. Kad se korisnik prijavi kroz traku, kartica ostaje do osvežavanja. Ako obe zakrpe idu zajedno, iz spiska u `:223` treba izbaciti 401.

### P2. Kad padne samo čitanje ture, cela stranica i dalje nestaje
- **Provera uspe, čitanje padne:** `hasValue()` postaje `false` i šablon prelazi na karticu greške. Oporavak dolazi sam pri sledećoj proveri, što je bolje nego pre. Mapa se ipak pravi ispočetka, pa se zum gubi.
- **Napuštanje bez veze:** `catch` u `abandon()` (`:204`) i dalje zove `reload()`. Kad nema mreže, i on padne, pa se stranica zameni karticom. Sa njom nestane i „Could not leave the tour." (`active-tour.html:150-152`).
- **Zašto merenje to nije pokazalo:** u potpunom prekidu prvo padne provera, pa do čitanja ne dođe.

Najmanja ispravka je obrazac iz `play-social-challenge.ts:36-47` i `:88-92`:

```ts
  // The last tour the server sent. A failed refresh empties the resource, so the page keeps the
  // tour here and goes on showing it while the connection is down.
  protected readonly lastTour = signal<ActiveTourDto | null>(null);
  protected readonly loadFailed = computed(
    () =>
      this.activeTour.error() !== undefined &&
      (this.lastTour() === null || [401, 403, 404].includes(this.activeTourErrorStatus() ?? 0)),
  );
```

U konstruktoru se dodaje:

```ts
    effect(() => {
      if (this.activeTour.hasValue()) {
        this.lastTour.set(this.activeTour.value());
      }
    });
```

Ostalo su zamene: šablon koristi `loadFailed()` umesto `activeTour.error()` i `lastTour()` umesto `activeTour.value()`, a `computed` signali i `check()` čitaju `lastTour()`. Dva broja za mapu ostaju potrebna, jer je i `lastTour` svaki put nov objekat. Ovaj `effect()` već ima presedan u repozitorijumu, ali `AGENTS.md` traži razlog, pa komentar iznad signala treba da ostane.

Ako se ovo ne radi, u odbrani treba reći da je S1 rešen za prekid provere, a ne u potpunosti.

### P3. „Your progress is safe" obećava previše
Već dostignute stanice jesu sačuvane. Stanica pored koje korisnik prođe bez veze nije: provera čita poziciju sačuvanu na serveru, a nova pozicija bez mreže ne može da se sačuva. Korisnik zbog te rečenice nema razloga da se vrati. Ispravka je tekst iz P1, isti po smislu kao u društvenom izazovu.

### P4. Ponovni pokušaj na 10 s smenjuje karticu greške i skelet
Ako prvo učitavanje padne, svaki pokušaj uđe u granu `isLoading() && !hasValue()`. Kartica nestane, vidi se skelet, pa se kartica vrati. Dugme „Try again" se pravi ponovo, pa gubi fokus, a čitač ekrana može svaki put da pročita grešku. `error()` ostaje popunjen dok traje ponovni zahtev (`_resource-chunk.mjs`, `state` i `error`), pa je dovoljan jedan uslov u `active-tour.html:8`:

```html
  @if (activeTour.isLoading() && !activeTour.hasValue() && !activeTour.error()) {
```

Cena: ni ručni „Try again" tada ne pokazuje da nešto traje.

### P5. Dve provere koje se preklope
Tajmer ne čeka prethodnu proveru. Provera A krene sa N dostignutih stanica i kasni. Provera B u međuvremenu završi, a stranica učita N+1. Kad A završi, `reachedCount` se vrati na staro N i „You reached X." se pojavi ponovo. Napredak na serveru nije ugrožen. Ispravka je obično polje `private checking = false`: na početku `check()` izlazi ako je `true`, a vraća se na `false` u `finally`. Cena: dok jedan zahtev visi, nema novih provera.

### P6. Provera u toku i napuštanje ture
Provera je poslata, korisnik potvrdi napuštanje, a zatim odgovor na proveru stigne kao 404. `reload()` vrati 404 i `effect` vodi na stranicu obilaska, dok `abandon()` vodi na stranicu ture. Koja će pobediti zavisi od redosleda. Ispravka je red `if (this.abandonPending()) { return; }` ispred `:241`.

### P7. Postavljanje pozicije vraća kadar mape
Pozicija je deo niza `locations`, pa nov klik daje nov niz i `fitBounds`. Mapa ima pravilo da zadrži pogled kad se pomeri samo pozicija (`location-map.ts:286-303`), ali ovde ne važi. To se dešava na klik korisnika, pa ne bih širio ovu izmenu; treba ga navesti kao poznato ograničenje.

### P8. Komentari
- `:214-216`: „After a lost connection the page keeps showing the tour" važi samo ako padne provera, dok se ne uradi P2.
- `:125`: `reachedCount` sada pamti stanje pre poslednje **uspešne** provere, a ne pre poslednje.
- `:78`, `:214` i `:215` imaju 101-102 znaka, a `printWidth` je 100. Prelomiti ih ručno.

## Provereno i ispravno
- **Poslednja stanica:** provera uspe, čitanje vrati 404, `executionId` je već postavljen i `effect` vodi na završen obilazak. Radi i kad se odgovor na proveru izgubi: sledeća provera vrati 404. Ako tada padne čitanje, sledeći pokušaj ga ponovi.
- **Napuštanje u drugoj kartici:** provera vrati 404, čitanje vrati 404, stranica prelazi na taj obilazak. Izuzetak je korisnik bez pozicije (P1).
- **Izgubljen odgovor na proveru koja je upisala stanicu:** `reachedCount` se ne menja, pa sledeća uspešna provera prikaže „You reached X.", samo kasnije. Ovo je bolje nego pre.
- **Trajanje poruke „You reached X.":** i dalje do sledeće uspešne provere, oko 10 s. Prototip to ne menja.
- **401 i 403 pri čitanju ture:** prikazuju svoje kartice i ne pokušavaju ponovo. Problem je samo 401 i 403 pri proveri (P1).
- **Brojevi za mapu:** poređenje po vrednosti radi, a `hasValue()` sprečava čitanje vrednosti neuspelog zahteva.
- **Pravila iz `frontend/AGENTS.md`:** tajmer je na stranici i gasi se, nema novih biblioteka ni konstrukcija, komande su u servisu grupe. Deljena mapa se ne menja.

## Preporučen redosled
1. P1 i P3, jedna izmena `catch` bloka.
2. P2, da S1 bude zaista zatvoren.
3. P4, P5, P6 i P8, po jedan mali red ili uslov.
4. P7 samo zabeležiti.

Isečci nisu prevedeni ni pokrenuti. Posle izmene treba ponovo izmeriti četiri slučaja: 401 pri proveri, 400 pri proveri, uspešnu proveru sa palim čitanjem i napuštanje bez veze.
