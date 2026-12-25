# Runda 5: prototip za F1 (izgubljen tekst), samo nov blog

Kopija: `kopija-f1/frontend`. Zakrpa: `prototip/3-gubitak-teksta-blog.patch` (4 datoteke, +94 −12). Pravi repozitorijum nije menjan. Putanje su u odnosu na `src/app/modules/social/`.

## Šta je promenjeno
- **`social.routes.ts`**: `canDeactivate: [askBeforeLeaving]` na ruti `create`, isti oblik kao u `exploration.routes.ts`.
- **`blog-authoring/create-blog/create-blog.ts`**: `canLeave()`, `answerLeave()`, `warnBeforeUnload()` i `leaveDialog()` po uzoru na `create-tour`; `beforeunload` kroz `host`.
- **`create-blog.html`**: isti `<dialog>` kao kod ture. Escape znači „ostani”.
- **`create-blog.scss`**: stil dijaloga prepisan iz `create-tour.scss`.
- **F9**: „Publish” je obično dugme sa klikom, a slanje forme ne radi ništa. Enter u naslovu ne objavljuje, ali ni ne čuva. Namerno nije vezan za „Save draft”, jer čuvanje vodi na „My blogs” i prekinulo bi pisanje.

## Jedina razlika u odnosu na turu
Tura pita kad je forma `dirty()`. Ovde se poredi sadržaj koji bi bio poslat sa poslednjim sačuvanim, iz tri razloga:
1. slike nisu deo forme, pa ih `dirty()` ne vidi;
2. ako korisnik otkuca pa obriše tekst, nema šta da se izgubi i nema pitanja;
3. posle neuspele objave nacrt već postoji na serveru, pa se pita samo ako je posle toga nešto menjano.

Sačuvani sadržaj se beleži odmah posle odgovora servera, a pre navigacije, zato uspešno čuvanje ne izaziva pitanje.

## Provere
| Provera | Rezultat |
|---|---|
| `npx tsc --noEmit -p tsconfig.app.json` | prolazi |
| `npx ng lint` | prolazi („All files pass linting”) |
| `npx ngc -p tsconfig.app.json --noEmit` | prolazi; dodato jer `tsc` ne proverava šablone |
| `prettier --check` na izmenjenim datotekama | prolazi |

Nijedan test nije napisan niti pokrenut, i ništa nije viđeno u pregledaču.

## Šta proveriti uživo
Na `/social/create`, kao prijavljen istraživač:
1. Ništa ne kucati, kliknuti „Clubs”: odlazi bez pitanja.
2. Upisati naslov i tekst, kliknuti „Clubs”: dijalog. „Keep editing” ostaje i tekst je tu. Ponoviti sa Escape. Ponoviti sa „Leave without saving”: odlazi.
3. Upisati tekst, pritisnuti Back u pregledaču: isti dijalog; posle „Keep editing” adresa i dalje mora biti `/social/create`.
4. Upisati tekst, osvežiti stranu: pita pregledač (tek posle stvarnog klika ili kucanja na strani).
5. Upisati pa obrisati sve, kliknuti „Clubs”: bez pitanja.
6. Upisati naslov i tekst, Enter u naslovu: nijedan zahtev ka `/api/social`.
7. „Save draft”: jedan zahtev za kreiranje, odlazak na „My blogs” bez dijaloga. Isto za „Publish”: kreiranje, objava, odlazak na blog bez dijaloga.
8. Kreiranje uspe, objava vrati 500: ostaje na strani sa porukom da je nacrt sačuvan. „Clubs” bez izmene: bez pitanja. Posle nove izmene: pita.
9. Kreiranje vrati 401: tekst ostaje, a klik na link pita.
10. Samo dodata slika, bez teksta: odlazak pita.

## Poznati propusti
- **Kucanje dok čuvanje traje.** Ako korisnik izmeni tekst pre odgovora na „Publish”, pojavi se dijalog. To čuva tekst, ali ako ostane, blog je već objavljen: „Publish” će ga izmeniti i zatim javiti grešku da se samo nacrt može objaviti. Najmanja ispravka: polja učiniti `readonly` dok traje čuvanje.
- **Tekst u pretrazi ture bez izbora** se ne računa kao izmena.
- **Gašenje pregledača ili pad** i dalje gube tekst, naročito na telefonu, gde `beforeunload` nije pouzdan. To bi rešilo tek čuvanje nacrta u pregledaču, što je nov pojam i nova odluka.
- **Stil i dijalog su prepisani.** Za jednu formu je to u redu; za više njih treba zajednička komponenta.
- **Pravila:** drugi `canDeactivate` je odluka platforme, a rečenica u `frontend/AGENTS.md` da je `create-tour` jedini primer mora da se izmeni. Nije menjana, jer je van `src/`.

## Koliko bi koštalo za ostale forme
Procena po strukturi koda, bez pisanja. „Malo” znači isti postupak kao ovde. „Srednje” znači da formu drži podkomponenta, pa strana ne zna da je nešto menjano.

| Forma | Strane | Cena | Šta je posebno | Vlasnik |
|---|---|---|---|---|
| Izmena bloga | `edit-blog` | malo | poređenje sa učitanim blogom, ne sa praznim | Social |
| Nov kviz | `create-quiz` | malo | forma je u samoj strani | Games |
| Izmena kviza | `edit-quiz` | srednje | dve forme (detalji i otvoreno pitanje); obe treba obuhvatiti | Games |
| Klub | `create-club`, `edit-club` | srednje | jedna podkomponenta, dve strane i rute | Social |
| Hronika | `record-entry`, `edit-entry` | srednje | isto; učesnici i slike se menjaju i bez kucanja | Social |
| Paket | `bundle-builder` | srednje | jedna strana na dve rute | Payment |
| Društveni izazov | nov i izmena | srednje | lokacija se bira na mapi, bez kucanja | Games |
| Lokacijski izazov | nov i izmena | srednje do veće | tačke, slike i otvorena tačka | Games |
| Tematski izazov | nov i izmena | srednje | i linkovi „Add quiz…” bi tada pitali, što rešava deo F13 | Games |
| Recenzija ture | `purchased-tour-details` | malo | samo dok je forma otvorena | Exploration |

Za „srednje” podkomponenta treba da javi strani da ima nesačuvanih izmena. Najjeftinije je da strana sluša `(input)` na elementu podkomponente, jer taj događaj stiže i do roditelja, a da izbor slike i mape obeleži posebno. To nije isprobano.

**Preporuka:** prvo zajednički dijalog u `shared/` (platforma), pa izmena bloga, pitanje kviza i hronika, gde se najviše piše. Samo `beforeunload`, bez dijaloga, ne traži odluku platforme, ali ne pokriva najčešći slučaj, klik na link.
