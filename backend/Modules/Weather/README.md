# Modul Weather

Modul Weather je platformski modul zadužen za vremensku prognozu na zadatim koordinatama. Sastoji se od tri projekta. Projekat `Weather` sadrži sam modul, projekat `Weather.Contracts` kontrakt `IWeatherApi` preko kog drugi moduli traže prognozu, a projekat `Weather.Tests` njegove testove. Studenti ovaj modul koriste kroz kontrakt, ali ga ne menjaju i iz svojih modula referenciraju samo `Weather.Contracts`.

## Problem koji rešava

Turista turu planira po vremenu: da li će padati kiša dok obilazi ključne tačke, kada je najbolje da krene. Prognozu daje spoljni servis, a on ima svoja pravila korišćenja, svoj format odgovora i svoje kodove za stanje vremena. Kada bi svaki tim sam povezivao servis, svaki bi ga povezao drugačije, a besplatni servis bi dobijao više zahteva nego što dozvoljava.

Zato servis poziva jedan modul. On primi širinu i dužinu tačke, pita servis za prognozu i vrati je u sopstvenim pojmovima: po jedan unos za svaki sat, sa temperaturom, padavinama, vetrom i stanjem vremena. Modul ne poznaje nijedan entitet drugih modula: prima samo koordinate, nikada turu ili ključnu tačku. Šta iz prognoze sledi (oprema za turu, najbolje vreme za polazak) zaključuje modul koji pita.

## Pravila

- P1. Prognoza ima po jedan unos za svaki sat u narednih 7 dana; svaki unos sadrži temperaturu, padavine, brzinu vetra i stanje vremena.
- P2. Stanje vremena je iz sopstvenog skupa vrednosti `Weather.Contracts`; ugovor ne sadrži tipove ni kodove Open-Meteo-a.
- P3. Uz prognozu idu naziv izvora koji prikaz mora da navede i vreme kada je prognoza dobijena od servisa.
- P4. Prognoza se kešira 30 minuta; za ključ keša koordinate se zaokružuju na 2 decimale.
- P5. Koordinate van opsega (širina −90 do 90, dužina −180 do 180) odbijaju se pre poziva servisa.
- P6. Kad servis nije dostupan, kroz ugovor stiže poslednja poznata prognoza sa vremenom kada je dobijena; kada nje nema, stiže ishod „prognoza nije dostupna“.
- P7. Drugi moduli prognozu čitaju samo kroz `Weather.Contracts`.
- P8. Servis koji traži ključ dodaje se novim adapterom i njegovom registracijom, bez izmene ugovora i ostatka modula.

## Kontrakt

`Weather.Contracts` sadrži interfejs `IWeatherApi` sa jednom metodom:

- `FindForecastAsync(double latitude, double longitude)` vraća `ForecastLookup` sa statusom `ForecastLookupStatus`: `Available` sa prognozom `Forecast`, ili `Unavailable` kada servis trenutno nije dostupan, a ranija prognoza za tu tačku nije poznata. Nedostupan servis je odgovor, a ne izuzetak, pa modul koji pita ne pada samo zato što prognoza trenutno nedostaje. Ishod „nema rezultata“ ne postoji, jer Open-Meteo za ispravne koordinate uvek vraća prognozu. Za koordinate van dozvoljenog opsega metoda baca `DomainException`, proverenu na koordinatama kako su poslate, pre zaokruživanja (90.004 ne prolazi kao 90), i tada ne pita servis.

`Forecast` nosi naziv izvora (`Source`), vreme kada je prognoza dobijena (`RetrievedAt`) i satne unose (`Hours`). `HourlyForecast` nosi vreme početka sata, temperaturu u °C, padavine u mm, brzinu vetra u km/h i stanje vremena.

Modul koji koristi kontrakt referencira `Weather.Contracts` iz svog `Application` projekta i ubrizgava `IWeatherApi`, kao i kontrakt bilo kog drugog modula; svaka izmena kontrakta dogovor je među timovima. Modul nikada ne referencira projekat `Weather` i ne poziva njegove klase. Arhitektonski testovi u `Host.Tests` proveravaju da nijedan modul ne zavisi od projekta `Weather` i da `Weather.Contracts` ne zavisi ni od čega.

## Vreme u prognozi

- Prognoza nosi tačno 168 satnih unosa, za narednih 168 sati počev od tekućeg sata. Sati od ponoći koji su već prošli nisu u njoj.
- Vreme svakog sata je `DateTimeOffset` u lokalnom vremenu tačke, sa pomakom od UTC-a koji važi baš u tom satu, jer korisnik turu planira po lokalnom vremenu. Kada se unutar 7 dana menja letnje ili zimsko vreme, sati pre promene imaju jedan pomak, a sati posle nje drugi (u Beogradu `+01:00`, pa `+02:00`), i nijedan sat se ne pomera.
- Servis se pita za Unix trenutke i zonu tačke. Modul iz naziva zone (na primer `Europe/Belgrade`) računa pomak za svaki sat. Kada zona nije poznata, svi sati dobijaju pomak koji je servis vratio za početak prognoze.
- `RetrievedAt` je `DateTimeOffset` u UTC-u, iz `TimeProvider`-a servera, pa pozivalac može da prikaže „ažurirano pre 3 h“.

## Stanje vremena

`WeatherCondition` je sopstveni skup vrednosti modula: `Clear`, `PartlyCloudy`, `Overcast`, `Fog`, `Drizzle`, `Rain`, `FreezingRain`, `Snow`, `Thunderstorm` i `Unknown`. Adapter WMO kod koji vraća Open-Meteo prevodi u jednu od njih. Kod koji adapter ne poznaje postaje `Unknown`, nikada izuzetak, pa novi kod servisa ne obara prognozu.

## Keš prognoze

Ista prognoza se ne traži ponovo od Open-Meteo-a, pa server troši manje dnevne kvote, a pozivalac brže dobija odgovor.

- `WeatherApi.FindForecastAsync` prvo pogleda keš. Kada prognoza postoji, vraća je bez pitanja servisa; kada ne postoji, pita servis i čuva samo uspešnu prognozu. Neuspeo zahtev se ne čuva, pa sledeći poziv ponovo pita servis.
- Ključ su koordinate zaokružene na dve decimale, oko jednog kilometra, iste one za koje se pita servis. Tačke toliko blizu dobijaju istu prognozu.
- Unos traje 30 minuta, a keš čuva najviše 1000 prognoza. Oba podešavanja su u `Host.Api/appsettings.json`, pod `Caching:Forecasts`. Keš se, kao i svaki `NamedCache`, vidi i prazni u pregledu keševa administratora.
- Pozivi za istu tačku koji stignu dok je poziv servisu u toku ne prave svoj poziv, već čekaju taj i dobijaju njegov rezultat. To radi zajednička klasa `SingleFlight` iz `Shared.Infrastructure`; prognoza se upisuje u keš pre nego što čekajući pozivi dobiju rezultat.

## Poslednja poznata prognoza

Modul koji pita dobija prognozu i kad Open-Meteo kratko ne radi ili je dnevna kvota potrošena. Modeli Open-Meteo-a se osvežavaju na 1 do 6 sati, pa prognoza od pre nekoliko sati nije bitno lošija.

- Svaka uspešna prognoza upisuje se i u zaseban keš poslednje poznate prognoze, `Caching:ForecastsLastKnown` u `Host.Api/appsettings.json` (24 sata, najviše 1000 prognoza). Unos u njemu traje duže od svežeg, a server se ne pokreće ako nije tako.
- Kada je ishod „nije dostupan“ sa razlogom `Unavailable` ili `QuotaExhausted`, vraća se poslednja poznata prognoza ako postoji. Za razlog `NotConfigured` se ne vraća, jer servis bez ključa nikad nije odgovorio.
- Poslednja poznata prognoza stiže kao obična `Available`, bez oznake, ali sa svojim `RetrievedAt`, pa pozivalac sam vidi koliko je stara. Kontrakt se zbog keša ne menja.
- Oba keša se vide i prazne u pregledu keševa administratora zasebno: pražnjenje svežeg keša ne prazni keš poslednje poznate prognoze.

## Spoljni servis

Spoljni servis je Open-Meteo, `https://api.open-meteo.com`, bez naloga i ključa. Njegov besplatni nivo dozvoljava do 10 000 zahteva dnevno, samo za nekomercijalnu upotrebu, i traži atribuciju „Weather data by Open-Meteo.com“. Zato ugovor uz svaku prognozu nosi naziv izvora (`Open-Meteo.com`), a stranica koja prognozu prikazuje mora da ga navede.

Modul servis poziva kroz zajedničku podršku za spoljne servise (`Shared.Infrastructure/ExternalServices`, vidi njen README). Adresa, `User-Agent`, vremena čekanja, broj ponovljenih pokušaja, ograničenje od 5 zahteva u sekundi i dnevna kvota od 5000 zahteva, upola manja od dozvoljene, su u `Host.Api/appsettings.json`, pod `ExternalServices:OpenMeteo`. Kada je kvota potrošena, servis se do sledećeg UTC dana ne poziva, a pozivalac dobija poslednju poznatu prognozu ili „nije dostupna“.

Prognoza važi za ćeliju mreže meteorološkog modela, nekoliko kilometara široku, a ne tačno za poslatu tačku. Zato zaokruživanje na dve decimale ne kvari prognozu: tačke unutar jednog kilometra ionako dobijaju istu ćeliju.

## Zamena servisa

Servis koji traži ključ (P8) dodaje se novim adapterom u `Infrastructure`, koji implementira isti port `IForecastService` i svoje kodove prevodi u `WeatherCondition`, i njegovom registracijom u `AddWeatherModule` umesto `OpenMeteoForecastService`. Podešavanja idu pod novi naziv u `ExternalServices`, sa `Authentication` `Header` ili `Query`, a ključ u user-secrets ili promenljivu okruženja, nikada u fajl pod kontrolom verzija. Ugovor, `WeatherApi`, keš i testovi ugovora se ne menjaju.

## Odstupanje od strukture modula

Kao i Maps, modul ima jedan projekat umesto pet, i poseban projekat `Weather.Contracts` za kontrakt. Nema direktorijum `Api`, jer nema krajnju tačku: prognozu čitaju samo drugi moduli, kroz kontrakt. Nema ni bazu ni šemu, jer se prognoza čuva samo u kešu u memoriji servera.

- `Core` sadrži vrednosni objekat `Coordinates`, koji u konstruktoru proverava opseg širine i dužine i služi kao ključ keša, interfejs `IForecastService` za spoljni servis, interfejs `IForecastCache` za keš prognoze i klasu `WeatherApi`, koja implementira `IWeatherApi`: zaokružuje koordinate, gleda keš, pita servis kroz `SingleFlight` i ishod prevodi u `ForecastLookup`.
- `Infrastructure` sadrži adapter `OpenMeteoForecastService`, koji kroz `HttpClient` iz zajedničke podrške pita Open-Meteo i njegov odgovor prevodi u zajednički ishod sa prognozom `Forecast`. Odgovor bez nekog niza satnica, ili sa nizovima različite dužine, postaje „nije dostupan“. Tu su i adapter `ForecastCache`, koji `IForecastCache` implementira preko dve instance zajedničke klase `NamedCache`, sveže i one sa poslednjom poznatom prognozom, i `WeatherModuleExtensions` sa `AddWeatherModule`.

Open-Meteo je spoljna zavisnost bez testne instance, pa ga integracioni testovi ne pozivaju. `WeatherApiFactory` umesto pravog adaptera registruje ručno napisanu lažnu klasu `FakeForecastService` iz `Weather.Tests`, koja vraća unapred zadatu prognozu, broji pozive i pamti koordinate poslednjeg poziva, a kad joj test zada razlog, javlja da servis nije dostupan. Integracioni testovi idu kroz kontrakt: test iz `Factory.Services` uzme `IWeatherApi` i pozove ga. Modul nema bazu, pa ni `Reseed`; konstruktor `BaseIntegrationTest` zato poziva `Factory.ClearCaches()`, da nijedan test ne vidi prognozu koju je sačuvao drugi. Adapter se proverava jediničnim testovima kroz `ExternalServiceTestHost`, koji adapter registruje zajedničkom podrškom, a umesto mreže postavlja `FakeHttpHandler`, koji vraća unapred zadat odgovor servisa i pamti poslednji zahtev, pa testovi proveravaju i adresu zahteva. Vreme kada je prognoza dobijena testovi zadaju kroz `FixedTimeProvider`.
