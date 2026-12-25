# Runda 5: prototip za S3 (i tekst iz S4)

Izmena: `prototip/5-neizvesna-kupovina.patch` (9 fajlova, primenjuje se od `frontend/`). Pravi repozitorijum nije menjan.

## Ideja

Neuspela kupovina ima dva različita značenja:

- **Odbijena (4xx):** server je rekao ne, ništa nije naplaćeno. Poruka ostaje gde je i bila.
- **Neizvesna (nema odgovora ili 5xx):** server ju je možda izvršio. Ne sme da piše „nije uspelo" ni
  „pokušaj ponovo", nego gde se proverava.

Razliku pravi jedna funkcija, `src/app/shared/util/outcome-unknown.ts`.

## Šta se menja

| Mesto | Ponašanje posle neizvesnog ishoda |
|---|---|
| Strana korpe | Poruka iznad svih grana korpe, sa linkovima na My trips i novčanik. Fokus ide na naslov. Ostaje do sledeće kupovine. `?tourId=` se uklanja, da strana ne ponudi turu koja je možda već kupljena. |
| Korpa u zaglavlju | Ista poruka iznad svih grana panela. Ostaje i kad se panel zatvori i ponovo otvori, dok korisnik ne krene da proveri ili ne kupi ponovo. |
| Broj u zaglavlju | `status-interceptor.ts` osvežava korpu i novčanik i posle neizvesnog ishoda, ne samo posle uspeha. Važi za sve komande ka `/api/payment/`. |
| Poklon kartica (S4) | Umesto „Try again" upućuje na „Sent by you"; osvežavaju se spisak i novčanik. |
| Uplata (S4) | Dijalog se zatvara, a poruka stoji iznad stanja i istorije, koji se osvežavaju. |

## Provera

- `npx tsc --noEmit -p tsconfig.app.json`: bez grešaka.
- `npx ng lint`: bez grešaka.
- Dodatno `npx ngc -p tsconfig.app.json --noEmit`, jer `tsc` ne proverava šablone: bez grešaka. Prettier: u redu.
- **Ništa nije gledano u pregledaču**, a testovi nisu ni pisani ni pokretani.

## Poznate rupe

1. Strana ne zna da li je kupovina uspela, samo upućuje na proveru. Pouzdan odgovor traži ključ zahteva na serveru.
2. Ako server još radi, korpa može na tren da se učita puna, sa dugmetom „Buy". Poruka stoji iznad nje.
3. Ako se panel u zaglavlju zatvori dok kupovina traje, poruka se vidi tek kad se ponovo otvori.
4. Posle osvežavanja strane (F5) poruka nestaje, jer se nigde ne čuva.
5. Uplata i poklon kartica i dalje nemaju zaštitu od ponavljanja na serveru. Ovde je promenjen samo tekst.
6. Poništavanje uplate i kreiranje kupona i dalje kažu „Try again".
7. Dugme „Add to cart" na strani ispod panela ne zna da je tura možda kupljena (`justBought` se ne postavlja).
8. `frontend/AGENTS.md:157` kaže da se zaglavlje osvežava posle svake **uspešne** komande. Uz ovu izmenu tu rečenicu treba dopuniti.

Vlasnici: payment (korpa, poklon kartica, uplata), platforma (`shared/util`, `core/header`).
