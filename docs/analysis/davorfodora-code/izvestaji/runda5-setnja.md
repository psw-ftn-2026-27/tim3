# Runda 5: kognitivna šetnja kroz T2 i T4

Šetnja je rađena čitanjem šablona, komponenti i pravila na serveru, očima nekoga ko aplikaciju vidi prvi put. Aplikacija nije pokretana i nije bilo pravih korisnika. Oznake nalaza su iz `nalazi.md`. `F/` = `frontend/src/app/`.

Za svaki korak četiri pitanja:
1. **Zna** li korisnik šta treba da uradi?
2. **Vidi** li kontrolu?
3. **Povezuje** li je sa ciljem?
4. **Razume** li rezultat?

## Zaključak

- **T2:** nov korisnik zapinje na dva mesta: nema EC, a stranica ne kaže kako da ih dobije (N12, K11), i mora da postavi poziciju za koju ne zna da je potrebna (S12, K6). Oba su već pokrivena. Besplatna tura zaobilazi prvo mesto.
- **T4:** obrazac dobro vodi do objave. Problemi su u onome što korisnik sazna prekasno: šta se zaključava i šta kupac zaista vidi. Tu su tri nova nalaza (E1 do E3).

## T2: kupiti turu i pokrenuti je

| # | Korak | Zna | Vidi | Povezuje | Razume | Gde zapinje | Nalaz |
|---|---|---|---|---|---|---|---|
| 1 | Registruje se | da | da | da | delimično | Ako je krenuo od ture, završi na početnoj | N2 |
| 2 | „Browse tours“ na početnoj | da | da | da | da | | |
| 3 | Bira turu sa spiska | da | da | da | delimično | Spisak je samo 20 najnovijih; cena je u „EC“, bez objašnjenja | N4, K11 |
| 4 | „Add to cart“ | da | da | da | da | Natpis postaje „✓ In your cart“, a broj na korpi se promeni | |
| 5 | Otvara korpu u zaglavlju | da | da | da | da | Korpa je ikona sa brojem | |
| 6a | Plaćena tura, prvi put | **ne** | **ne** | **ne** | **ne** | Nov novčanik ima 0 EC; „Open my wallet“ vodi na stranicu bez načina za dopunu | N12, K11 |
| 6b | Besplatna tura: „Get it for free“ | da | da | da | da | | |
| 7 | „Buy for X EC“, pa „Yes, buy“ | da | da | da | da | Iznos i „This cannot be undone“ pišu; problem samo kad se odgovor izgubi | S3 |
| 8 | „Open my trips“ | da | da | da | da | Naslov „My trips“, tekst „purchased tours“ | K9 |
| 9 | Otvara turu | da | da | da | da | Naslov na kartici je link | |
| 10 | „Start tour“ | da | da | da | **ne** | Odgovor je greška „Set your position on the map first.“ Ranije se pozicija nigde ne pominje | S12, K6 |
| 11 | Postavlja poziciju na mapi | delimično | **ne** | delimično | da | Mapa se otvori iznad, možda van vidokruga; misli da će telefon sam da ga prati. Tastaturom ne može | S12, K6, P1 |
| 12 | Ponovo „Start tour“ | da | da | da | da | Dugme stoji odmah ispod mape | |
| 13 | Prvi pogled na aktivnu turu | delimično | da | da | delimično | Vidi sledeću tačku i smer, ali ne i priču; mapa se vraća na 10 s | K2, S2 |

Korak 10 važi samo prvi put. Kad je pozicija jednom sačuvana, tura kreće odmah.

## T4: napraviti turu i objaviti je

| # | Korak | Zna | Vidi | Povezuje | Razume | Gde zapinje | Nalaz |
|---|---|---|---|---|---|---|---|
| 1 | Nalazi „Create tour“ | da | da | da | da | Postoji na početnoj, u spisku tura i u My tours | |
| 2 | Osnovni podaci | da | da | da | da | Brojač opisa i primeri u poljima pomažu | |
| 3 | Klik na mapu za prvu tačku | da | da | da | da | Uputstvo stoji iznad mape i obrazac se sam otvori. Tastaturom ne može | P1 |
| 4 | Popunjava tačku, bira sliku | da | da | da | delimično | Ograničenja slike ne pišu unapred | F3 |
| 5 | „Visible without purchase“ | delimično | da | **ne** | **ne** | Podrazumevano isključeno; niko ne kaže da kupac tada ne vidi nijednu tačku | **E1** |
| 6 | Druga tačka | da | da | da | da | „A tour needs at least 2“ i „Key points 1/2“ u spisku | K8 |
| 7 | Vreme prevoza | da | da | da | **ne** | Posle čuvanja se ne može ispraviti, a to ne piše | **E2** |
| 8 | „Save draft“ | da | da | da | delimično | Poruka je jasna, ali upozorenje o zaključavanju nije pored dugmeta | K4 |
| 9 | Cena | da | da | da | delimično | Piše da se ne čuva sa nacrtom; „EC“ nije objašnjen | K4, K11 |
| 10 | „Publish tour“ kad nešto nedostaje | da | da | da | da | Fokus ide na prvo polje koje nedostaje. Najbolji deo toka | |
| 11 | „Publish tour“ | da | da | da | **ne** | Ne kaže da se cena i tačke trajno zaključavaju | F5 |
| 12 | Posle objave | **ne** | delimično | delimično | **ne** | Otvori se javna stranica bez potvrde; ništa ne vodi dalje ka probi, paketu ili kuponu | **E3**, K14 |

## Novi nalazi

### E1. Tura se objavi bez ijedne vidljive tačke, a stranica posle savetuje nešto što više nije moguće
- **Težina:** 2 · **Sigurnost:** potvrđeno u kodu · **Vlasnik:** exploration
- **Dokaz:**
  - `F/modules/exploration/tour-authoring/create-tour/create-tour.ts:636`: nova tačka podrazumevano nije vidljiva pre kupovine.
  - `create-tour.ts:208-233`: spisak uslova za objavu to ne pominje.
  - `F/modules/exploration/tour-browsing/tour-preview/tour-preview.html:181-185`: autoru posle objave piše „Visitors see no key points yet. Add key points and mark the ones to show before purchase.“ Tekst se prikazuje bez obzira na status ture.
  - `backend/Modules/Exploration/Exploration.Domain/Tours/Tour.cs:82-85`: tačke se menjaju samo dok je tura nacrt.
- **Scenario:** autor doda dve tačke, ne dirne kvačicu i objavi. Na javnoj stranici pročita savet, klikne „Manage tour“ i tamo nema načina da ga posluša.
- **Posledica:** kupac vidi samo „Key points are revealed after purchase“, bez mape i slika. Autor to može da promeni jedino novom turom.
- **Pokušaj obaranja:** tekst uz kvačicu objašnjava njeno značenje, a tura se i ovako prodaje, zato težina 2. F5 pokriva zaključavanje cene i tačaka, ali ne i pogrešan savet ni to što pre objave nema upozorenja.
- **Najmanja izmena:**
  1. U `create-tour.html`, ispod spiska tačaka, kada nijedna nije označena: „Visitors will see no key points before they buy. Mark at least one if you want to show a preview.“
  2. U `tour-preview.html:181` savet prikazati samo za nacrt. Za objavljenu turu: „Visitors see no key points before they buy. This cannot be changed after publishing.“

### E2. Vreme prevoza se zaključava pri prvom čuvanju, a to nigde ne piše
- **Težina:** 2 · **Sigurnost:** potvrđeno u kodu · **Vlasnik:** exploration
- **Dokaz:**
  - `create-tour.html:349`: uputstvo je samo „How long the tour takes. Fill in at least one, in minutes.“
  - `create-tour.html:352-356`: sačuvano vreme se posle prikazuje kao tekst, bez polja.
  - `Tour.cs:66-78`: vreme može samo da se doda, a drugo za isti prevoz se odbija. „Manage tour“ takođe nudi samo prevoz koji nedostaje (`key-points.html:214`, `:245`).
- **Scenario:** autor upiše 12 umesto 120 minuta i klikne „Save draft“. Polje nestane, a greška ostaje.
- **Posledica:** pogrešno trajanje se vidi na kartici i utiče na filter „Time you have“. Izlaz je nova tura ispočetka.
- **Pokušaj obaranja:** K4 kaže da zaključavanje piše na stranici. To važi za osnovne podatke (`:193-197`), jer upozorenje stoji u prvom delu i kaže „Check these“. Za vreme prevoza ne piše ništa. Prikaz sati uz unos pomaže tek od 60 minuta (`create-tour.ts:324-329`), pa ovu grešku ne hvata.
- **Najmanja izmena:** dopuniti `:349`: „A saved time cannot be changed later.“

### E3. Objava ture nema potvrdu
- **Težina:** 1 · **Sigurnost:** potvrđeno u kodu · **Vlasnik:** exploration
- **Dokaz:** `create-tour.ts:506-508` posle objave samo otvara javnu stranicu. `tour-preview.html:60-66` ima napomenu za nacrt i za arhiviranu turu, a za objavljenu nema ništa.
- **Scenario:** autor klikne „Publish tour“ i nađe se na drugoj stranici. Da je uspelo zaključuje iz cene i dugmeta „Manage tour“.
- **Pokušaj obaranja:** status piše u My tours i na „Manage tour“, a neuspeh ima jasnu poruku na obrascu. Zato je sitno. D3 opisuje isti propust kod kvizova, ne kod ture.
- **Najmanja izmena:** treća grana na istom mestu, za sopstvenu objavljenu turu: „This tour is published. Explorers can find it now.“ Tu prirodno staje i link ka probnom periodu, što rešava K14.

## Provereno i odbačeno

- **Čuvanje nacrta sa jednom tačkom:** delovalo je da bi „The route is still being measured“ moglo da ostane zauvek, jer se ruta ne traži za manje od dve tačke. Nije tako: mapa tada odmah javlja dužinu 0 (`location-map.ts`, grana `points.length < 2`).
- **Nov korisnik bez novčanika:** server vraća stanje 0, a ne grešku (`OwnWalletQueries.cs`), pa korpa radi kako treba.
- **„✓ In your cart“ ne vodi u korpu:** klik ne radi ništa, ali se promena vidi na istom dugmetu i na broju u zaglavlju. Nije dovoljno za nalaz.
- **Besplatna tura ide kroz korpu:** korak više, ali dugme „Get it for free“ jasno kaže šta se dešava.

## Šta nije moglo da se proveri

- Da li pravi početnik primeti ikonu korpe i kvačicu za vidljivost; to traži test sa ljudima.
- Koliko je mapa za početnu poziciju zaista van vidokruga na telefonu (S12).
