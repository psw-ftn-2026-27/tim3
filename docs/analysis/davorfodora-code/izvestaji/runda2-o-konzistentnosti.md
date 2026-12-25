# Runda 2: unakrsna provera sekcije 5 (K1-K5, K10, K12, K13)

Metod: ponovno čitanje koda, sa ciljem da se nalaz obori. Ništa nije pokretano; merenje za K1 je koordinatorovo. `app/` znači `frontend/src/app/`.

| ID | Presuda | Težina | Presudan dokaz |
|---|---|---|---|
| K1 | stoji | 3 | `app/shared/map/location-map/location-map.ts:299` |
| K2 | stoji uz ispravku | 3 | `app/modules/exploration/tour-executing/walk-stops/walk-stops.html:2-14` |
| K3 | stoji uz ispravku | 2 umesto 3 | `app/modules/payment/bundle-authoring/bundle-card/bundle-card.html:30` |
| K4 | glavni scenario oboren, ostatak stoji | 2 umesto 3 | `app/modules/exploration/tour-authoring/create-tour/create-tour.ts:517-528` |
| K5 | stoji uz ispravku | 2 umesto 3 | `app/core/header/cart-preview/cart-preview.html:135-137` |
| K10 | stoji uz ispravku | datumi 1; doba dana 2, uslovno | `backend/Modules/Games/Games.Domain/SocialChallenges/ActivePeriod.cs:27` |
| K12 | stoji uz ispravku | 1 umesto 2 | `app/modules/games/social-challenge-playing/play-social-challenge/play-social-challenge.html:119` |
| K13 | oboren | ostatak 1 | `app/modules/games/games-home/games-home.ts:219-220` |

## K1. Stoji, težina 3
Mapa poredi nizove po referenci (`location-map.ts:299`), a `active-tour.ts:79-89` posle svakog čitanja pravi nov niz. Koordinator je uživo izmerio posledicu: zum 13 se pri sledećoj proveri vraća na 15. Isto je i moj S2.

**Predlog radi.** `computed` obaveštava dalje samo kad se vrednost promeni, a brojevi se porede po vrednosti. Zato `locations` ostaje isti niz, `keepsView` vraća `true`, a zahtev za rutu se ne pravi ponovo.

Najmanja izmena u `active-tour.ts`, umesto redova 78-89:

```ts
  // Numbers, so the check every 10 seconds does not give the map new locations while the next
  // key point stays the same; the map would then lose the user's zoom and its street route.
  private readonly nextLatitude = computed(() =>
    this.activeTour.hasValue()
      ? (this.activeTour.value().nextKeyPoint?.location.latitude ?? null)
      : null,
  );
  private readonly nextLongitude = computed(() =>
    this.activeTour.hasValue()
      ? (this.activeTour.value().nextKeyPoint?.location.longitude ?? null)
      : null,
  );

  // The street route runs from the position to the next key point, so it needs both.
  protected readonly locations = computed<MapLocation[]>(() => {
    const position = this.position();
    const latitude = this.nextLatitude();
    const longitude = this.nextLongitude();
    if (latitude === null || longitude === null) {
      return [];
    }
    const next = { latitude, longitude };
    return position === null ? [next] : [position, next];
  });
```

Šablon, uvozi i deljena mapa se ne menjaju. Isečak nije preveden ni pokrenut.

**Šta ostaje i posle izmene:** kad korisnik postavi poziciju, kadar se i dalje vraća, jer je pozicija deo niza `locations`. To se dešava na korisnikov klik, a ne samo od sebe. Izmena ne rešava S1: posle neuspelog upita cela stranica i dalje nestaje.

## K2. Stoji uz ispravku, težina 3
- **Potvrđeno:** aktivna tura nigde ne prikazuje opis ni sliku dostignute tačke. `walk-stops.html:2-14` daje ime, vreme i tajnu, iako `landing.html:22` obećava „the next part of the story".
- **Ispravka:** tajna i dostignuta tačka ne nestaju. Trajno stoje pod „Your walk"; nestaje samo poruka „You reached X". Naslov „lako se propuste" je zato tačan za položaj na telefonu, ali to treba videti na ekranu.
- **Predlog radi za kupljenu turu.** `stops()` je tipa `PreviewKeyPointDto[]` i ima `description` i `imageAddress`. Poslednja dostignuta tačka je `stops()[reachedKeyPoints.length - 1]`, jer server tačke upisuje redom (`backend/Modules/Exploration/Exploration.Domain/TourExecutions/TourProgress.cs`), a `laterStops` se već oslanja na isti redosled.
- **Dopuna:** poslednju tačku ture ovo ne pokriva, jer stranica tada prelazi na završen obilazak.

## K3. Stoji uz ispravku, težina 2
- **Potvrđeno:** `Bundle.Publish` dozvoljava samo nacrt (`EnsureDraft`), API nema povratak iz arhive, a pitanje u `bundle-card.html:30` to ne kaže. Tura se može vratiti.
- **Zašto 2:** autor gubi ime, opis, cenu i izbor tura jednog paketa. Arhiviran paket i dalje može da otvori („View", `:70-73`) i da ga prepiše. Blog upozorava jasno (`my-blogs.html:152-153`), pa tamo ostaje samo razlika između „Archive" i „Closed".
- **Dopuna:** isti propust ima i arhiviranje društvenog izazova. Red nudi „Confirm archive" bez rečenice da je radnja nepovratna (`social-challenge-list.html:92-112`), iako to piše u komentaru u kodu.
- **Predlog radi.** „It cannot be published again." je tačno i dovoljno. Istu rečenicu treba dodati i društvenom izazovu.

## K4. Glavni scenario je oboren, težina 2
- **Oboreno:** nacrt sa opisom kraćim od 100 znakova ne može da se sačuva iz ovog obrasca. `canSave()` (`create-tour.ts:517-528`) prolazi kroz prve četiri stavke spiska uslova, a stavka za opis je ispunjena tek od 100 znakova (`:214-218`). Polje ima i `minLength` (`:93`). Poruka „Create a new tour instead" (`create-tour.html:84-89`) zato važi samo za nacrte nastale mimo ovog obrasca, na primer ranije ili preko API-ja.
- **Ostaje:** ime, opis, težina, oznake i veličina grupe se posle čuvanja ne menjaju. API nema metodu za to (`TourAuthoringController.cs:25-59`). Cena se ne čuva.
- **Zašto 2:** obe stvari pišu na stranici pre klika (`create-tour.html:193-197` i `:421`).
- **Predlog ne vredi:** pitanje „This description is too short… Save anyway?" ne bi se nikad pojavilo. Umesto njega, upozorenje iz `:193-197` ponoviti uz dugme „Save draft", koje je u drugoj koloni, a na telefonu daleko od upozorenja.

## K5. Stoji uz ispravku, težina 2
- **Potvrđeno:** brza korpa vodi u novčanik (`cart-preview.html:135-137`), a novčanik istraživača prikazuje stanje i istoriju, bez reči o dopuni (`payment-home.html:195-211`; `wallet-history.html:4-11`).
- **Zašto 2:** korisnik ni uz savršen tekst ne može sam da dopuni novčanik, pa nalaz ne zaustavlja kupovinu, nego krije objašnjenje. Link ka punoj korpi stoji odmah ispod (`cart-preview.html:169-171`), a tamo objašnjenje postoji (`cart-page.html:280-284`).
- **Predlog radi.** Bolje je dodati istu rečenicu i u novčanik, jer korisnik tamo dolazi i bez korpe. To je fajl tima payment.
- **Izjednačavanje dugmadi** je odvojen, sitan nalaz (1) i ne treba ga vezivati za ovaj.

## K10. Stoji uz ispravku
- **Datumi (težina 1):** razlika `en-GB` i `en-US` je potvrđena, na primer `my-tours.ts:53` i `my-blogs.ts:73`. Mesec je ispisan slovima, pa datum ne može pogrešno da se pročita. Zato je sitno. Dve funkcije u `shared/util/` rade, ali je to odluka platforme.
- **Doba dana (težina 2, uslovno):** server računa po svom lokalnom satu (`ActivePeriod.cs:27`), a klijent po satu pregledača (`games-home.ts:259-263`). U pretraženom kodu (Games, Shared, Host.Api) nije nađeno podešavanje zone. Kad server i pregledač rade na istom računaru, greške nema.
- **Predlog radi delimično:** ispisana zona objašnjava vreme, ali „Open now" i dalje računa pregledač. Potpuno rešenje je da server pošalje da li je izazov otvoren, a to je izmena DTO-a u modulu Games.

## K12. Stoji uz ispravku, težina 1
- **Potvrđeno:** `ExceptionHandlingMiddleware.cs` šalje tekst izuzetka, a `server-message.ts:4-11` ga prikazuje. „The execution has expired" vidi svaki igrač čiji izazov istekne (`play-social-challenge.html:119`).
- **Oboren scenario:** glasanje za obrisan blog ne može da se desi. U API-ju modula Social nema brisanja bloga, samo komentara. GUID može da se vidi kod obrisanog kluba (`ClubMembershipService.cs:55`), jer se klub briše (`ClubManagementController.cs:46`).
- **Zašto 1:** rečenica ispod naslova o isteku jasno kaže šta se desilo i šta dalje (`play-social-challenge.html:120-123`), a GUID je redak.
- **Predlog radi.** Dovoljno je promeniti tekstove. Testove koji možda proveravaju stare poruke nisam tražio.

## K13. Oboren
- **Presudno:** mapa nije sakrivena. `games-home.ts:219-220` glasi „Nothing starts without a position, so the map is open on every visit." i `mapOpen = signal(true)`. Dugme na početku piše „Hide map", a iznad mape stoji „Zoom in and click the map to set your position, then start." (`games-home.html:154-156`). Fajl je poslednji put menjan 23. 12, pre pisanja izveštaja, pa nalaz nije tačan ni za tadašnje stanje.
- **Ostaje (težina 1):** pozicija postavljena na drugoj stranici starija je od 30 s i kviz odgovara „Please update your location.", a pravilo se ne objašnjava. Šalje se ponovo samo pozicija postavljena na ovoj stranici (`games-home.ts:285-306`). Kartica odmah nudi dugme koje vodi na mapu (`game-card.html:36-43`).
- **Predlog nije potreban:** dugme umesto teksta u `:126` vodilo bi na mapu koja je već otvorena. Za ostatak je dovoljno „Your position is older than 30 seconds. Set it again on the map."

## Posledica za zbirni izveštaj
- K1 i S2 spojiti u jedan nalaz, sa izmenom iznad.
- K13 izbaciti, a K4 preformulisati bez priče o kratkom opisu.
- Težinu 3 iz ovog skupa zadržavaju samo K1 i K2.
