# Analiza upotrebljivosti: klubovi u modulu Social

Zapis razgovora sa agentom (Claude Code), 29. 12. 2026.

- **Analizirani kod:** grana `social/novine-kluba`, commit `d3e81bb8c0b93c3249998688c5586ecb775b8d4c`.
  Brojevi linija u tekstu važe za taj commit.
- **Ekrani:** lista klubova, stranica kluba, Members, Club news, članak, zakazivanje izlaska,
  adventski kalendar i zatvaranje izlaska.
- **Način rada:** analiza je rađena čitanjem koda (šabloni, komponente, domenski model i
  specifikacija `social-kalendar-paketica`), bez pokretanja aplikacije i bez testiranja sa
  korisnicima. Usput nisu nastali prototipovi ni skripte, pa ovaj direktorijum sadrži samo
  ovaj dokument.

---

## 1. Početni zahtev

### Student

> pokreni analizu

### Agent

Nisam siguran koju analizu želiš da pokrenem. Nijedan alat u projektu se ne zove „analiza”, a ni
u tvojim specifikacijama ni u beleškama u `.workspace/` nema traga o njoj.

Ovo bi mogli biti kandidati (psw-* veštine može da pokrene samo student, kucanjem komande):

- **`/psw-pre-push brzi`** ili **`/psw-pre-push pun`**: proverava granu `social/novine-kluba` pre
  slanja. Gleda granice modula, build, arhitekturu i migracije, a pun način pokreće i testove
  modula i proverava klijent.
- **`/psw-zahtevi <zahtev>`**: razjašnjava novi zahtev i deli ga na funkcionalnosti. To bi imalo
  smisla ako se „analiza” odnosi na novine kluba, za koje još nema specifikacije.
- **`/code-review`**: pregled izmena na trenutnoj grani u potrazi za greškama.

Koju od ovih si mislila? Ako je u pitanju nešto treće, opiši šta treba da se analizira.

---

## 2. Kriterijumi

### Student

> Ništa od toga. Želim da sprovedemo analizu upotrebljivosti korisničkog interfejsa za klubove u
> modulu Social: lista klubova, stranica kluba, Members, Club news, članak, zakazivanje izlaska,
> adventski kalendar i zatvaranje izlaska.
>
> Zanima me da li bi se neko ko prvi put otvori aplikaciju snašao bez objašnjenja, a ne samo da
> li izgleda lepo.
>
> Pre analize mi pomozi da razumem šta konkretno treba gledati. Brine me da ćeš, ako ostanemo na
> visokom nivou, dati opšte savete. Predloži najviše 6 kriterijuma, za svaki jednu rečenicu
> objašnjenja i jedan primer iz naših ekrana. Još ništa ne analiziraj i ne menjaj nijednu
> datoteku.

### Agent

Van baze znanja: baza znanja nema lekciju o upotrebljivosti korisničkog interfejsa, pa se
kriterijumi ispod oslanjaju na opšte prihvaćene heuristike (u osnovi Nielsenove), svedene na
naše ekrane. Za svaki sam pročitao odgovarajući šablon da bi primer bio stvaran. To su mesta
koja treba proveriti, a ne presude.

1. **Nazivi na jeziku korisnika.** Natpisi treba da govore rečima koje novajlija već zna, a ne
   rečima koje tim koristi u kodu.
   *Primer:* jezičak se zove „Members”, a naslov na toj stranici „The crew”. Kartica koja
   najavljuje izlazak nosi oznaku „Advent calendar”. Da li će neko ko prvi put dođe shvatiti da
   su „izlazak”, „adventski kalendar” i „Gifts” jedna te ista stvar?

2. **Vidljivo stanje.** Korisnik u svakom trenutku treba da zna u kakvom je odnosu sa klubom i
   šta se upravo desilo.
   *Primer:* u adventskom kalendaru stanje poklona (zaključan, današnji, rešen) pokazuju samo
   ikonice katanca i štikliranja. Da li je bez objašnjenja jasno zašto se neki poklon ne može
   otvoriti?

3. **Pronalaženje akcija.** Ono što korisnik može da uradi treba da se vidi, a ne da se pogađa.
   *Primer:* „Make moderator”, „Make owner” i „Remove” stoje u meniju „⋯” na kartici člana.
   Dugme „Plan an outing” se pojavljuje samo u praznoj kartici kalendara, i to samo
   moderatorima. Da li bi vlasnik kluba sam našao oba?

4. **Orijentacija i povratak.** Korisnik treba da zna gde se nalazi i da se vrati korak unazad,
   a ne na početak.
   *Primer:* na stranicama Members i Club news dugme „Back to clubs” vodi na listu svih klubova,
   a ne na stranicu kluba. Na članku dugme „Back to Club news” vraća jedan nivo, kako se i
   očekuje. Da li je ta razlika namerna?

5. **Sprečavanje grešaka i oporavak.** Pre nepovratne radnje treba postojati potvrda, a kad
   nešto ne prolazi, korisnik treba da zna zašto.
   *Primer:* na formi za zakazivanje izlaska „Save outing” ostaje onemogućeno dok forma nije
   ispravna, a greške se pokazuju tek kad se polje dodirne. Na formi za zatvaranje izlaska ispod
   dugmeta stoji „Mark at least one member”. Da li zakazivanje treba isti takav nagoveštaj?

6. **Doslednost.** Ista radnja treba da ima isti naziv i isto ponašanje na svakom ekranu.
   *Primer:* poziv u klub se prihvata dugmetom „Accept” na listi klubova, a dugmetom „Accept
   invitation” na stranici kluba. Potvrda otkazivanja izlaska nudi „Cancel outing / Keep
   outing”, dok ostale potvrde nude „Delete / Cancel”.

**Predlog za samu analizu:** isti ekran izgleda različito posetiocu, članu, moderatoru i
vlasniku. Zato bih kriterijume primenjivao kroz nekoliko konkretnih zadataka iz ugla jedne
uloge, na primer „pridruži se klubu”, „otvori današnji poklon” i „zatvori izlazak”, a ne ekran
po ekran.

Da li ti ovih šest odgovara, ili bi neki zamenila pre nego što krenemo?

---

## 3. Analiza kroz zadatke

### Student

> Svih šest mi odgovara. Pokreni analizu kroz zadatke, kako si predložio:
>
> Posetilac: nađi klub i pridruži se.
> Član: otvori današnji poklon, reši mozgalicu i pročitaj članak u Club news.
> Vlasnik: pozovi člana, postavi ga za moderatora, zakaži izlazak i zatvori ga.
>
> Prođi svaki zadatak korak po korak kroz kod i zapiši gde bi neko ko je prvi put u aplikaciji
> zastao ili pogrešio. Daj najviše 8 problema, poređanih od najvažnijeg. Za svaki napiši:
> zadatak i ekran, šta korisnik doživi, koji kriterijum krši, datoteku i predlog rešenja. Odvoj
> ono što si potvrdio u kodu od onoga što pretpostavljaš i što treba proveriti sa pravim
> korisnikom. Ne menjaj nijednu datoteku.

### Agent

Analiza je gotova. Sva tri zadatka sam prošao kroz šablone i komponente, a za zakazivanje
izlaska sam pogledao i specifikaciju u `.workspace/specs/`. Nijednu datoteku nisam menjao.

Prvo tri ispravke mojih primera iz prethodne poruke, jer ih je kod opovrgao:

- **„Back to clubs” nije greška.** About, Members i Club news su sestrinski jezičci, pa korak
  nagore sa bilo kog od njih vodi na listu klubova. Članak se vraća na Club news, a zakazivanje
  na klub. Hijerarhija je dosledna.
- **Zaključani pokloni imaju tekst.** Ispod poklona piše koliko dana ostaje do otvaranja i
  „Open me”, tako da se stanje ne oslanja samo na ikonice.
- **„Plan an outing” se lako nalazi.** Vlasnik i moderatori uvek vide karticu kalendara, a u
  njoj je to dugme.

Putanje u nastavku su relativne prema `frontend/src/app/modules/social/`, osim gde je navedena
puna putanja.

#### Problemi, od najvažnijeg

**1. „Remove” izbacuje člana bez pitanja**
- **Zadatak i ekran:** vlasnik postavlja moderatora, stranica Members, meni „⋯”.
- **Šta korisnik doživi:** „Remove” stoji odmah ispod „Make moderator”. Jedan pogrešan klik
  izbacuje člana iz kluba, bez potvrde i bez mogućnosti da se vrati.
- **Kriterijum:** 5, sprečavanje grešaka.
- **Datoteka:** `club-membership/member-card/member-card.ts:53` (`choose('remove')` odmah
  emituje) i `club-membership/club-members/club-members.ts:135`.
- **Predlog:** ista potvrda unutar kartice koju već ima „Make owner”: „Remove Ana from the
  club?” sa dugmadima Remove i Cancel.
- **Potvrđeno u kodu.**

**2. „Make moderator” ne može da se poništi**
- **Zadatak i ekran:** vlasnik postavlja moderatora, stranica Members.
- **Šta korisnik doživi:** nema potvrde. Ako vlasnik pogreši osobu, ne postoji komanda kojom bi
  joj oduzeo ulogu.
- **Kriterijum:** 5.
- **Datoteka:** `club-membership/club-members/club-members.ts:57` (`commandsFor` nudi `promote`,
  a ništa obrnuto). Ni u izvornom kodu backenda nisam našao komandu za oduzimanje uloge.
- **Predlog:** potvrda koja kaže da se uloga ne može oduzeti, a dugoročno nova komanda za to.
  Komanda bi menjala backend i specifikaciju uloga, pa to nije mala izmena.
- **Potvrđeno u kodu.**

**3. Tekst obećava pogađanje odredišta, a ono se nigde ne pogađa**
- **Zadatak i ekran:** član otvara današnji poklon, kartica adventskog kalendara.
- **Šta korisnik doživi:** piše „Open a gift each day and guess the secret place.” Polje ispod
  poklona, međutim, proverava odgovor na mozgalicu tog dana, a odredište se otkriva samo od sebe
  na dan polaska (specifikacija `social-kalendar-paketica`). Član lako upiše ime grada i dobije
  „Not quite, try again”.
- **Kriterijum:** 1, nazivi na jeziku korisnika.
- **Datoteka:** `club-membership/club-outing/club-outing.html`, poruka ispod „Where are we
  going?”.
- **Predlog:** tekst koji opisuje šta se zaista radi, na primer „Open a gift each day and solve
  its puzzle. The place is revealed on the departure day.”
- **Neslaganje teksta i ponašanja je potvrđeno. Da li ljudi zaista upisuju grad, treba
  proveriti sa korisnicima.**

**4. „Save outing” je sivo, a ne kaže zašto**
- **Zadatak i ekran:** vlasnik zakazuje izlazak, stranica Plan an outing.
- **Šta korisnik doživi:** forma ima pet obaveznih polja i, zavisno od datuma polaska, 3 do 7
  poklona. Svaki poklon traži tekst i bar jedan prihvaćen odgovor. Dugme ostaje onemogućeno dok
  sve nije ispravno, a greške se vide tek za polja koja je korisnik dodirnuo. Ko preskoči jedan
  poklon, gleda u sivo dugme i ne zna šta fali.
- **Kriterijum:** 5.
- **Datoteka:** `outing-planning/plan-outing/plan-outing.html`.
- **Predlog:** obrazac koji već postoji u `outing-closing/attendance-form/attendance-form.html`:
  ispod dugmeta spisak onoga što nedostaje („Day 3 needs an accepted answer”), povezan sa
  dugmetom preko `aria-describedby`.
- **Potvrđeno u kodu.**

**5. Posle „Invite” ništa se ne menja tamo gde korisnik gleda**
- **Zadatak i ekran:** vlasnik poziva člana, odeljak Invite someone.
- **Šta korisnik doživi:** nema poruke o uspehu. Pozvana osoba se pojavljuje u odeljku „Waiting
  for an answer”, koji stoji iznad spiska članova, dakle van ekrana, dok je korisnik dole kod
  pretrage. Lako je kliknuti ponovo ili pomisliti da poziv nije otišao.
- **Kriterijum:** 2, vidljivo stanje.
- **Datoteka:** `club-membership/club-members/club-members.ts:200` i
  `club-membership/club-members/club-members.html`.
- **Predlog:** poruka „Invitation sent to Ana” (`.success`, `role="status"`) u samom odeljku za
  pozivanje.
- **Odsustvo poruke i raspored su potvrđeni. Da li server izbacuje već pozvane iz rezultata
  pretrage nisam proverio, pa ne znam da li „Invite” ostaje vidljivo.**

**6. Pozvana osoba još ne može da postane moderator, a to nigde ne piše**
- **Zadatak i ekran:** vlasnik poziva člana pa ga postavlja za moderatora, stranica Members.
- **Šta korisnik doživi:** posle poziva vlasnik traži tu osobu među članovima, ali je nema. Ona
  stoji u „Waiting for an answer” sa natpisom „Invited to the club” i jedinom akcijom
  „Withdraw”. Zadatak ne može da se završi u jednom prolazu, a korisnik ne zna zašto.
- **Kriterijumi:** 2 i 3.
- **Datoteka:** `club-membership/club-members/club-members.html`, red sa pozvanom osobom.
- **Predlog:** dopuniti natpis, na primer „Invited, can become a moderator once they accept”.
- **Ponašanje je potvrđeno. Da li vlasnik zaista zastane, treba proveriti sa korisnicima.**

**7. Prazan spisak prisutnih šalje na pogrešno mesto**
- **Zadatak i ekran:** vlasnik zatvara izlazak, forma Who was there?.
- **Šta korisnik doživi:** piše „Accept join requests on the club page”, a zahtevi za
  učlanjenje se prihvataju na jezičku Members, ne na stranici kluba.
- **Kriterijumi:** 1 i 4.
- **Datoteka:** `outing-closing/attendance-form/attendance-form.html`, poruka `@empty`.
- **Predlog:** „…on the Members tab”, a još bolje kao link na taj jezičak.
- **Potvrđeno u kodu.** Slučaj je redak, ali greška je jasna.

**8. Posetilac mora da pogodi gde su klubovi i kako se pridružuje**
- **Zadatak i ekran:** posetilac traži klub i pridružuje se, zaglavlje i stranica kluba.
- **Šta korisnik doživi:** „Clubs” je treća stavka u grupi „Social”, iza „Blogs” i „My blogs”.
  Na kartici kluba nema poziva na učlanjenje. „Request to join” stoji tek na stranici kluba,
  desno u redu sa jezičcima, gde se može prevideti.
- **Kriterijum:** 3, pronalaženje akcija.
- **Datoteke:** `frontend/src/app/core/header/header.ts:128` i
  `club-membership/club-detail/club-detail.html`.
- **Predlog:** prvo posmatrati korisnike, pa tek onda menjati. Zaglavlje pripada platformskom
  timu, pa bi izmena tamo išla preko njih.
- **Samo pretpostavka.** Ostatak puta posetioca je čist: posle zahteva stanje se odmah menja u
  „Your join request is pending.”

#### Šta proveriti sa pravim korisnicima

Problemi 3, 6 i 8 i nepoznati deo problema 5 zavise od toga kako se ljudi ponašaju, ne od
koda. Najjeftinija provera: tri do pet osoba koje nikada nisu otvorile aplikaciju dobiju iste
zadatke, a ti beležiš gde zastanu i šta pogrešno kliknu. Ne objašnjavaš ništa dok ne završe.

Problemi 1, 2, 4 i 7 su potvrđeni i ne traže test. Kod problema 2 jedino treba odlučiti da li
nova komanda ulazi u ovu granu ili u posebnu specifikaciju.

---

## 4. Razrada problema 1: „Remove” bez potvrde

### Student

> Najviše me zanima problem 1, „Remove" bez potvrde. Objasni mi ga detaljnije, ali kratko:
>
> 1. Zašto je ovo ozbiljnije od ostalih i šta sve izbačeni član gubi, a šta ostaje sačuvano?
> 2. „Make owner" već ima potvrdu u kartici. Predlažem da „Remove" radi isto. Da li je to bolje
>    od poništavanja, npr. „Ana was removed. Undo"? Uporedi ta dva rešenja.
> 3. Šta tačno treba da piše u potvrdi, da korisnik razume posledicu?
> 4. Da li i „Make moderator" treba potvrdu, pošto ne može da se poništi, ili bi previše
>    potvrda dovelo do toga da ih ljudi klikću bez čitanja?
> 5. Koje datoteke bi se menjale i kako bi to testirala?
>
> Još ništa ne menjaj.

### Agent

Za odgovor sam pročitao kako backend izbacuje člana: `Club.RemoveMember` i
`ClubRosterService.RemoveMemberAsync`, uz testove koji pokrivaju bivše članove. Ništa nisam
menjao.

#### 1. Zašto je ovo najozbiljnije

Ostali problemi koštaju korisnika vremena. Ovaj trajno menja stanje drugog čoveka, a pokreće
ga jedan klik u meniju gde „Remove” stoji odmah ispod „Make moderator”. Još dve stvari ga
pogoršavaju:

- Izbačeni član **odmah dobija obaveštenje** „You were removed from {klub}.”
  (`backend/Modules/Social/Social.Application/ClubRoster/ClubRosterService.cs:85`). Greška je
  dakle vidljiva drugoj osobi, ne samo vlasniku.
- **Povratak nije isti kao pre.** Član može da pošalje novi zahtev za učlanjenje
  (`RequestToJoin` proverava samo trenutno članstvo), ali neko mora ponovo da ga prihvati, a
  vraća se kao običan član.

| Gubi | Ostaje sačuvano |
|---|---|
| Članstvo i ulogu (moderator ne dobija ulogu nazad pri povratku) | Svoje mesto među učesnicima postojećih priča u Club news (`Editing_keeps_a_former_member_who_is_already_a_participant`) |
| Rešavanje poklona tekućeg izlaska (`ParcelSolving.cs:61` traži člana) | Svoje dosadašnje odgovore u kalendaru. Zapisi ostaju u bazi, ali ih statistika više ne broji |
| Mesto u „Most active members” i u statistici zatvaranja izlaska | Uticaj na „Average participants”, koji broji i bivše članove |
| Pravo da menja ili briše priče koje je sam napisao | Same te priče. Vlasnik i dalje može da ih obriše |

#### 2. Potvrda ili „Undo”

Van baze znanja: obe tehnike služe sprečavanju grešaka, ali pomažu u različitim situacijama.

| | Potvrda u kartici | „Ana was removed. Undo” |
|---|---|---|
| Kada je bolja | Za retku radnju sa posledicom | Za čestu radnju, gde bi potvrde postale smetnja |
| Obaveštenje Ani | Ne odlazi dok vlasnik ne potvrdi | Već je otišlo, osim ako se komanda ne odloži |
| Backend | Ništa se ne menja | Treba nova komanda koja vraća člana sa starom ulogom, jer sada vraćanje ide samo kroz zahtev ili poziv, i to kao običan član |
| Frontend | Postojeći obrazac iz „Make owner” | Nova poruka koja sama nestaje, što znači tajmer, a to nijedan naš ekran sada ne radi |
| Doslednost | Isto kao „Make owner”, brisanje kluba, brisanje priče i otkazivanje izlaska | Jedini takav slučaj u aplikaciji |

**Preporuka: potvrda.** Izbacivanje je retko, a „Undo” bi ovde zahtevao novu backend komandu i
novi obrazac na frontendu. U ovom projektu oba traže dogovor, pa to nije mala izmena.

#### 3. Tekst potvrde

Potvrda treba da imenuje osobu, kaže posledice i ima dugme sa glagolom umesto „Confirm”:

> **Remove Ana from Planinari?**
> Ana is told about it and can come back only through a new join request. The stories Ana is
> in stay.
> [Remove] [Cancel]

Za moderatora se dodaje „…and loses the moderator role.” Dugme „Remove” ponavlja reč iz menija,
pa korisnik zna da potvrđuje baš to.

#### 4. Da li „Make moderator” treba potvrdu

Da, ali iz razloga koji ne važi za svaku radnju. Ljudi prestanu da čitaju potvrde kad ih
dobijaju za česte i bezopasne radnje. Zato je pravilo: potvrda samo kad je radnja **retka i
nepovratna** (ili teško povratna) **i ima posledicu po druge**. Unapređenje ispunjava sve
uslove: moderator dobija pravo da prihvata i izbacuje članove, zakazuje izlaske i piše priče, a
ulogu mu niko ne može oduzeti.

Na stranici Members bi tako potvrdu imale tri retke radnje iz menija „⋯”. Česte radnje,
prihvatanje i odbijanje zahteva i povlačenje poziva, ostaju bez nje. Tekst opet imenuje
posledicu: „Make Ana a moderator? Ana will be able to accept and remove members, plan outings
and write stories. This cannot be undone.”

Bolje dugoročno rešenje je komanda za oduzimanje uloge. Tada potvrda za unapređenje ne bi bila
potrebna, ali to je nova funkcionalnost i ide kroz specifikaciju.

#### 5. Datoteke i provera

Samo frontend, u grupi `club-membership`. Ni ugovori (`Contracts`) ni backend se ne menjaju:

- `member-card/member-card.ts` i `.html`: umesto jednog `confirmingTransfer: boolean` jedan
  ulaz koji kaže šta se potvrđuje (`'transfer' | 'remove' | 'promote' | null`). Taj tip pripada
  samo klijentu, pa se izvozi iz `member-card.ts` (pravilo 2 iz `frontend/AGENTS.md`). Uz to idu
  izlazi za „traži potvrdu”, „potvrdi” i „odustani”.
- `club-members/club-members.ts` i `.html`: umesto `confirmingOwnerId` signal sa osobom i
  radnjom, a meni samo traži potvrdu, ne pokreće komandu.
- Usput postoji jedan propust i kod postojećeg „Make owner”. Kad se meni zatvori, fokus
  tastature se gubi, jer stavka nestaje, a potvrda se ne fokusira. Pravilo iz
  `frontend/AGENTS.md` kaže da se tada koristi `focusElement(id)`, sa `id`-jem potvrde u svakoj
  kartici.

Zbog konvencije sa jednim ulazom bih te prvo pitao da li je to obrazac koji tim želi, pre nego
što ga napišem.

**Provera** (testovi za frontend se ne pišu, pa je provera ručna):

1. Kao vlasnik: „Remove” otvara potvrdu, „Cancel” zadržava člana, „Remove” ga izbacuje. Isto
   za „Make moderator” i „Make owner”.
2. Kao moderator: izbacivanje običnog člana radi isto, a kod drugog moderatora stavke nema.
3. Samo tastaturom: Tab do „⋯”, Enter, izbor stavke. Fokus mora da se nađe u potvrdi, a ne na
   početku stranice.
4. U Mailpitu proveriti da obaveštenje „Removed from a club” stiže tek posle potvrde, a ne
   posle „Cancel”.
5. Na kraju `npm run lint`, build i `/psw-pre-push brzi`.

---

## 5. Čuvanje zapisa

### Student

> Sačuvaj kao markdown dokument ovu konverzaciju o analizi upotrebljivosti u direktorijum
> docs/analysis/tamararikanovic04. Uključi sve moje poruke i tvoje odgovore: kriterijume, analizu
> sa osam problema i detaljnu razradu problema „Remove". Ako je usput generisan interesantan
> propratni sadržaj (npr. prototipovi ili skripte za analizu), sačuvaj njih odvojeno.
>
> Na kraju formiraj commit na grani analysis/tamararikanovic04 i uradi push. Granu napravi od
> origin/development, a ne od social/novine-kluba, i u commit stavi samo taj direktorijum. Granu
> social/novine-kluba ne menjaj, jer je na reviziji u PR-u #151. Ne otvaraj pull request.
>
> Zatim ispiši ovde u konzolu punu adresu commita na centralnom repozitorijumu.
>
> Kad završiš, vrati me na granu social/novine-kluba.

### Agent

Ovaj dokument je taj zapis. Propratnog sadržaja nema: analiza je rađena čitanjem postojećeg
koda, bez prototipova i skripti.
