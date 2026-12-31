# Skripte

Preko API-ja pripremaju podatke i igraju umesto ostalih igrača, dok se jedna osoba vodi kroz ekran. Pisane su za jednokratnu upotrebu, pa su kratke i ne proveravaju sve greške.

**Pokretati samo nad privremenom bazom, nikad nad razvojnom.** `1-podaci.mjs` upisuje direktno u bazu `explorer_ux_review`. Server na `http://localhost:5000` mora da koristi tu istu bazu.

## Priprema

- Node.js i PostgreSQL 18; putanja do `psql.exe` je upisana u `1-podaci.mjs`.
- `UXS`: folder van repozitorijuma u koji se upisuje `state.json`. Sadrži generisanu lozinku test naloga, pa ga ne treba komitovati.
- `UXCFG`: putanja do lokalne JSON konfiguracije iz koje se čita lozinka baze.

## Analiza toka

| Skripta | Šta radi |
|---|---|
| `lib.mjs` | zajedničke funkcije: prijava i slanje zahteva |
| `1-podaci.mjs` | pravi korisnike, dva kluba i takmičenje |
| `2-bojan-obican-join.mjs` | Bojan ulazi običnim „Join“ i ostaje bez tima (nalaz 1) |
| `3-poziv-pa-prijava.mjs` | server odbija prijavu kluba posle poziva (nalaz 3), pa popunjava timove |
| `4-trka.mjs` | Ana i Ceca rešavaju izazove; ispisuje u kom je timu Bojan |
| `5-poslednji-napusta-lobi.mjs` | lobi se zatvara kad izađe poslednji igrač |

Između koraka se deo toka prolazi ručno: Ana u pregledaču otvara lobi, prijavljuje klub, ulazi u tim i pokreće partiju.

## Provera prototipa

`prototip-1-lobi.mjs`, `prototip-2-ostali-igraci.mjs` (argument `two`, `start` ili `full`) i `prototip-3-dva-kluba.mjs` pripremaju stanja lobija za `prototip-lobi-tim-kluba.patch`. Prototip je pravljen nad komitom `8d92076e` grane `games/klub-na-takmicenju`, pa se primenjuje tek kad je taj kod prisutan.
