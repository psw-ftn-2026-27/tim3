# Analiza kvaliteta softvera: performanse serverske aplikacije

- **Student:** andreagvozdenovic, podtim Platforma
- **Datum:** 27. 12. 2026.
- **Vrsta analize:** da li aplikacija ostaje brza kad bude mnogo tura, kupovina i korisnika
- **Obuhvat:** spisak i prolazak ture, kupovina i administratorska tabla
- **Razrađen problem:** levak na tabli sa mnogo podataka ne vraća odgovor
- **Rešenje:** prolasci se čitaju jednom i grupišu u rečnik po korisniku i turi (30 dana: oko 0,8 s umesto preko 40 s)
- **Agent:** Claude Code

Ovo je zapisnik razgovora. Moje poruke su navedene doslovno, a odgovori agenta u celini. Izostavljene su samo
kratke poruke o toku rada i napomena o čuvanju ovog dokumenta. Rešenje je prototip i nije ugrađeno u aplikaciju.

---

## Potez 1: šta ima smisla gledati

**Andrea:**

> Želim da sprovedemo analizu performansi serverske aplikacije, gde me zanima da li će aplikacija ostati brza kad bude mnogo tura, kupovina i korisnika. Pre analize mi objasni šta konkretno ima smisla gledati, da ne ostanemo na visokom nivou. Daj mi dovoljno informacija da razumem, bez previše teksta.

**Agent:**

Van baze znanja: performanse nisu obrađene u lekcijama kursa, pa ovo objašnjavam mimo njih.

„Da li je brzo“ zavisi od toga koliko ima podataka. Zato je glavno pitanje: **kad podataka bude 100 puta više, da li stranica radi skoro isto ili 100 puta sporije?**

#### Pet stvari koje ima smisla gledati

**1. Da li baza čita samo ono što joj treba (indeksi).** Bez indeksa baza prolazi kroz celu tabelu, kao kad tražiš reč u knjizi bez registra.
*Kod nas:* u podešavanjima tabele sa prolascima tura (`TourExecutions`) nema indeksa ni po korisniku ni po turi, a ta tabela stalno raste.

**2. Koliko upita ide po jednom zahtevu.** Ako se za svaku stavku šalje poseban upit, 50 stavki znači 50 odlazaka u bazu. To se zove N+1.
*Kod nas:* korpa za svaku turu posebno pita da li je dostupna (`TourAvailability`).

**3. Koliko podataka se učita, a koliko prikaže.** Dobro je da baza vrati samo jednu stranicu.
*Kod nas:* pretraga tura na tabli učita sve ture koje odgovaraju nazivu, a prikaže 20.

**4. Cena rada između modula.** Kod nas nema spajanja tabela različitih modula, pa se podaci spajaju u memoriji. To je cena modularnog monolita, a pitanje je kolika je.
*Kod nas:* levak uzima sve kupovine perioda, pa za njih traži prolaske iz modula Exploration.

**5. Više korisnika odjednom.** Nešto što je brzo za jednog može da zastane kad ga traži pedeset njih.

Ovo su za sada samo **sumnje iz koda**. Tek merenje pokazuje da li je nešto stvaran problem.

#### Šta ne bih gledala

Sitnice u C# kodu, na primer koja petlja je brža. Najviše vremena obično odlazi na bazu, pa bi nam to odvuklo pažnju.

#### Kako bismo merile

1. Napravim posebnu probnu bazu sa mnogo podataka, na primer 5.000 tura, 10.000 korisnika i 200.000 kupovina.
2. Izmerim iste zahteve sa malo i sa mnogo podataka.
3. Za spore pogledam kako ih baza izvršava, da nađemo uzrok.

Kao granicu predlažem **ispod 200 ms je dobro, a preko 1 sekunde je problem**. To je moj predlog, možeš da je promeniš.

#### Tvoj izbor

- **Koje delove merimo?** Predlažem spisak tura, prolazak kroz turu, korpu i tablu, jer pokrivaju tačke 1–4.
- **Da li uključujemo i tačku 5?** Ja bih je izostavila ako hoćeš da ostanemo u okviru sat vremena.
- **Da li su ti količine podataka i granice u redu?**

Ako ti neka od ovih pet stvari nije jasna, pitaj pre nego što krenemo. I to se računa kao deo razgovora.

---

## Potez 2: merenje, problemi i predlozi

**Andrea:**

> Tura, tabla i kupovina

**Agent:**

**Ture i kupovina ostaju brze i sa mnogo podataka, a tabla ne.** Levak je najgori: ni posle 40 sekundi nije vratio odgovor.

Poredila sam malu bazu (24 ture, oko 500 kupovina) i veliku (oko 5.000 tura, 200.000 kupovina, 150.000 prolazaka).

| Zahtev | Malo podataka | Mnogo podataka |
|---|---|---|
| Spisak tura, prva strana | 8 ms | 19 ms |
| Spisak tura, poslednja strana | 7 ms | 55 ms |
| Stranica jedne ture | 9 ms | 10 ms |
| Aktivna tura | 8 ms | 41 ms |
| Provera pozicije | 14 ms | 49 ms |
| Korpa | nije mereno | oko 13 ms |
| Kupovina 1 / 20 tura | nije mereno | 42 / 93 ms |
| Tabla: prihod | 7 ms | **353 ms** |
| Tabla: prolasci | 6 ms | **254 ms** |
| Tabla: pretraga tura, 30 / 90 dana | 13 / 15 ms | **645 / 800 ms** |
| Tabla: levak, 30 dana | 32 ms | **preko 40 s, bez odgovora** |

#### Problemi i predlozi

Van baze znanja: indeksi i ponavljanje upita nisu obrađeni u lekcijama.

**1. Levak ne vraća odgovor (najteži problem)**
- **Uzrok:** za svaki par korisnik–tura baza ponovo pretražuje celu tabelu prolazaka. Za samo jedan dan to se ponovilo 687 puta i trajalo 23 s.
- **Drugi uzrok:** upit traži sve kombinacije kupaca i tura. Za 30 dana vrati 117.000 redova, a kupljenim parovima pripada oko 12.000.
- **Rešenje:** pročitati prolaske jednom, bez ponavljanja. Upit za 30 dana tada traje **oko 0,3 s**. Sam indeks nije dovoljan, jer i sa njim upit traje preko 20 s.

**2. Pokazatelji i pretraga na tabli čitaju cele tabele**
- **Uzrok:** filter pretvara svaki datum u dan pre poređenja, pa indeks po datumu ne pomaže.
- **Rešenje:** porediti sa početkom i krajem perioda i dodati indeks. Upit za kupovine po danu pao je sa **114 na 15 ms**. Za celu godinu i dalje traje oko 190 ms.
- Pretraga uz to pri svakom „Next“ ponovo računa sve ture.

**3. Prolasci tura nemaju indeks po korisniku**
- **Uzrok:** aktivna tura se traži kroz celu tabelu. Provera pozicije se šalje na 10 s za svakog korisnika na turi, pa se to stalno ponavlja.
- **Rešenje:** indeks po korisniku i turi. Aktivna tura pada sa **41 na 8 ms**, a provera pozicije sa **49 na 14 ms**.

**4. Kupovina šalje poseban upit za svaku turu**
- **Uzrok:** dostupnost se proverava turu po turu, pa 1 tura znači 10 upita, a 20 tura 29.
- **Rešenje:** jedan poziv za sve ture. To menja kontrakt modula Exploration, a dobitak je mali, pa ovo ne bih sada dirala.

#### Šta nije provereno
- Rešenja za 1 i 2 merila sam samo u bazi, ne kroz aplikaciju. Nisam proverila ni da novi upit za levak daje iste brojeve.
- Podaci su izmišljeni i ravnomerno raspoređeni, a rad više korisnika odjednom nisam merila.

#### Moj predlog
Uzmi **levak**: najteži je, deo je tvoje table i ima više mogućih rešenja, pa imaš o čemu da odlučuješ. Upit je u modulu Exploration, pa bi izmenu koda trebalo dogovoriti sa njima.

Kad izabereš, napiši i **kako bi ti to rešila**, makar okvirno. Tvoja ideja je važna za treći potez.

---

## Potez 3: izbor problema

**Andrea:**

> a ne znam koliko je zahtevno sad da razradjujemo levak

**Agent:**

Nije zahtevno: najteži deo, nalaženje uzroka, već je urađen. **Kod ne moraš da menjaš**, zadatak traži samo da razradiš rešenje kroz razgovor.

Ostaje ovo:

1. **Ti predložiš ideju**, makar okvirno.
2. **Prođemo kroz 2–3 mogućnosti** i njihove mane, pa ti izabereš. To su otprilike 3–4 tvoje poruke.
3. **Ja proverim izabrano rešenje** na probnoj bazi: da li daje iste brojeve kao sada i koliko je brzo. To je nekoliko minuta mog rada.
4. **Pošalješ prompt za čuvanje**, i to je kraj.

Levak je zgodan i za odbranu, jer se objašnjava jednostavno: *„Za svaki par korisnik–tura baza je ponovo čitala celu tabelu. Sad je pročita jednom.“*

Lakša varijanta je **indeks za prolaske tura** (problem 3). Tu je rešenje skoro gotovo, ali zato imaš manje o čemu da odlučuješ i pričaš. Ja bih ostala na levku.

Možemo odmah da počnemo, bez tehničkih izraza:

> Imaš spisak od 16.000 kupovina i veliku svesku sa 150.000 prolazaka. Za svaku kupovinu treba da nađeš kad je tura započeta i kad je završena. Sada se za svaki par lista cela sveska od početka. **Kako bi ti to uradila brže?**

Napiši prvo što ti padne na pamet, ne mora da bude tačno.

---

## Potez 4: ideja za rešenje levka

**Andrea:**

> ajde moze levak onda. pa ne bih definitivno listala celu svesku od pocetka za svaki par. svesku bih prosla samo jednom i napravila recnik (hash mapu) gde imamo parove korisnik tura. kljuc bi bio id ture i id korisnika, a vrednosti pocetak i zavrsetak ture. i onda za svaku kupovinu samo pogledam u recnik i nadjem ono sto mi treba

**Agent:**

Da, to je pravo rešenje. Umesto da se sveska lista za svaki par, prođe se jednom, a svako traženje u rečniku je skoro trenutno. Ključ si dobro izabrala: moraju **i korisnik i tura**, jer jedan korisnik kupuje više tura.

**Rečnik u kodu već postoji**, u modulu Exploration, sa istim tim ključem. Problem nastaje pre njega: baza za svaki par ponovo traži završeni prolazak, i taj deo traje predugo. Tvoja ideja zato znači: **baza samo jednom vrati prolaske, a rečnik popunimo mi u kodu.** Kontrakt između modula ostaje isti.

Ostale su dve stvari o kojima treba da odlučiš.

**1. Šta ako korisnik istu turu pređe više puta?**

Ključ je isti, a prolazaka ima više. Na primer:

| Prolazak | Početak | Kraj | Status |
|---|---|---|---|
| prvi | ponedeljak 10h | ponedeljak 11h | odustao |
| drugi | sreda 10h | sreda 12h | završio |
| treći | petak 10h | petak 13h | završio |

Levak iz ovoga računa:
- prosečno vreme od **kupovine do početka**
- prosečno vreme od **početka do završetka**

Koji početak i koji kraj bi upisala u rečnik? Da li je dovoljan jedan početak?

**2. Koje strane sveske čitamo?**

- **a) Sve prolaske:** najjednostavnije, ali sveska stalno raste.
- **b) Prolaske kupaca i tura iz tog perioda:** tako je sada, ali za 30 dana stigne 117.000 redova, a treba oko 12.000.
- **c) Samo prolaske kupljenih parova:** stigne najmanje redova, ali je upit složeniji. U bazi nije bio brži od b (0,4 prema 0,3 s).

Šta bi izabrala i zašto?

Jedna mana mog merenja: u probnim podacima niko nije prešao istu turu više puta. Dodaću i takve slučajeve pre provere, inače ne bismo primetile grešku baš u prvom pitanju.

---

## Potez 5: odluke i provera prototipom

**Andrea:**

> 1. pa uzeli bismo ovaj prvi pocetak jer nam treba vreme od kupovine do pocetka. i uzeli bismo pocetak prvog zavrsenog kao i njegov zavrsetak da bismo izracunali prosecno vreme od pocetka do zavrsetka
> 2. mislim da bih uzela b. kod a sveska stalno raste a kod c upit je slozeniji a ne ubrzava

**Agent:**

**Tvoje rešenje radi.** Levak za 30 dana sada stiže za oko 0,8 s, a ranije ni posle 40 s nije bilo odgovora. Napravila sam ga u odvojenoj kopiji, pa kod projekta nije menjan.

| Period | Sadašnji levak | Tvoje rešenje |
|---|---|---|
| 1 dan | oko 23 s (samo upit) | 0,3 s |
| 7 dana | nije mereno bez indeksa | 0,3 s |
| 30 dana | preko 40 s, bez odgovora | **0,8 s** |
| 90 dana | nije mereno | 1,0 s |
| 365 dana | nije mereno | 1,3–1,5 s |

#### Da li su brojevi tačni?

Da. Pre provere sam dodala ponovljene prolaske: trećina parova sad ima dva ili tri.

- Na maloj bazi stari i novi levak daju **iste brojeve** za svih pet perioda, a na velikoj za 1 dan.
- Za 30 i 365 dana stari ne stiže da odgovori, pa sam brojeve izračunala posebnim upitom. I oni se slažu.

#### Tvoje dve odluke

**1. Prvi početak + početak i kraj prvog završenog.** Tačno, i to je pravilo koje levak već ima. Jedan početak nije dovoljan: u primeru od malopre, od ponedeljka do srede bi ispalo dva dana, a tura je trajala dva sata. Jedan dodatak: ako je tura započeta na probi, pre kupovine, to vreme se ne računa u prosek do početka.

**2. Čitanje b.** Ranije sam c merila samo u bazi, pa sam ga sad proverila i kroz aplikaciju:

| Period | b (tvoj izbor) | c (samo kupljeni parovi) |
|---|---|---|
| 7 dana | **0,3 s** | 0,6 s |
| 30 dana | 0,8 s | **0,7 s** |
| 90 dana | **1,1 s** | 1,3 s |
| 365 dana | **1,5 s** | 4,1 s |

Tvoj izbor je brži skoro svuda, a i jednostavniji je. Indeks ovde skoro ništa ne menja, osim za jedan dan.

#### Mana rešenja

Rešenje više ne staje, ali **i dalje raste sa podacima**: što je duži period, više redova stiže u aplikaciju. Za 90 dana je već na granici od 1 sekunde koju smo postavile.

- **Dovoljno je:** tablu otvara samo administrator, i to retko, pa sekunda ne smeta mnogo. Rešenje ostaje jednostavno.
- **Hoću brže:** na primer, zapamtimo rezultat na nekoliko minuta. Tada je svako sledeće otvaranje brzo, ali brojevi mogu malo da kasne.

Ja bih stala na prvom. Napiši šta misliš **i zašto**, jer je to dobar završetak analize i verovatno pitanje na odbrani.

---

## Potez 6: zaključak

**Andrea:**

> dovoljno je, stajem na prvom. tablu otvara samo admin i to retko, a podrazumevanih 30 dana stize ispod sekunde. kes bi doneo brojeve koji kasne i brigu kad ga brisati, a admin ionako cesto menja period pa bi kes slabo pomogao. ako baza jednom toliko naraste da i 30 dana postane sporo, onda merimo i dodajemo kes.

**Agent:**

Slažem se, odluka ti je dobro obrazložena. Proverila sam i u kodu: tabla se zaista otvara na 30 dana, a to stiže za oko 0,8 s. Najjači deo je što znaš **kada bi promenila odluku**: kad merenje pokaže da je i 30 dana sporo.

#### Za odbranu, oko tri minuta

**1. Koja analiza**
Performanse servera: da li tura, kupovina i tabla ostaju brze kad podataka bude mnogo. Isti zahtevi su mereni na maloj bazi i na bazi sa 5.000 tura i 200.000 kupovina. Ture i kupovina su ostale brze, a tabla nije.

**2. Koji problem**
Levak za 30 dana nije vratio odgovor ni posle 40 s. Za svaki par korisnik–tura baza je ponovo čitala celu tabelu prolazaka.

**3. Koje rešenje**
Prolasci se pročitaju jednom, pa se grupišu u rečnik po korisniku i turi. Čuva se prvi početak, kao i početak i kraj prvog završenog prolaska. Rezultat je 0,8 s i isti brojevi.

**4. Šta je odbačeno i zašto**

| Mogućnost | Zašto ne |
|---|---|
| Samo indeks | upit za 30 dana i dalje traje preko 20 s |
| Samo kupljeni parovi | složeniji upit, a za godinu dana 4,1 s umesto 1,5 s |
| Keš | brojevi kasne, treba ga brisati, a period se često menja |

**Moguća pitanja:**
- *Zašto rečnik pomaže?* Traženje po ključu je skoro trenutno, pa nema ponovnog čitanja cele tabele.
- *Koja je mana?* Vreme i dalje raste sa dužinom perioda, pa godina dana traje oko 1,5 s.
- *Da li je u aplikaciji?* Nije, to je prototip. Izmena pripada modulu Exploration, pa se dogovara sa njihovim timom.

---

## Prateći sadržaj

Sve je u folderu [skripte](skripte/). Merenja su rađena na probnim bazama, nikad na razvojnoj.

| Datoteka | Čemu služi |
|---|---|
| `ispitanik.sql` | korisnik čiji se zahtevi mere |
| `mnogo-podataka.sql` | 5.000 tura, 200.000 kupovina i 150.000 prolazaka |
| `aktivan-na-kraj.sql` | aktivni prolazak je među najnovijim redovima, kao u stvarnosti |
| `ponovljeni-prolasci.sql` | ista tura pređena više puta |
| `merenje.py` | vreme i broj upita za svaki zahtev, malo i mnogo podataka |
| `kupovina.py` | korpa i kupovina sa 1, 5 i 20 tura |
| `resenja-levka.sql`, `datumi.sql` | poređenje rešenja u bazi |
| `prototip-levka.patch` | izmena koda za izabrano rešenje |
| `varijanta-c.patch` | izmena koda za odbačenu varijantu c, samo kupljeni parovi |
| `poredjenje.py`, `tacni-brojevi.sql` | da li prototip daje iste brojeve i koliko je brz |
| `b-ili-c.py` | sve kombinacije naspram samo kupljenih parova |

Baze `explorer-perf-malo` i `explorer-perf-mnogo` prave se od baze sa početnim podacima (`backend/seed/analytics.sql`).
Serveri rade na portovima: 5001 mala i 5002 velika baza, 5003 velika baza sa zapisom upita u `skripte/upiti.log`,
5011 i 5012 prototip, 5022 varijanta c. Za poređenje sa sadašnjim levkom na velikoj bazi privremeno je dodat indeks
po korisniku i turi, jer bez njega sadašnji levak ne stiže da odgovori.
