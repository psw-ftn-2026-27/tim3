# Problem u fokusu: sesija istekne dok korisnik radi

Objedinjuje nalaze F2 i N7, a dodiruje N1, N2 i F1.

## Šta se dešava

Prijava važi 60 minuta u razvojnom okruženju (`appsettings.Development.json`), a 360 u osnovnoj
konfiguraciji. Frontend čita korisnika iz tokena i nigde ne gleda da li je token istekao
(`core/auth/auth.ts`). Ana piše blog duže od toga i klikne „Save draft":

1. Server odgovori 401 bez teksta. `serverMessage` nema šta da prikaže, pa piše samo „Could not
   create the blog.".
2. Zaglavlje i dalje pokazuje Anin nalog i stanje novčanika. Na strani nema nijednog linka za prijavu.
3. Ako sama shvati i ode na `/login`, Angular uništi stranu sa formom. Tekst je nestao, bez pitanja.
4. Posle prijave završi na početnoj, ne na blogu.

Koraci 1 i 2 su viđeni u pregledaču, kao i gubitak teksta pri odlasku sa strane
(`merenja-uzivo.md`, U4 i U5; slika `ekrani/01-istekla-sesija-blog.jpg`).

**Zašto baš ovaj problem:** pogađa svaku stranu sa formom, gubi se korisnikov rad, a uzrok je na
jednom mestu.

## Zašto očigledna rešenja nisu dovoljna

| Ideja | Zašto ne |
|---|---|
| Samo bolja poruka „Log in" | Odlazak na `/login` uništava formu, dakle vodi pravo u gubitak |
| Automatski preusmeriti na `/login` | Isto, samo brže i bez izbora |
| Duže trajanje tokena | Ređe, ali isto; i slabija bezbednost |
| Čuvati svaku formu u `localStorage` | Izmena u desetak formi u četiri tima; pomaže i za F1, ali je mnogo veća |
| Refresh token | Pravo dugoročno rešenje, ali nov koncept na serveru i u kursu |

## Rešenje

**Prijava se dešava preko otvorene strane.** Strana se ne uništava, pa ni tekst.

1. Presretač (`auth-interceptor.ts`) prepozna 401 i javi `Auth` da je sesija istekla.
2. Ispod zaglavlja se pojavi traka: „Your session has expired. Log in as … to continue. This page stays
   open.", sa poljem samo za lozinku. Nalog je zadat, pa strana ne može da završi u tuđem.
3. **Čitanje (GET)** sačeka prijavu i ponovi se jednom sa novim tokenom, pa se strana sama dovrši.
4. **Komanda (POST, PUT, DELETE) se nikad ne ponavlja sama.** Korisnik ponovo klikne „Save draft".
   Odgovor 401 znači da komanda nije
   izvršena, ali od klika do prijave može proći mnogo vremena, pa korisnik ponovo potvrđuje da to i
   dalje želi.
5. `serverMessage` za 401 kaže da je sesija istekla. To važi za sve komande koje ga koriste.
6. Prijava i registracija vraćaju korisnika na stranu sa koje je došao.

Kod je u `prototip/1-istekla-sesija.patch`. Napravljen je i isproban u kopiji projekta; **aplikacija
nije menjana**.

| | Pre | Prototip |
|---|---|---|
| Poruka posle „Save draft" | „Could not create the blog." | „Your session has expired. Log in at the top of the page and try again." |
| Mesto za prijavu na strani | nema | traka |
| Tekst posle prijave | izgubljen | sačuvan, sledeći „Save draft" uspeva |
| Korpa otvorena sa isteklom sesijom | kartica „Log in", pa početna (po kodu, nije mereno) | učita se sama posle prijave |
| Prijava sa stranice ture | početna | ta ista tura |

Lint i provera tipova prolaze, kao i 33 od 33 postojeća testa. Svi su o mapi, pa prijavu
ne proveravaju; novi testovi nisu pisani.

## Šta je osporavanje promenilo

Prva verzija je izgledala gotovo, jer je blog radio. Agent koji je dobio zadatak da je obori našao je:

- **Strana čije je čitanje dobilo 401 nije oživljavala** ni posle prijave. Takvih kartica ima u 54
  šablona. Zato GET sada čeka prijavu (tačka 3).
- **Traka je pamtila otkucanu lozinku** i pokazala bi je sledećem korisniku. Sada se svaki put pravi nova.
- **Traka je, po kodu, na telefonu mogla da prekrije dugme za čuvanje.** Sada ima svoje mesto ispod
  zaglavlja. Na 375 px dugme ostaje vidljivo, ali traka zauzima 284 px i pri skrolovanju prekriva gornji
  deo sadržaja (`ekrani/08-prototip-telefon.jpg`).
- **Obaveštenja uživo** nisu se pokretala posle prijave u traci. Sada se pokreću.

## Šta ostaje otvoreno

- **F1:** ako korisnik klikne drugi link, ide nazad ili osveži stranu, tekst se i dalje gubi svuda osim
  na turi. `prototip/3-gubitak-teksta-blog.patch` to rešava za nov blog, po uzoru na `canLeave()` iz
  `create-tour.ts`, ali je svaki nov `canDeactivate` odluka
  platforme.
- **Uplata administratora** je u modalnom dijalogu, pa traka iza njega ne može da se klikne (Payment).
- **Dve kartice:** prijava u jednoj ne gasi traku u drugoj.
- **Pravila:** presretač uvodi `catchError` i `switchMap`, a povratak na prethodnu stranu čita
  `Router.currentNavigation()`. Oba su u `core/`, ali traže odluku platforme i dopunu `AGENTS.md`.
- **Vlasništvo:** izmena u `quiz-playing.ts` pripada timu Games.

## Manja ispravka: aktivna tura (S1 i S2)

**Problem:** stranica svakih 10 sekundi pita server gde je korisnik. Kad jedan upit padne, cela strana
postaje greška i proveravanje trajno stane. I kad sve radi, svaki odgovor je nov objekat, pa mapa misli
da je dobila novu tačku i vrati se na početni kadar.

**Rešenje** (`prototip/2-aktivna-tura.patch`): strana pamti poslednju poznatu turu, po uzoru na
`play-social-challenge.ts`, i pokušava ponovo. Mapa dobija dva obična broja, koji ostaju jednaki dok se
tačka ne promeni. Osporavanje je i ovde našlo grešku koju je uvela prva verzija: krila je serversku
poruku „Set your position on the map first.".

## Za odbranu, tri minuta

1. **Analiza:** upotrebljivost interfejsa kroz pet sekcija i sedam tokova. Od 76 prijavljenih osporeno je
   ili provereno 68; posle spajanja duplikata i jednog obaranja ostalo je 70, a dopunske runde su dodale 10: ukupno 80, tri najteža.
2. **Problem:** sesija istekne usred pisanja. Poruka ne kaže zašto, a prijava briše tekst.
3. **Rešenje:** prijava u traci preko otvorene strane. Čitanja se nastavljaju sama, a komande ponavlja
   korisnik, jer posle pauze treba sam da odluči da li to i dalje želi.

Pitanja koja mogu da se postave: zašto se POST ne ponavlja sam; zašto ne samo duži token; šta F1 i dalje
ostavlja otvoreno; kako znaš da prototip radi (merenje pre i posle, ali nad lažnim API-jem).
