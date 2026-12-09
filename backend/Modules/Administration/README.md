# Modul Administration

Modul Administration je platformski modul zadužen za administratorski pregled stanja servera. Danas sadrži pregled i pražnjenje keševa. Sastoji se od dva projekta. Projekat `Administration` sadrži sam modul, a projekat `Administration.Tests` njegove testove. Studenti ovaj modul koriste kroz njegove krajnje tačke, ali ga ne menjaju i ne referenciraju iz svojih modula.

## Problem koji rešava

Keševi postoje u više modula (Maps čuva pešačke putanje, Identity imena za prikaz), a nijedan modul ne poseduje sve. Administrator treba da vidi da li keševi zaista štede zahteve i da isprazni keš za koji posumnja da čuva pogrešan podatak, bez ponovnog pokretanja servera. Zajednički mehanizam `NamedCache` u `Shared.Infrastructure` ne zna za HTTP, pa pregled i pražnjenje žive u ovom modulu.

## Pravila

- Pregled vidi i keš prazni samo korisnik sa ulogom `administrator`.
- Pregled prikazuje svaki keš registrovan kroz `AddNamedCache`, bez izmene ovog modula kada neki modul doda nov keš.
- Za svaki keš pregled vraća ime, broj unosa, najveći broj unosa, broj pogodaka, broj promašaja i procenat pogodaka. Procenat pogodaka je broj pogodaka podeljen zbirom pogodaka i promašaja, kao broj između 0 i 1; računa ga sam `NamedCache`. Kada keš još nije dobio nijedan zahtev, procenat izostaje (`null`), a ne iznosi 0.
- Brojači pogodaka i promašaja vode se od pokretanja servera. Pražnjenje briše sve unose samo izabranog keša, a brojače ne nulira.

## Krajnje tačke

- `GET /api/administration/caches` vraća listu `[{ "name": ..., "entryCount": ..., "maxEntries": ..., "hits": ..., "misses": ..., "hitRatio": ... }]`, poređanu po imenu.
- `DELETE /api/administration/caches/<ime>/entries` briše sve unose keša sa tim imenom i vraća odgovor sa statusnim kodom 204. Kada keš sa tim imenom ne postoji, vraća odgovor sa statusnim kodom 404.

Obe krajnje tačke vraćaju 401 neprijavljenom korisniku i 403 korisniku koji nije administrator.

## Odstupanje od strukture modula

Kao i Media, modul ima jedan projekat sa direktorijumima `Api`, `Core` i `Infrastructure`, umesto pet projekata. Nema bazu podataka: keševi su u memoriji servera.

- `Core` sadrži interfejs `IServerCaches` nad keševima servera i grupu slučajeva korišćenja `CacheAdministration` (klase `CacheAdministrationQueries` i `CacheAdministrationService` i DTO strukturu `CacheOverviewDto`).
- `Infrastructure` sadrži adapter `ServerCaches`, koji `IServerCaches` implementira nad svim instancama `NamedCache` registrovanim u servisima.
- `Api` sadrži kontroler `CacheAdministrationController`.

## Testovi

Modul nema bazu, pa nema ni seed klase. Integracioni test kome treba keš sa unosima dobija keš iz servisa `AdministrationApiFactory` i u Arrange upisuje unose direktno, kao što test kontrakta `IIdentityApi` dobija kontrakt iz servisa fabrike. Primer je `CacheAdministrationCommandTests`. Testovi ne proveravaju tačne brojače, jer su keševi deljeni u fabrici testova; pregled se proverava po imenima registrovanih keševa.

Brojanje pogodaka i promašaja, procenat pogodaka i to da pražnjenje ne nulira brojače testiraju se jedinično na `NamedCache`, u `Administration.Tests/Unit/NamedCacheTests.cs`. Istek i izbacivanje unosa testirani su u `Maps.Tests/Unit/NamedCacheTests.cs`.
