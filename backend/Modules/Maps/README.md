# Modul Maps

Modul Maps je platformski modul zadužen za pešačku putanju po ulicama, za trenutnu poziciju korisnika, za naziv mesta na zadatim koordinatama i za kvartove grada. Sastoji se od tri projekta. Projekat `Maps` sadrži sam modul, projekat `Maps.Contracts` kontrakt `IMapsApi` preko kog drugi moduli čitaju poziciju i kvartove i traže mesto, a projekat `Maps.Tests` njegove testove. Studenti ovaj modul koriste kroz njegove krajnje tačke i kontrakt, ali ga ne menjaju i iz svojih modula referenciraju samo `Maps.Contracts`.

## Problem koji rešava

Više funkcionalnosti prikazuje putanju na mapi: tura, igra, klub. Prava linija između dve lokacije ne kaže kuda turista zaista ide ni koliko je put dug. Za putanju po ulicama treba spoljni servis za pronalaženje puta, a on ima svoja pravila korišćenja i svoj format odgovora. Kada bi svaki tim sam povezivao servis, svaki bi ga povezao drugačije, a zajednički servis bi dobijao više zahteva nego što dozvoljava.

Zato servis poziva jedan modul. On primi lokacije redom obilaska, pita servis za pešački put i vrati tačke linije i njenu dužinu u kilometrima. Modul ne poznaje nijedan entitet drugih modula: prima samo spisak lokacija, nikada turu ili igru.

Funkcionalnosti koje zavise od toga da je korisnik na mestu (E22, G21, G22) traže trenutnu poziciju korisnika. Dok izvor pozicije nije telefon, korisnik je postavlja klikom na mapu. Modul čuva poziciju i daje je drugim modulima tako da oni ne znaju kako je postavljena, pa izvor pozicije može da se zameni bez izmene modula koji je čitaju.

Neke funkcionalnosti treba da kažu gde je nešto: u kom gradu i kojoj državi. Taj podatak se dobija obrnutim geokodiranjem, kada se spoljnom servisu pošalju koordinate, a on vrati naziv mesta. Kao i kod putanje, servis poziva samo modul Maps, a drugi moduli dobijaju samo nazive, kroz kontrakt.

Grad se deli na kvartove, a podelu određuje administrator. Modul čuva kvartove na jednom mestu, da bi svi moduli koristili istu podelu. Koji izazov pripada kom kvartu i ko je kvart osvojio nije pravilo ovog modula, već modula Games.

## Pravila

Modul vraća putanju samo kada važi sledeće:

- zahtev šalje prijavljen korisnik, bilo koje uloge;
- zahtev nosi bar dve lokacije;
- svaka lokacija ima širinu između −90 i 90 i dužinu između −180 i 180, kao i pozicija; neispravna putanja se odbija pre nego što se servis pita;
- servis za pronalaženje puta odgovori i nađe pešački put za svaki deo putanje.

Kada servis ne nađe put za bilo koji deo, upit završava greškom „puta nema“. Kada servis ne odgovori ili odbije zahtev ni posle ponovljenih pokušaja (na primer zbog prekoračenja, HTTP 429), upit završava greškom „servis trenutno nije dostupan“. Modul nikada ne vraća praznu ili delimičnu putanju.

Spoljni servis je javni OSRM server `https://routing.openstreetmap.de` sa pešačkim profilom, bez naloga i ključa. Njegovi uslovi korišćenja dozvoljavaju najviše jedan zahtev u sekundi i traže atribuciju OpenStreetMap-a, koju već prikazuje deljena mapa. Zato modul sve lokacije šalje u jednom zahtevu, nikada po jedan zahtev za svaki deo puta.

Oba spoljna servisa modul poziva kroz zajedničku podršku za spoljne servise (`Shared.Infrastructure/ExternalServices`, vidi njen README). Adresa, `User-Agent`, vremena čekanja, broj ponovljenih pokušaja i ograničenje od jednog zahteva u sekundi su u `Host.Api/appsettings.json`, pod `ExternalServices:Osrm` i `ExternalServices:Nominatim`. Nijedan servis ne traži ključ. Zahtevi preko ograničenja čekaju u redu, pa korisnik koji traži putanju dok je traži i neko drugi čeka malo duže, ali ne dobija grešku.

OSRM server prihvata samo vezu preko TLS 1.3. Na macOS-u .NET TLS 1.3 podržava samo kroz Apple Network.framework, pa `Host.Api/Properties/launchSettings.json` postavlja promenljivu `DOTNET_SYSTEM_NET_SECURITY_USENETWORKFRAMEWORK=1`. Ko server pokreće bez tog profila, na macOS-u uvek dobija prave linije, jer veza sa OSRM-om ne uspeva.

## Pravila pozicije

- Server čuva tačno jednu trenutnu poziciju po korisniku: geografsku širinu, dužinu, korisnika i vreme postavljanja. Nova pozicija zamenjuje prethodnu, a istorija se ne čuva.
- Prijavljen korisnik, bilo koje uloge, postavlja samo sopstvenu poziciju; korisnik stiže iz prijave, a ne iz zahteva. Vreme postavljanja daje server.
- Širina mora biti između −90 i 90, a dužina između −180 i 180.
- Pozicija važi dok korisnik ne postavi novu. Vreme postavljanja se čuva da bi modul koji je čita sam odlučio o svežini.
- Modul Maps ne odlučuje da li je korisnik blizu nečega. Pravila blizine pripadaju modulu koji poseduje posledicu.

## Pravila mesta

- Modul vraća grad i državu na zadatim koordinatama. Grad je naselje bilo koje veličine: grad, varošica ili selo. Kada tačka nije u naselju, grad je prazan, a država postoji.
- Kada servis ne zna nijedno mesto na tački (na primer na moru), modul vraća „mesta nema“. Kada servis ne odgovori ili odbije zahtev, modul vraća „nije dostupno“, a ne izuzetak.
- Širina mora biti između −90 i 90, a dužina između −180 i 180, isto kao kod pozicije. Opseg se proverava pre zaokruživanja.
- Modul servis pita za koordinate zaokružene na dve decimale, oko jednog kilometra. Tačke toliko blizu dobijaju isto mesto, pa tačka uz granicu grada može da dobije susedni grad.
- Nazivi su na srpskom latiničnom pismu kada ga OpenStreetMap ima, a inače na lokalnom jeziku.

Spoljni servis je javni Nominatim server `https://nominatim.openstreetmap.org`, bez naloga i ključa. Njegovi uslovi korišćenja dozvoljavaju najviše jedan zahtev u sekundi, traže da zahtev nosi `User-Agent` sa imenom aplikacije i traže atribuciju OpenStreetMap-a. Zato modul čuva pronađena mesta u kešu (vidi „Keš mesta“), a moduli koji ga koriste ne pitaju za mesto u petlji, za mnogo tačaka odjednom.

## Pravila kvartova

- Kvart ima naziv i granicu. Granica je niz od 3 do 30 tačaka, redom postavljanja, i zatvara se od poslednje tačke do prve.
- Sve kvartove dobija svaki prijavljen korisnik, bilo koje uloge. Kvart dodaje, menja i briše samo administrator.
- Naziv je obavezan i jedinstven. Pri poređenju se ne razlikuju velika i mala slova ni razmaci na početku i kraju, a naziv se čuva bez tih razmaka.
- Ivice jedne granice se ne seku i ne dodiruju, osim što se susedne ivice nastavljaju jedna na drugu. Zato se odbija i granica koja dva puta prolazi kroz istu tačku ili čije su sve tačke na istoj pravoj.
- Dva kvarta nemaju zajedničku površinu, a smeju da dele tačke, cele ivice i delove ivica. Kada se kvart preklapa sa drugim, poruka navodi naziv drugog kvarta.
- Koordinate su realni brojevi, pa tačka na tuđoj ivici retko leži tačno na njoj. Zato se rastojanje do 0,000000001 stepena, oko desetine milimetra, računa kao dodir, a ne kao preklapanje.
- Ista pravila važe pri dodavanju i pri izmeni. Izmenjen kvart se ne poredi sa svojom starom verzijom.
- Izmena menja naziv i pomera tačke, a ne menja identitet kvarta, broj tačaka ni susedne kvartove. Zajednička granica se zato pomera u dva čuvanja: prvo se jedan kvart smanji, pa se drugi proširi.
- Brisanje je trajno.
- Lokacija pripada kvartu kada je unutar njegove granice ili na njoj. Lokacija na zajedničkoj granici pripada kvartu čiji je identifikator prvi po redu, jer se identifikator ne menja, pa je odgovor isti i kada se kvart preimenuje.
- Provera prema ostalim kvartovima važi za kvartove sačuvane u trenutku zahteva. Dva zahteva poslata istovremeno ne vide jedan drugi, pa mogu da sačuvaju kvartove koji se preklapaju ili imaju isti naziv.

## Krajnje tačke

- `GET /api/maps/walking-routes?locations[0].latitude=45.2671&locations[0].longitude=19.8335&locations[1].latitude=45.2551&locations[1].longitude=19.8451` prima lokacije redom obilaska i vraća `{ "points": [{ "latitude": ..., "longitude": ... }], "lengthInKilometres": ..., "isStale": ... }`. Kada zahtev nosi manje od dve lokacije ili lokaciju van dozvoljenog opsega, vraća odgovor sa statusnim kodom 400, a servis se ne pita. Kada servis ne nađe put, vraća odgovor sa statusnim kodom 404. Kada servis ne odgovori ili odbije zahtev, vraća ranije pronađenu putanju sa `"isStale": true` (vidi „Poslednji poznati odgovor“), a kada takve nema, odgovor sa statusnim kodom 503.
- `PUT /api/maps/user-positions/me` sa telom `{ "latitude": 45.2551, "longitude": 19.8451 }` postavlja poziciju prijavljenog korisnika i vraća odgovor sa statusnim kodom 204. Kada su koordinate van dozvoljenog opsega, vraća odgovor sa statusnim kodom 400.
- `GET /api/maps/user-positions/me` vraća poziciju prijavljenog korisnika, `{ "latitude": ..., "longitude": ..., "setAt": "..." }`. Kada korisnik još nije postavio poziciju, vraća odgovor sa statusnim kodom 404, nikada podrazumevanu lokaciju.
- `GET /api/maps/neighbourhoods` vraća sve kvartove, poređane po nazivu, `[{ "id": "...", "name": "...", "points": [{ "latitude": ..., "longitude": ... }] }]`. Tačke su redom postavljanja.
- `POST /api/maps/neighbourhoods` sa telom `{ "name": "...", "points": [{ "latitude": ..., "longitude": ... }] }` dodaje kvart i vraća njegov identifikator i statusni kod 201. Kada kvart krši neko pravilo, vraća odgovor sa statusnim kodom 400 i razlogom.
- `PUT /api/maps/neighbourhoods/{id}` sa istim telom menja kvart i vraća odgovor sa statusnim kodom 204. Kada izmena krši neko pravilo, vraća odgovor sa statusnim kodom 400 i razlogom, a kada kvart ne postoji, 404.
- `DELETE /api/maps/neighbourhoods/{id}` briše kvart i vraća odgovor sa statusnim kodom 204, a kada kvart ne postoji, 404.

Obe krajnje tačke pozicije služe samo stranici na kojoj korisnik postavlja poziciju. Moduli poziciju nikada ne čitaju kroz njih, već kroz kontrakt.

## Kontrakt

`Maps.Contracts` sadrži interfejs `IMapsApi` sa četiri metode:

- `GetCurrentPositionAsync(Guid userId)` vraća `CurrentPosition` (širina, dužina i vreme postavljanja) ili `null` kada korisnik nema poziciju. Kontrakt ne vraća podrazumevanu lokaciju ni izvor pozicije.
- `FindPlaceAsync(double latitude, double longitude)` vraća `PlaceLookup` sa statusom `PlaceLookupStatus`: `Found` sa mestom `Place` (grad, koji može biti `null`, i država), `NoPlace` kada na tački nema mesta, ili `Unavailable` kada servis trenutno nije dostupan. Nedostupan servis je odgovor, a ne izuzetak, pa modul koji pita ne pada samo zato što naziv mesta trenutno nedostaje. Za koordinate van dozvoljenog opsega baca `DomainException`, proverenu na koordinatama kako su poslate, pre zaokruživanja, i tada ne pita servis. Mesto nema krajnju tačku, pa ga stranica dobija samo kroz krajnju tačku modula koji ga koristi.
- `GetNeighbourhoodsAsync()` vraća sve kvartove kao listu `NeighbourhoodArea`: identifikator, naziv i tačke granice redom postavljanja. Identifikator ostaje isti posle izmene kvarta, a obrisanog kvarta nema u listi. Boju kvarta i ko ga je osvojio vodi modul koji pita.
- `FindNeighbourhoodIdsAsync(List<MapLocation> locations)` za svaku lokaciju, istim redom, vraća identifikator kvarta kom pripada ili `null` kada je van svih kvartova. Kvartove čita jednom za ceo poziv, pa modul šalje sve lokacije odjednom, a ne jednu po jednu u petlji. Kada je bar jedna lokacija van dozvoljenog opsega, baca `DomainException`. Odgovor važi za trenutne granice: kada administrator pomeri granicu, lokacija može da pripadne drugom kvartu.

Modul koji koristi kontrakt referencira `Maps.Contracts` iz svog `Application` projekta i ubrizgava `IMapsApi`, kao i kontrakt bilo kog drugog modula; svaka izmena kontrakta dogovor je među timovima.

## Kako modul koristi putanju

1. Stranica modula prosledi lokacije deljenoj komponenti mape i izabere prikaz po ulicama.
2. Komponenta mape pošalje lokacije na `GET /api/maps/walking-routes` i iscrta liniju iz vraćenih tačaka.
3. Kada upit završi greškom, komponenta crta prave linije i javlja stranici da putanja nije po ulicama.

Modul nikada ne referencira projekat `Maps` i ne poziva njegove klase, već samo `Maps.Contracts`. Arhitektonski testovi u `Host.Tests` proveravaju da nijedan modul ne zavisi od projekta `Maps` i da `Maps.Contracts` ne zavisi ni od čega.

## Keš pešačke putanje

Ista putanja se ne traži ponovo od OSRM-a, pa server ređe udara u ograničenje od jednog zahteva u sekundi, a turista ređe vidi prave linije.

- `WalkingRoutesQueries.GetAsync` prvo pogleda keš. Kada putanja postoji, vraća je bez pitanja OSRM-a; kada ne postoji, pita OSRM i čuva samo pronađenu putanju. Odgovor „puta nema“ i neuspeo ili odbijen zahtev se ne čuvaju, pa sledeći zahtev ponovo pita OSRM.
- Ključ je `RouteLocations`: iste lokacije istim redom, poređene tačno onako kako su poslate. Putanje A→B i B→A su dva različita unosa.
- Unos traje 24 sata, a keš čuva najviše 1000 putanja; kada je pun, izbacuje putanju koja najduže nije korišćena. Oba podešavanja su u `Host.Api/appsettings.json`, pod `Caching:WalkingRoutes`.
- Keš je u memoriji jedne instance servera i prazni se pri ponovnom pokretanju. U integracionim testovima `Reseed` ga prazni pre svakog testa.
- Odgovor iz keša je isti kao odgovor OSRM-a, pa se krajnja tačka i kontrakt ne menjaju.
- Zahtevi za istu putanju koji stignu dok je poziv OSRM-u u toku ne prave svoj poziv, već čekaju taj i dobijaju njegov rezultat, pa i neuspeh. To radi zajednička klasa `SingleFlight` iz `Shared.Infrastructure`; pronađena putanja se upisuje u keš pre nego što čekajući zahtevi dobiju rezultat. Svaki zahtev i dalje prvo pita keš, pa se broji kao pogodak ili promašaj kao i do sada: pet istovremenih zahteva su pet promašaja i jedan poziv OSRM-u.

## Keš mesta

Isto mesto se ne traži ponovo od Nominatima, pa server ređe udara u ograničenje od jednog zahteva u sekundi.

- `MapsApi.FindPlaceAsync` prvo pogleda keš. Kada mesto postoji, vraća ga bez pitanja Nominatima; kada ne postoji, pita Nominatim i čuva samo pronađeno mesto. Odgovor „mesta nema“ i neuspeo zahtev se ne čuvaju.
- Ključ su koordinate zaokružene na dve decimale, iste one za koje se pita servis.
- Unos traje 7 dana, a keš čuva najviše 10000 mesta. Oba podešavanja su u `Host.Api/appsettings.json`, pod `Caching:Places`. Keš se, kao i svaki `NamedCache`, vidi i prazni u pregledu keševa administratora.
- Pozivi za isto mesto koji stignu dok je poziv Nominatimu u toku čekaju taj poziv, kao kod putanje.

## Poslednji poznati odgovor

Turista dobija putanju, a drugi modul mesto, i kad spoljni servis kratko ne radi ili je potrošio dnevnu kvotu.

- Svaka pronađena putanja i svako pronađeno mesto upisuju se i u zaseban keš poslednjeg poznatog odgovora: `WalkingRoutesLastKnown` (7 dana, najviše 1000 putanja) i `PlacesLastKnown` (30 dana, najviše 10000 mesta), pod `Caching` u `Host.Api/appsettings.json`. Unos u njemu traje duže od svežeg, a server ne pokreće ako nije tako.
- Kada je ishod „nije dostupan“ sa razlogom `Unavailable` ili `QuotaExhausted`, vraća se poslednji poznati odgovor ako postoji. Za razlog `NotConfigured` se ne vraća, jer servis bez ključa nikad nije odgovorio.
- Putanja iz ovog keša stiže sa `"isStale": true`. Mesto stiže kao običan `Found`, bez oznake: ime grada ne zastareva, a modul koji pita kroz kontrakt ne zna da keš postoji, pa se kontrakt ne menja.
- Odgovor „nema rezultata“ se ne čuva ni ovde, pa se nikad ne vraća kao zastareo.
- Oba keša se vide i prazne u pregledu keševa administratora zasebno: pražnjenje svežeg keša ne prazni keš poslednjeg poznatog odgovora.

## Odstupanje od strukture modula

Kao i Identity, modul ima jedan projekat sa direktorijumima `Api`, `Core` i `Infrastructure`, umesto pet projekata, i poseban projekat `Maps.Contracts` za kontrakt. Putanja se ne čuva u bazi, već u kešu u memoriji servera (vidi „Keš pešačke putanje“). Pozicija i kvartovi se čuvaju u sopstvenoj šemi `maps`.

- `Core` sadrži vrednosni objekat `RouteLocations`, koji u konstruktoru proverava da putanja ima bar dve lokacije i da je svaka u dozvoljenom opsegu (pravilo vrednosnog objekta `Coordinates`), kopira listu lokacija i poredi se po lokacijama redom, grupu slučajeva korišćenja `WalkingRoutes` (klasa `WalkingRoutesQueries` i DTO strukture `LocationDto` i `WalkingRouteDto`), interfejs `IRoutingService` za spoljni servis za pronalaženje puta i interfejs `IWalkingRouteCache` za keš putanja.
- `Infrastructure` sadrži adapter `OsrmRoutingService`, koji kroz `HttpClient` iz zajedničke podrške šalje sve lokacije OSRM serveru u jednom zahtevu i njegov odgovor prevodi u `WalkingRouteDto`, a metre u kilometre. `IRoutingService` vraća zajednički ishod `ExternalServiceResult`: samo OSRM-ov odgovor da puta nema (kod `NoRoute` ili `NoSegment`) postaje „nema rezultata“, a svaki drugi neuspeh servisa „nije dostupan“, pa i odgovor `Ok` bez linije ili sa tačkom bez obe koordinate, jer je takav odgovor pokvaren. `WalkingRoutesQueries` „nema rezultata“ prevodi u `NotFoundException`, a „nije dostupan“ u `ServiceUnavailableException`. Tu je i adapter `WalkingRouteCache`, koji `IWalkingRouteCache` implementira preko dve instance zajedničke klase `NamedCache` iz `Shared.Infrastructure`: sveže i one sa poslednjim poznatim odgovorom.
- `Core` sadrži i agregat `UserPosition` (jedan po korisniku, sa metodom `MoveTo` za novo postavljanje), vrednosni objekat `Coordinates`, koji u konstruktoru proverava opseg širine i dužine, interfejse `IUserPositionRepository`, `IUserPositionReadRepository` i `IUnitOfWork`, grupu slučajeva korišćenja `UserPositioning` (klase `UserPositioningService` i `UserPositioningQueries` i DTO strukture `SetUserPositionDto` i `UserPositionDto`) i klasu `MapsApi`, koja implementira `IMapsApi`: poziciju čita kroz repozitorijum za čitanje, a mesto traži kroz keš mesta i servis za obrnuto geokodiranje. Listu kvartova čita kroz repozitorijum za čitanje, a kvart za lokaciju određuje `NeighbourhoodPolicy` nad učitanim kvartovima.
- `Infrastructure/Persistence/` sadrži `MapsDbContext` na šemi `maps`, EF konfiguracije i repozitorijume pozicije i kvartova, migracije i `MapsModuleInitializer`, koji pri pokretanju primenjuje migracije. Migracije se dodaju komandom `dotnet ef migrations add <Ime> --project Modules/Maps/Maps --startup-project Host.Api --context MapsDbContext --output-dir Infrastructure/Persistence/Migrations`.
- `Core` sadrži i interfejs `IReverseGeocodingService` za spoljni servis za obrnuto geokodiranje i interfejs `IPlaceCache` za keš mesta. Mesto traži `MapsApi`, jer ga dobijaju samo drugi moduli.
- `Infrastructure` sadrži i adapter `NominatimReverseGeocodingService`, koji kroz `HttpClient` iz zajedničke podrške pita Nominatim za mesto na nivou grada i njegov odgovor prevodi u zajednički ishod sa mestom `Place`, i adapter `PlaceCache` nad `NamedCache`. `MapsApi` ishod prevodi u `PlaceLookup`.
- `Core` sadrži i agregat `Neighbourhood` (naziv i granica, sa metodom `Change` za izmenu), vrednosni objekat `Boundary`, domenski servis `NeighbourhoodPolicy`, interfejse `INeighbourhoodRepository` i `INeighbourhoodReadRepository` i grupu slučajeva korišćenja `NeighbourhoodAuthoring` (klase `NeighbourhoodAuthoringService` i `NeighbourhoodAuthoringQueries` i DTO strukture `SaveNeighbourhoodDto`, `NeighbourhoodDto` i `BoundaryPointDto`). `Boundary` u konstruktoru proverava broj tačaka i ivice, a metoda `OverlapsWith` kaže da li dve granice imaju zajedničku površinu. `NeighbourhoodPolicy` proverava pravila za koja su potrebni svi kvartovi: jedinstven naziv, preklapanje i kom kvartu pripada lokacija.
- Granica se čuva kao JSON u koloni `Boundary` tabele `Neighbourhoods`, jer se tačke uvek čitaju i menjaju zajedno, a JSON niz čuva njihov redosled. `NeighbourhoodReadRepository` zato čita celu granicu, pa tačke izdvaja u memoriji: kada bi ih izdvajao upit, baza ne bi garantovala redosled.
- `Api` sadrži kontrolere `WalkingRoutesController`, `UserPositioningController` i `NeighbourhoodAuthoringController`.

Javni OSRM server je spoljna zavisnost bez testne instance, pa ga integracioni testovi ne pozivaju. `MapsApiFactory` umesto pravog adaptera registruje ručno napisanu lažnu klasu `FakeRoutingService` iz `Maps.Tests`, koja vraća unapred zadatu putanju, a za jednu zadatu lokaciju javlja da put ne postoji. Za jednu drugu zadatu lokaciju javlja da servis nije dostupan. Lažna klasa broji pozive, pa testovi keša proveravaju da li je zahtev stigao do servisa. Na isti način `FakeReverseGeocodingService` zamenjuje Nominatim: vraća Novi Sad, za jednu tačku na moru javlja da mesta nema, a za jednu tačku da servis nije dostupan. Adapteri se proveravaju jediničnim testovima kroz `ExternalServiceTestHost`, koji adapter registruje zajedničkom podrškom, a umesto mreže postavlja `FakeHttpHandler`, koji vraća unapred zadat odgovor servisa, broji zahteve i pamti poslednji, pa testovi proveravaju i adresu zahteva. Isti jedinični testovi (`ExternalServiceTests`, sa primerom adaptera `ExampleService` i ručno pomeranim vremenom `ManualTimeProvider`) proveravaju i samu zajedničku podršku, jer je Maps njen prvi korisnik.
