# Upotrebljivost: takmičenje kluba

**Obuhvat:** od izbora kluba, preko okupljanja u lobiju, do rezultata trke, na širini telefona (390 px). Jedna osoba je vođena kroz ekran, a ostali igrači su simulirani.

**Glavni zaključak:** slične opcije imaju bitno različite posledice, a ekran ih ne objašnjava pre klika.

## 1. Član kluba može da završi u protivničkom timu
- **Ozbiljnost:** blokira cilj
- **Gde:** stranica lobija, glavno dugme „Join“
- **Šta se dešava:** dugme uvodi u lobi, ali ne i u tim kluba. Na startu sistem igrača bez tima raspoređuje u neki drugi tim.
- **Dokaz:** u probi je član kluba tako raspoređen kod protivnika. Njegov klub je pobedio, a on nije dobio poene.
- **Predlog:** kad je klub registrovan, glavno dugme vodi u tim kluba, a „Join without my club“ je sporedna opcija. Igrač bez tima vidi upozorenje.
- **Gotovo je kada:** član jednim klikom sa vrha stranice uđe u tim svog kluba.

## 2. Izbor kluba ne kaže čemu služi
- **Ozbiljnost:** ozbiljno zbunjuje
- **Gde:** stranica „Your club“ i istoimena sekcija u lobiju
- **Šta se dešava:** izbor se zaključava na 30 dana, a ne važi za takmičenja. Lobi zato ponovo traži da se izabere klub.
- **Dokaz:** izbor se u kodu koristi samo na svojoj stranici. Uveden je za osvajanje, koje još nije završeno.
- **Predlog:** različiti nazivi, na primer „Your conquest club“ i „Gather your club“, i jedna rečenica o svrsi pre potvrde.
- **Gotovo je kada:** korisnik pre potvrde vidi na šta izbor utiče, a na šta ne.
- **Proveriti:** sa autorom izbora kluba, da li izbor važi samo za osvajanje.

## 3. „Invite club“ zatvara prijavu tima bez upozorenja
- **Ozbiljnost:** blokira cilj, ako se prvo izabere poziv
- **Gde:** sekcija „Your club“ u lobiju
- **Šta se dešava:** posle poziva klub u tom lobiju ne može da se prijavi kao tim, a poziv ne može da se povuče.
- **Dokaz:** server odbija prijavu posle poziva. Provereno direktnim pozivom, ne klikom.
- **Predlog:** kratko objašnjenje uz svako dugme, a uz poziv i upozorenje: „After inviting, your club can't register as a team in this lobby.“ U individualnom takmičenju upozorenje nije potrebno.
- **Gotovo je kada:** korisnik pre klika vidi razliku i posledicu.
- **Ostaje:** pogrešan izbor i dalje ne može da se ispravi, jer se pravilo ne menja.

## Nije obuhvaćeno
- Ponašanje sa pravim GPS-om. Pozicija se sada postavlja klikom na mapu.
- Čitač ekrana, kontrast, prekid veze i širina računara.
- Provera sa stvarnim korisnicima. Nalazi su zato pretpostavke koje vredi potvrditi sa 3–5 ljudi.
