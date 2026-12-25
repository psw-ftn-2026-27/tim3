# Runda 5: prototip za P1 (mapa tastaturom), P2 (prsten fokusa) i P6 (najava greške)

Zakrpa: `/private/tmp/claude-501/s/177468270902/scratchpad/prototip/4-mapa-tastaturom.patch` (putanje od `frontend/`; iz korena repozitorijuma ide sa `git apply --directory=frontend`). Pravi repozitorijum nije menjan. Svi izmenjeni fajlovi su platformski.

## Šta je izmenjeno

**P1, mapa** (`src/app/shared/map/location-map/`)
- Kad mapa dobije fokus tastature, u sredini se vidi nišan, a pri dnu tekst „Arrows move the map, + and − zoom, Enter chooses the middle.“
- Enter bira mesto pod nišanom po istim pravilima kao klik: položaj, tačka u nizu ili centar kruga. Nijedna stranica ne mora da se menja.
- Enter radi samo dok se nišan vidi. Ne reaguje na držanje tastera, ni kad je fokus na pinu, linku ili dugmetu u mapi.
- Kad se tačke dodaju u niz, drugi Enter na istom mestu ne pravi duplikat.
- Mapa ima ime za čitač ekrana. Uloga je `application` kad se bira mesto (da strelice stignu do mape), inače `group`.
- Dopunjen je `src/app/shared/map/README.md`.

**P2, prsten fokusa**
- `_base.scss`: `--color-focus` umesto `--line-strong`.
- `header.scss`, `user-menu.scss`: uklonjeno `outline: none`; prsten stoji unutar linka.
- `_components.scss`: dugme na slici (`.on-picture`) ima beo prsten, jer bi morski na zatamnjenoj slici imao samo 1,3–2,2:1.

**P6, najava greške**
- `role="alert"` u `login.html`, `register.html` i na četiri mesta u `chat.html`.

Korišćeni su samo `host`, `computed()`, `@if` i događaj tastature, koji se u projektu već koriste. Nema novih biblioteka ni reference `#ime`.

## Provera

| Provera | Rezultat |
|---|---|
| `npx tsc --noEmit -p tsconfig.app.json` | bez grešaka |
| `npx ng lint` | „All files pass linting“ |
| postojeći testovi | prolaze |
| 4 privremena testa za tastaturu | prolaze; nisu u zakrpi, jer se frontend testovi ne pišu bez dogovora. Kopija: `kopija-p1/tmp-keyboard.spec.ts.txt` |

Testovi rade u jsdom-u, koji ne crta stranicu. Izgled nišana i pravo ponašanje fokusa treba potvrditi u pregledaču.

## Kontrast prstena (potrebno 3:1)

| Podloga | Svetla, staro → novo | Tamna, staro → novo |
|---|---|---|
| pozadina i mrlje (najgore) | 1,79 → 5,34 | 2,35 → 8,80 |
| staklo zaglavlja | 1,81 → 5,89 | 2,41 → 9,82 |
| kartica, meni naloga | 1,82 → 6,36 | 2,43 → 10,56 |
| pilula u meniju naloga | 1,81 → 5,84 | 2,42 → 9,72 |
| pilula glavnog menija | 1,75 → 4,45 | 2,18 → 6,46 |
| ton Tours | 1,79 → 5,21 | 2,21 → 7,16 |
| ton Games | 1,78 → 4,93 | 2,29 → 7,98 |
| ton Social | 1,78 → 5,08 | 2,37 → 8,87 |

„Staro“ je odnos boje `--line-strong`. Linkovi u zaglavlju i meniju naloga ranije uopšte nisu imali prsten.

Beo prsten na slici: 8,0:1 ili više na punoj senci, 2,6–8,2:1 na polovini senke, a bez senke na najsvetlijem nebu samo 1,2:1. Skripta: `contrast-p2.mjs`.

## Koraci za proveru uživo

1. Početna, Tab kroz zaglavlje: svaki link ima jasan prsten. Otvoriti meni naloga i proći stavke. Ponoviti u tamnoj temi i na širini ispod 1024px.
2. Kupljena tura, početak, „Where are you now?“: Tab do mape. Očekivano: prsten, nišan i tekst.
3. Strelica desno dva puta, pa Enter. Očekivano: zeleni kvadrat pod nišanom, poruka „Your position is saved“ i omogućeno dugme za početak.
4. Klik mišem na istu mapu posle osvežavanja stranice: nišan se ne pojavljuje, a klik radi kao pre.
5. `/exploration/create`: na mapi Enter dodaje tačku 1. Vratiti fokus na mapu ako ga je stranica pomerila; još jedan Enter bez pomeranja ne dodaje ništa; strelica pa Enter dodaje tačku 2.
6. Paketi, „Near a place“: Enter postavlja centar kruga.
7. Tab do „Show all“ ili do „+“ na mapi, pa Enter: radi dugme, mesto se ne bira.
8. `/login` sa pogrešnom lozinkom: poruka u DOM-u ima `role="alert"`.

## Poznati nedostaci

- **Pinovi:** i dalje su u redosledu Taba kao dugmad koja na Enter ne rade ništa. Izbor i brisanje pina traže listu pored mape. To je drugi deo nalaza P1 i nije rešen.
- **Slepi korisnik** može da izabere sredinu, ali ne zna koje je to mesto. Za to treba pretraga adrese ili koordinate.
- **Mešanje miša i tastature:** o tome da li se nišan vidi odlučuje `:focus-visible`, pa posle klika mišem može zavisiti od pregledača.
- **Uloga `application`** u nekim čitačima isključuje čitanje strelicama unutar mape. Potrebna je proba u VoiceOver-u i NVDA-u.
- **Poruka „Your position has not been set yet.“** sklonjena je dok je mapa u fokusu, da se ne preklopi sa uputstvom.
- **Tekstovi stranica** i dalje kažu samo „Click the map…“; treba ih dopuniti u modulima.
- **Ostatak P2:** `my-blogs.scss` (tim Social) i redovi listi u Games i dalje prikazuju fokus bledim obodom. `outline: none` ostaje na karticama koje imaju svoj jak prsten.
