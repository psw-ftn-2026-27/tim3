# Osam najtežih pitanja za odbranu

Tema: sesija istekne dok korisnik radi, i prijava u traci preko otvorene strane.
Kod rešenja je u `prototip/1-istekla-sesija.patch`. Aplikacija nije menjana.

## 1. Odgovor 401 znači da server komandu nije ni izvršio. Zašto je onda ne ponovite sami?

Tačno je: 401 stiže pre kontrolera (`[Authorize]`, npr. `ShoppingCartController.cs:10`), pa ponavljanje
samo po sebi ne bi izazvalo duplu kupovinu. Razlog je drugi: između klika i prijave može proći mnogo
vremena, pa korisnik treba ponovo da potvrdi da to i dalje želi. Zato presretač (`auth-interceptor.ts`)
za sve što nije GET samo vraća grešku, a otkucani tekst ostaje na strani. Dupla kupovina je opasnost kod
izgubljenog odgovora (S3, S4), a to je drugi slučaj, jer tada ne znamo šta je server uradio.

## 2. Šta se tačno dešava sa GET zahtevom koji „čeka", i može li da čeka zauvek?

Presretač posle 401 pozove `auth.nextToken()`, koji vraća `Promise` i njegov `resolve` čuva u nizu
`waiting` (`auth.ts`). Prijava završi čekanje novim tokenom i zahtev se ponovi samo jednom, a odjava ga
završi sa `null`, pa zahtev padne sa prvobitnom greškom. Ako korisnik ne uradi ni jedno ni drugo, čeka
bez vremenskog ograničenja, a strana pokazuje „Loading…" ili stari sadržaj ispod trake. Ako i nov token
bude odbijen, strana dobija običnu grešku, pa nema beskonačnog kruga.

## 3. Zašto je ovo u presretaču, a ne u komponenti koja je dobila grešku?

Kroz `auth-interceptor.ts` već prolazi svaki zahtev, jer on dodaje token, pa se istek prepoznaje na jednom
mestu. Karticu za 401 ima 54 šablona, i svaki bi inače morao da se menja, u više timova. Prikaz je ipak
odvojen: presretač samo javi `Auth`, a traku crta komponenta `SessionExpired` iz `app.html`. Cena je više
RxJS-a u `core/` (`catchError`, `switchMap`), pa o tome treba da odluči platforma.

## 4. Da li je traka bezbedna, kad token stoji u `localStorage`, a strana ostaje otvorena?

Token je u `localStorage` bio i ranije (`auth.ts:40`): skripta ubačena u stranu mogla bi da ga pročita, i
prototip to ni ne popravlja ni ne pogoršava. Istekli token server i dalje odbija, a lozinka se ne čuva, jer
se traka svaki put pravi iznova (`@if` u `app.html`). Slabost je što već učitani podaci ostaju na ekranu
posle isteka, pa ih na tuđem računaru može videti neko drugi. Izlaz je „Log out" u zaglavlju, a na
zajedničkom računaru bi zaključavanje ekrana bilo bezbednije.

## 5. Zar refresh token nije pravo rešenje, a ovo samo zakrpa?

Za dugoročno rešenje da, jer bi se većina isteka obnovila bez pitanja. Ali server sada izdaje samo jedan
token (`JwtTokenFactory.cs`), pa bi trebalo dodati čuvanje, zamenu i opoziv drugog, što je nov pojam u
kursu. Ni on ne traje zauvek, pa bi i tada bio potreban način da se korisnik prijavi bez gubitka teksta.
Samo duže trajanje (`ExpirationMinutes`) proredilo bi problem, a ukraden token bi duže važio.

## 6. Token u sebi nosi vreme isteka. Zašto ne upozorite korisnika pre nego što istekne?

To bi bilo dobra dopuna, a prototip je nema: `decodeUser` u `auth.ts` čita ID, adresu i ulogu, ali ne i
`exp`. Nije dovoljno samo po sebi, jer sat na računaru može biti pogrešan, a korisnik može da prespava
upozorenje. O važenju tokena na kraju odlučuje server, pa se 401 mora obraditi u svakom slučaju. Zato je
prvo rešen taj deo.

## 7. Čime dokazujete da rešenje radi?

Isti scenario je izmeren u pregledaču pre i posle (`merenja-uzivo.md`, U1, U4, U11 i U12): tekst ostaje,
traka traži lozinku, a sledeće čuvanje uspeva. To je rađeno nad lažnim API-jem (`mock-api.mjs`), koji istek
glumi prekidačem, a ne pravim tokenom, i nije bilo pravih korisnika. Prolazi 33 postojeća testa, ali svi
su iz dva fajla o mapi (`map.spec.ts` i `location-map.spec.ts`), pa o prijavi ne govore ništa. Pre
preuzimanja treba napisati test za presretač i probati sa pravim serverom.

## 8. U kom slučaju korisnik i sa vašim rešenjem gubi tekst ili ostaje zaglavljen?

Ako klikne drugi link ili osveži stranu, tekst se gubi, jer ga čuva samo otvorena strana. Zakrpa 3 to
pokriva samo za nov blog, kroz `canLeave()` u `create-blog.ts`, a tura je zaštićena od ranije. Kod uplate
administratora traka je iza modalnog dijaloga (`showModal()` u `payment-home.ts`), pa mora prvo da ga
zatvori. Prijava u drugoj kartici ne gasi traku u ovoj, jer `auth.ts` čita `localStorage` samo pri
pokretanju.
