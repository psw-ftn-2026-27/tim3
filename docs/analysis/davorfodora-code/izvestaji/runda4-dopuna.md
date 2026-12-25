# Runda 4: dopuna za strane koje u rundi 1 nisu pročitane

Samo čitanje koda. Ništa nije pokrenuto, testovi nisu puštani, repozitorijum nije menjan.
Skraćenice: `G/` = `frontend/src/app/modules/games/`, `BG/` = `backend/Modules/Games/`.

## Pregled

| ID | Problem | Težina | Sigurnost | Tok | Vlasnik |
|---|---|---|---|---|---|
| D1 | Svaka izmena lokacijskog izazova poništi započete potrage, a neke trajno zaglavi | 3 | potvrđeno u kodu | T5, T7 | games |
| D2 | „Save" odmah objavljuje nov lokacijski izazov, a strana to ne kaže | 2 | potvrđeno u kodu | T7 | games |
| D3 | Uspešan „Save" kviza i tematskog izazova ne daje nikakvu potvrdu | 2 | potvrđeno u kodu | T7 | games |
| D4 | Na svako odbijeno pokretanje igre kartica nudi „Set your position on the map" | 2 | potvrđeno u kodu | T5 | games |
| D5 | Posle pravljenja tematskog izazova otvara se spisak, a ne strana za lanac | 1 | potvrđeno u kodu | T7 | games |
| D6 | Tačan odgovor je polje za više izbora, a dozvoljen je samo jedan | 1 | potvrđeno u kodu | T7 | games |
| D7 | Greška slanja slike ostaje i kad se otvori druga skrivena tačka | 1 | potvrđeno u kodu | T7 | games |

## Nalazi

### D1. Svaka izmena lokacijskog izazova poništi započete potrage, a neke trajno zaglavi
- **Dokaz:** `BG/Games.Domain/LocationChallenges/LocationChallenge.cs:47-48` pri svakoj izmeni briše sve
  tačke i dodaje nove, a svaka nova dobija nov ID (`HiddenPoint.cs:18`). Učešće pamti stare ID-jeve i
  izazov je rešen samo kad je njihov broj **jednak** broju tačaka (`LocationChallengeParticipation.cs:48-50`).
  `BG/Games.Application/LocationChallengeAuthoring/LocationChallengeAuthoringService.cs:38-47` ne gleda da li
  neko upravo igra. Strana izmene to ne pominje (`G/location-challenge-authoring/edit-location-challenge/edit-location-challenge.html:62-77`).
- **Scenario:** istraživač je našao 2 od 3 mesta. Administrator ispravi slovo u nazivu.
- **Posledica:**
  1. Istraživač vidi 0/3 (`LocationChallengeParticipationReadRepository.cs:102`). Prvo sledeće mesto
     podiže broj na 3, pa je izazov „rešen" sa jednim ponovo nađenim mestom.
  2. Ako administrator uz to smanji izazov na 2 tačke, broj ide sa 2 na 3 i nikad više nije jednak 2.
     Izazov ne može da se reši. Odustajanje ne postoji (`BG/Games.Api/LocationChallengeSolvingController.cs`),
     a dok je aktivan, server odbija svaki drugi lokacijski izazov van lanca (`LocationChallengeHunt.cs:86-89`).
     Izlaz je samo da administrator obriše izazov.
- **Zašto 3, a ne 4:** po posledici je 4, ali traži da izmena padne usred nečije potrage. Učestalost nije poznata.
- **Najmanja popravka:** u domenu zadržati ID tačke koja se nije promenila (ista slika i mesto), a izazov
  smatrati rešenim kad su nađene sve **trenutne** tačke. Do tada, rečenica iznad „Save": „Saving resets the
  progress of explorers who are on this hunt." Predlog nije isproban.
- **Pokušaj obaranja:** lanac je zaštićen, jer se menja samo dok je tematski izazov nacrt. Nalaz važi za
  samostalne izazove. Postojeći test `Update_replaces_the_hidden_points_with_the_new_list` potvrđuje zamenu
  tačaka. Test izmene tokom potrage nisam našao, ali pretraga je bila samo po nazivima.

### D2. „Save" odmah objavljuje nov lokacijski izazov, a strana to ne kaže
- **Dokaz:** `G/location-challenge-authoring/location-challenge-form/location-challenge-form.html:129`; izazov
  nema status, a spisak za igrače uzima sve van lanca (`LocationChallengeParticipationReadRepository.cs:20-21`).
  Kviz, društveni i tematski izazov prvo nastaju kao nacrt.
- **Scenario:** administrator sačuva napola unet izazov da ga dovrši sutra, kao što radi sa kvizom.
- **Posledica:** istraživači ga odmah vide i mogu da ga pokrenu. Kasnija izmena onda izaziva D1.
- **Najmanja popravka:** na strani za pravljenje, samo van lanca: „Explorers can play this challenge as soon as you save it."

### D3. Uspešan „Save" kviza i tematskog izazova ne daje nikakvu potvrdu
- **Dokaz:** `G/quiz-authoring/edit-quiz/edit-quiz.ts:117-129` i
  `G/thematic-challenge-authoring/edit-thematic-challenge/edit-thematic-challenge.ts:104-116` posle uspeha samo
  ponovo učitaju podatke. Strana ostaje ista, bez `.success`. Objava kviza na istoj strani ima poruku (`edit-quiz.ts:211`).
- **Scenario:** administrator promeni opis, klikne „Save" i dugme na tren posivi.
- **Posledica:** ne zna da li je sačuvano, pa klikće ponovo ili osvežava stranu.
- **Najmanja popravka:** `<p class="success" role="status">Changes saved.</p>` uz dugme, po uzoru na `transitionMessage`.
- **Razlika od S15:** S15 govori o tekstu dok čuvanje traje, ovo o ishodu.

### D4. Na svako odbijeno pokretanje igre kartica nudi „Set your position on the map"
- **Dokaz:** `G/games-home/game-card/game-card.html:36-43` prikazuje dugme uz svaku grešku. Greška može biti i
  „Only one location challenge can be active at a time…" (`LocationChallengeHunt.cs:88`), „This social challenge
  is not active at this time of day." (`SocialChallengePlay.cs:99`) ili prekid veze.
- **Scenario:** istraživač ima aktivan izazov na drugoj strani spiska i pokuša da pokrene nov.
- **Posledica:** jedino ponuđeno dugme ne rešava problem, a poruka ne kaže koji je izazov aktivan ni gde je.
- **Najmanja popravka:** dugme nazvati neutralno „Show the map" i vizuelno ga odvojiti od greške. Za aktivan
  izazov dodati njegov naziv u poruku servera.
- **Pokušaj obaranja:** za „You're too far away." i „Set your position on the map first." dugme je tačno, zato 2.

### D5. Posle pravljenja tematskog izazova otvara se spisak, a ne strana za lanac
- **Dokaz:** `G/thematic-challenge-authoring/create-thematic-challenge/create-thematic-challenge.ts:45-46` odbacuje
  ID koji `create` vraća (`thematic-challenge-authoring.ts:24`). Kviz vodi na svoju stranu (`create-quiz.ts:46`).
- **Posledica:** lanac je sledeći obavezan korak, a administrator mora prvo da nađe izazov u spisku.
- **Najmanja popravka:** `navigate(['/games/thematic-challenges', id, 'edit'])`.

### D6. Tačan odgovor je polje za više izbora, a dozvoljen je samo jedan
- **Dokaz:** `G/quiz-authoring/question-form/question-form.html:28-31` je `checkbox`; server traži tačno jedan (`BG/Games.Domain/Quizzes/Question.cs:56`).
- **Posledica:** promena tačnog odgovora traži dva klika, a ako se prvi zaboravi, server odbije. Poruka je jasna i unos ostaje.
- **Najmanja popravka:** pri izboru jednog odgovora skinuti oznaku sa ostalih.

### D7. Greška slanja slike ostaje i kad se otvori druga skrivena tačka
- **Dokaz:** `photoError` se prazni samo na početku novog slanja (`edit-location-challenge.ts:70`,
  `create-location-challenge.ts:33`), a `photoUsed` prazni samo adresu (`edit-location-challenge.html:76`).
  Poruka se vidi uz svaku otvorenu tačku (`location-challenge-form.html:57-58`).
- **Posledica:** „Could not upload the photo." stoji uz tačku za koju slika nije ni birana.
- **Najmanja popravka:** na `photoUsed` isprazniti i `photoError`, u obe strane.

## Provereno i odbačeno

- **Objava kviza gubi otvoreno pitanje:** ne, objava staje i traži čuvanje ili odustajanje (`edit-quiz.ts:200-204`).
- **Objavljen društveni ili tematski izazov otvara formu koju server odbija:** link ka izmeni postoji samo za nacrt.
- **Brisanje lokacijskog izazova zaključava igrača:** ne, učešće bez izazova se ne računa (`LocationChallengeParticipationRepository.cs:26-34`).
- **Izmena hronike izbacuje bivše članove:** ne, ostaju označeni i server ih prihvata.
- **„requires instructions" bez takvog polja:** kod samostalnog kviza spisak uslova već piše „A short description".
- **Prekidači obaveštenja:** prikazuju stanje sa servera, a greška se ispisuje iznad spiska.
- **Forme za cilj i klub:** nema novih nalaza preko F1, F3, F4, F10 i P7.

## Šta nije provereno

- D1 je izveden čitanjem domena i upita, nije reprodukovan nad bazom.
- Izgled, razmaci i ponašanje na telefonu za ove strane nisu gledani.
