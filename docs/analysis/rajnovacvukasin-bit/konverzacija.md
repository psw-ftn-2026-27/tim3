# Analiza upotrebljivosti: takmičenje kluba – konverzacija

Razgovor sa agentom Claude Code od 31. decembra 2026. Poruke su prenete u celosti, bez poziva alata i njihovih ispisa. Linkovi ka lokalnim datotekama zamenjeni su putanjama u repozitorijumu, prema stanju grane `games/klub-na-takmicenju`, a nivoi naslova u odgovorima spušteni su radi preglednosti.

- [Zapis nalaza](zapis-nalaza.md): dogovoreni zaključci. **Merodavan je on**, jer su neke ranije ocene u razgovoru ispravljene ili povučene.
- [Skripte](skripte/README.md): priprema podataka i simulacija ostalih igrača.
- [Prototip za prvu stavku](prototip-lobi-tim-kluba.patch): napravljen usput, pa povučen iz koda.
- [Snimci ekrana](ekrani/).


## 1. Korisnik

> Želim da sprovedemo analizu upotrebljivosti korisničkog interfejsa u ovom rešenju.
>
> Pre analize mi treba tvoja pomoć da razumem šta se konkretno treba uzeti u obzir da se ova analiza dobro sprovede. Brine me da ako ostanemo na visokom nivou (npr. analiziraj kvalitet), tvoja pažnja će povući u pravcu koji nije najbolji.
> Objasni šta sve konkretno ima smisla analizirati da se ostvari viši cilj. Daj mi dovoljno informacije da razumem bez da me preopteretiš sa tekstom.

### Agent

Pogledaću prvo šta aplikacija stvarno sadrži, da kriterijumi budu vezani za nju, a ne generički.

Van baze znanja: lekcije ne pokrivaju upotrebljivost, pa se oslanjam na opštu praksu i na pregled ruta i konvencija frontenda. Aplikaciju još nisam pokretao.

#### Polazna ideja

Upotrebljivost znači da **određeni korisnik može da ostvari određeni cilj**, bez zastoja i pogrešnih koraka. Zato analiziramo **tok** (na primer „turista kupuje i započinje turu“), a ne ekran po ekran.

Aplikacija ima oko 100 ruta. Uz nalog „analiziraj kvalitet“ verovatno bih nabrajao sitnice sa pojedinačnih ekrana, a promašio mesta gde korisnik zaista zapne.

#### Šta proveravati, po prioritetu

| | Pitanje | Primer u ovoj aplikaciji |
|---|---|---|
| 1 | **Može li da završi zadatak?** Ima li ćorsokaka i suvišnih koraka? | Posle kupovine, da li je jasno gde je tura i kako se započinje? |
| 2 | **Zna li gde je i šta je sledeće?** | Da li turista razlikuje kviz, izazov, tematski izazov i takmičenje? |
| 3 | **Vidi li šta se desilo?** | Da li je posle „Dodaj u korpu“ ili slanja poziva jasno da je uspelo? |
| 4 | **Može li da izbegne grešku i da se oporavi?** | Da li poruka kaže šta da ispravi? Šta biva sa unosom i pri brisanju? |
| 5 | **Radi li isto svuda isto?** | Četiri tima prave module, pa se nazivi, dugmad i raspored lako raziđu. |
| 6 | **Može li da koristi ekran u stvarnim uslovima?** | Tura se izvodi napolju, na telefonu. Važni su i tastatura, kontrast i veličina dugmadi. |

Prva četiri pitanja se proveravaju prolaskom kroz tok, peto poređenjem modula, a šesto delom merenjem.

#### Kako da nalazi budu upotrebljivi

- **Dokaz:** svaki nalaz navodi ekran, korak, šta se desilo i zašto to smeta korisniku. „Moglo bi biti preglednije“ nije nalaz.
- **Ozbiljnost:** *blokira* zadatak, *usporava* ga ili je *kozmetika*. Tako jedna blokada ne nestane među dvadeset sitnica.
- **Stvarna upotreba:** prolazim kroz pokrenutu aplikaciju, sa realnim podacima, ali i sa praznim listama i greškama. Sam kod ne pokazuje gde se korisnik zbuni.

**Van opsega** ostaju kvalitet koda, performanse, nove funkcionalnosti i lični ukus o izgledu.

#### Ograničenje

Mogu da nađem prepreke, nedoslednosti i nejasne poruke, ali ne mogu pouzdano da predvidim šta će zbuniti stvarnog korisnika. Moje nalaze tretirajte kao pretpostavke. Najvažnije proverite tako što 3–5 ljudi koji ne poznaju aplikaciju dobiju zadatak, a vi ih posmatrate bez pomaganja.

#### Šta treba da odlučite

Potrebni su **uloga, cilj i uređaj**. Predlažem da počnemo od jednog toka: *turista na telefonu pronalazi turu, kupuje je i izvodi*. On prolazi kroz Exploration i Payment, pa otkriva i probleme na prelazu između modula. Kad vidimo da su nalazi korisni, isti postupak primenjujemo na ostale tokove.

## 2. Korisnik

> Takmičenje kluba
> Od izbora kluba, preko okupljanja, do trke; ostatak modula Games ne diram

### Agent

Krećem od toka kluba: prvo kod i uslovi za pokretanje, zatim prolazak kroz živu aplikaciju.

Testiraću na zasebnoj, privremenoj bazi, da ne diram vašu razvojnu bazu `explorer`.

Serveri se još podižu; proveravam njihov ispis.

Prijavljujem se kao „ana“, članica dva kluba, na širini telefona.

Nalazi se već ukazuju. Otvaram lobi, pokušavam da uđem bez pozicije, pa prijavljujem klub.

Važno: istaknuto dugme „Join“ na vrhu ubacuje člana kluba u lobi, ali **ne** u tim kluba. Proveravam šta mu se desi na startu.

Potvrđeno: Bojana, člana Anog kluba, sistem je smestio u protivnički tim. Nastavljam ka trci.

Povratak radi; prividni zastoj je bio posledica skrivenog pregledača, pa ga ne računam kao nalaz. Još potvrđujem pomeraj stranice pravim klikom.

Drugi put se stranica otvorila na vrhu, pa taj nalaz slabim na „povremeno“. Čistim za sobom: test sesiju, servere i privremenu bazu.

Tok može da se završi, ali **član kluba lako završi u protivničkom timu, a izbor kluba nema nikakav efekat**. Prošao sam put od izbora kluba do rezultata trke na širini telefona (390 px). Ostale igrače sam simulirao direktnim pozivima ka serveru.

#### Blokira cilj

**1. Član kluba može da igra za protivnika.**
- Kad je klub registrovan, lobi ima dva ista dugmeta „Join“. Gornje, odmah vidljivo, uvodi igrača samo u lobi. Pravo je na kartici tima, skoro dva ekrana niže.
- Bojan je ušao na prvi način. Na startu ga je sistem rasporedio u tim „Protivnici“, pa je njegov klub pobedio, a on je ostao bez poena.
- *Predlog:* kad je klub igrača registrovan, glavno dugme treba da bude „Join your club's team“.

**2. Izbor kluba ne utiče ni na šta.**
- Ana bira klub i zaključava izbor na 30 dana, a lobi je ponovo pita „Choose a club“ i nudi i drugi klub.
- Izbor se u kodu ne koristi van sopstvene stranice, a ona ne objašnjava čemu služi.
- *Predlog:* dogovorite pravilo, pa neka lobi unapred ponudi izabrani klub.

**3. Ispravna pozicija se odbija bez jasnog razloga.**
- Na stranici trke mapa pokazuje Anu na pravom mestu, ali „Solve“ vraća „Please update your location“. Mora ponovo da dodirne isto mesto, dok vreme trke teče.
- Server prihvata samo poziciju mlađu od 30 sekundi, a stranica obnavlja samo onu koja je postavljena na njoj.
- *Predlog:* poruka treba da kaže da je pozicija zastarela i da ponudi potvrdu jednim dodirom.

#### Usporava

| # | Problem | Šta se vidi |
|---|---|---|
| 4 | Takmičenja su duboko zakopana | Prva kartica je na oko 1720 px, dva ekrana niže, ispod dve prazne kartice i mape. „Back to Games“ vraća na kvizove. |
| 5 | Krug od 50 m nije nacrtan | Na mapi je širok oko 30 px, pa je lako promašiti. Poruka „too far“ ne kaže koliko. Komponenta mape već ume da crta krug. |
| 6 | Uslovi za start se saznaju tek iz greške | Potrebna su 2 tima i najmanji broj članova, što lobi ne prikazuje. |
| 7 | „Invite club“ zatvara mogućnost registracije | Posle poziva klub više ne može da se registruje kao tim, a upozorenja nema. |
| 8 | „Leave“ poslednjeg igrača zatvara lobi | Dešava se bez upozorenja, iako je klub već pozvan. |
| 9 | Izazov ne pokazuje gde treba stajati | Piše „stay in the gathering circle“, ali na mapi nema ni kruga ni mesta okupljanja. |

#### Kozmetika i pristupačnost

- Ime kluba se u timu seče na 20 znakova: „Planinarsko drustvo“ umesto punog imena.
- Tabela rezultata je na telefonu odsečena desno.
- Posle pobede zaglavlje još pokazuje 0 XP dok se ne promeni stranica.
- Pozicija se postavlja samo dodirom ili mišem, ne i tastaturom.

#### Šta radi dobro

Poruke o stanju lobija, odbrojavanje, potvrda pri napuštanju trke i prikaz rezultata su jasni.

#### Koliko je ovo pouzdano

- Nalaze 1–8 sam potvrdio u pokrenutoj aplikaciji, pri čemu 7 i 8 preko servera, a ne klikom. Nalaz 9 potvrđuje i šablon.
- Lobi se jednom otvorio skrolovan pri dnu, a drugi put normalno, pa to ne računam kao nalaz.
- Nisam proverio prekid veze, čitač ekrana, kontrast ni širinu računara.
- Test je tekao na privremenoj bazi, koju sam obrisao. U ugrađenom pregledaču ćete možda morati ponovo da se prijavite na `localhost:4200`.

Predlažem da prvo rešite nalaz 1, jer kvari ishod trke. Najmanja izmena je u `frontend/src/app/modules/games/competition-lobby-gathering/competition-lobby/competition-lobby.html:101`, bez promene ugovora između modula.

## 3. Korisnik

> Hajde da se usredsredimo na prvu stakvu. Objasni mi detaljnije šta je tu problem i predloži kako bi rešenje izgledalo.

### Agent

#### U čemu je problem

Bojan dobija obaveštenje da je njegov klub registrovan kao tim i da treba da dođe i **„join it“**, dakle da uđe u tim. Otvara lobi i vidi ovo:

```
Waiting for players
Hosted by ana
[ Join ]            ← ulazi u lobi, BEZ tima

Your club
Planinarsko drustvo is registered as a team...

      (mapa, skoro ceo ekran)

Teams (1 / 4)
Planinarsko drustvo
[ Join ]            ← ulazi u lobi I u tim kluba
```

Dugmad izgledaju isto, a rade različite stvari. Bojan prirodno pritiska prvo. Zatim se dešava sledeće:

1. Bojan je u lobiju, ali nema tim. To piše tek u kartici „Without a team“, pri dnu stranice.
2. Ana pritiska „Start“. Server igrače bez tima raspoređuje u najmanji tim, ali **namerno preskače timove klubova**, jer u njih ulaze samo članovi.
3. Za Bojana tako ostaje samo tuđi tim. Ako takvog tima sa slobodnim mestom nema, ne igra uopšte.
4. Ima 30 sekundi odbrojavanja da to primeti i pređe u svoj tim. Posle toga izmena nije moguća.

Pravilo na serveru je samo po sebi razumno. Problem je što server ne proverava da li je igrač bez tima član registrovanog kluba, a ekran ga ne upozorava.

#### Predlog: ekran vodi ka timu kluba

**Pre ulaska**, ako je klub igrača registrovan i tim ima mesta:

```
Your club has a team here.
[ Join Planinarsko drustvo ]   Join without my club
```

Glavno dugme u jednom koraku uvodi u lobi i u tim, a taj poziv ka serveru već postoji. Druga opcija ostaje, ali kao svestan izbor.

**Ako je već u lobiju bez tima**, na istom mestu stoji:

```
You are not in your club's team. When the game starts,
you may be placed in another team.
[ Join Planinarsko drustvo ]
```

Ovo pokriva i igrača koji je ušao pre nego što je klub registrovan.

**Ostali slučajevi:**
- Ako je igrač u više registrovanih klubova, dobija po jedno dugme za svaki.
- Ako je tim kluba pun, to piše i ostaje obično „Join“.
- Ako nijedan njegov klub nije registrovan, sve ostaje kao sada.
- Greška, na primer „You are too far“, mora da se pojavi uz gornje dugme. Sada bi se prikazala na kartici tima, van vidljivog dela ekrana.

Menjali bi se samo `frontend/src/app/modules/games/competition-lobby-gathering/competition-lobby/competition-lobby.html:101` i `frontend/src/app/modules/games/competition-lobby-gathering/competition-lobby/competition-lobby.ts:324`, uz testove.

#### Da li menjati i server?

Server bi na startu mogao prvo da smesti člana u tim njegovog kluba, pa tek onda ostale. To štiti i igrača koji ne pročita upozorenje, ali:
- menja poslovno pravilo u `backend/Modules/Games/Games.Domain/Lobbies/Lobby.cs`;
- lobi bi pri startu i ulasku morao da dobije članove klubova iz modula Social. Potreban kontrakt već postoji.
- traži odluku šta biva sa igračem koji je namerno izabrao „Join without my club“.

**Preporučujem da počnemo samo od ekrana.** To uklanja uzrok zabune uz malu izmenu i ne dira pravilo igre. Server ima smisla menjati ako tim odluči da član registrovanog kluba *nikada* ne sme automatski da završi kod protivnika.

## 4. Korisnik

> Samo ekran lobija
> Menjam dugmad i upozorenje u lobiju; pravilo raspoređivanja ostaje isto

### Agent

Dve stvari iz konvencija menjaju plan: frontend testovi se ne pišu bez izričitog naloga, a pravila rasporeda traže da se ništa ne nudi dvaput. Proveravam tačan tekst tog pravila.

Prettier prijavljuje i netaknute datoteke, zbog CRLF završetaka redova, pa proveravam uz to podešavanje. Istovremeno pokrećem lint, build i ponovo privremeno okruženje.

Lint i build prolaze (upozorenja o veličini i Leaflet-u se odnose na delove koje nisam menjao). Sređujem formatiranje i pripremam isti scenario kao kod Bojana.

Prolazim kao Bojan: ulazak bez pozicije (greška), pa bez kluba, upozorenje, i na kraju prelazak u tim kluba.

Sada odbrojavanje, pun tim i ulazak spolja jednim klikom.

Sva stanja rade. Jedna sitnica: skraćeno ime ostavlja razmak ispred zareza, pa menjam redosled u rečenici i čistim okruženje.

Lobi sada člana registrovanog kluba vodi u tim njegovog kluba. Prošao sam isti scenario kao Bojan: glavno dugme ga jednim klikom uvodi i u lobi i u tim. Ništa nije komitovano.

#### Šta igrač sada vidi na vrhu lobija

| Situacija | Prikaz |
|---|---|
| Klub je registrovan, igrač još nije ušao | Istaknuto „Join Planinarsko drustvo“, pored toga „Join without my club“ i objašnjenje šta to znači |
| Ušao je bez tima | „You are not in the team of your club…“ i dugme za ulazak u tim |
| Odbrojavanje traje, a nema tim | Upozorenje da ne igra ako ne uđe u neki tim |
| Član je dva registrovana kluba | Po jedno dugme za svaki klub |
| Tim kluba je pun | Poruka da je pun i obično „Join“ |
| Nijedan njegov klub nije registrovan | Isto kao ranije |

Izmenio sam još tri stvari:
- **Greška stoji uz dugme.** Na primer, „Set your position on the map first“ se sada vidi odmah ispod dugmeta, a ne dole na kartici tima.
- **Nema duplog dugmeta.** Dok vrh stranice nudi tim kluba, kartica tog tima ne prikazuje svoje „Join“.
- **„Join“ čeka učitavanje klubova.** Tako niko ne može prebrzo da uđe bez kluba.

#### Provera

- Sve situacije iz tabele osim poslednje proverio sam u pregledaču, na privremenoj bazi koju sam obrisao.
- Lint i build prolaze. Posle builda sam promenio samo redosled reči u poruci o punom timu i ponovo proverio šablone.
- Automatske testove nisam pisao, jer `frontend/AGENTS.md` to traži samo uz izričit nalog.

#### Šta i dalje može da se desi

Ko svesno izabere „Join without my club“ i dalje može da bude raspoređen kod protivnika, jer je pravilo na serveru ostalo isto. Kad ga server jednom rasporedi u drugi tim, upozorenje na vrhu nestaje. U svoj tim tada može da pređe samo preko kartice, dok traje odbrojavanje.

Glavna izmena je u `frontend/src/app/modules/games/competition-lobby-gathering/competition-lobby/competition-lobby.ts:108` i `frontend/src/app/modules/games/competition-lobby-gathering/competition-lobby/competition-lobby.html:95`. Kartica tima je samo malo pojednostavljena.

## 5. Korisnik

> Koliko sam shvatio ovo je trebalo samo biti analiza, a ne da još uvek menjam kod.

### Agent

Razumem, trebalo je da ostanemo na analizi. Proveravam da li su u tim datotekama samo moje izmene, pa ih vraćam uz sačuvanu kopiju.

Sve četiri izmene su isključivo moje.

U pravu ste, cilj je bila analiza. Izbor „Samo ekran lobija“ protumačio sam kao nalog da menjam kod, a trebalo je prvo da to proverim s vama.

**Vratio sam kod.** Sve četiri datoteke su na stanju poslednjeg komita i nema nekomitovanih izmena. Pre vraćanja sam proverio da su u njima bile samo moje izmene.

**Rešenje nije izgubljeno.** Sačuvao sam ga u [lobi-tim-kluba.patch](prototip-lobi-tim-kluba.patch), u folderu koji git ne prati. Ako vam ne treba, slobodno ga obrišite. Ako tim kasnije odluči da ga primeni, dovoljna je ova komanda iz korena projekta:

```powershell
git apply .workspace/lobi-tim-kluba.patch
```

**Nalaz i dalje važi:** pošto je kod vraćen, član registrovanog kluba opet može da završi u protivničkom timu. Isprobavanje je potvrdilo i da se to može rešiti samo na ekranu lobija, bez izmene servera.

Od sada u ovoj analizi ne menjam kod osim ako to izričito zatražite.

## 6. Korisnik

> Radićemo ovu analizu u tri poteza - za tri stavke, pa ćemo onda videti zapisivanje

### Agent

Razumem: tri blokirajuće stavke, jedna po jedna, bez izmena koda. Prvu smo prošli, pa prelazim na drugu, izbor kluba. Proveravam šta kod i istorija kažu o njegovoj nameni.

Naziv specifikacije „izbor kluba za **osvajanje**“ menja sliku: izbor možda uopšte nije namenjen takmičenjima. Proveravam u specifikacijama.

#### Stavka 2: izbor kluba koji ne radi ono što korisnik očekuje

**Ispravljam svoj raniji nalaz.** Rekao sam da izbor kluba „ne utiče ni na šta“ i predložio da ga lobi koristi. Istorija koda pokazuje da izbor i nije pravljen za takmičenja.

##### Šta se zapravo dešava

Imamo dve funkcije koje se na ekranu isto zovu „Your club“:

| | Stranica „Your club“ | Sekcija „Your club“ u lobiju |
|---|---|---|
| Namena | klub za koji igrač **osvaja** | klub koji okupljaš za **ovo** takmičenje |
| Trajanje | zaključano 30 dana | važi za jedan lobi |
| Broj klubova | jedan | svaki čiji si član |
| Stanje | izbor radi, a osvajanje je još u izradi | radi |

Izbor je uveden po specifikaciji „izbor kluba za osvajanje“. Nastavak je na neobjedinjenoj grani `games/izazovi-za-osvajanje`, ali ni tamo se izbor još ne koristi. Specifikacija takmičenja predviđa da član više klubova bira klub u samom lobiju, pa ponovno pitanje nije greška u kodu.

##### Zašto je to ipak problem za korisnika

1. **Obećanje je pogrešno.** Piše „You play for Planinarsko drustvo“. Ana s razlogom očekuje da to važi i u takmičenju, gde se takođe igra za klub.
2. **Cena je velika, a objašnjenja nema.** Izbor se zaključava na 30 dana, a stranica ne kaže čemu služi.
3. **Posledica je nevidljiva.** Posle potvrde se ništa ne menja, pa Ana ne zna da li je nešto propustila.
4. **Lobi izgleda kao da je zaboravio izbor.** To podriva poverenje i u ostatak toka.

**Nova ocena:** ne blokira takmičenje, već zbunjuje. Ipak je ozbiljno, jer korisnik donosi odluku od 30 dana bez potrebnih informacija.

##### Moguća rešenja

- **A. Objasniti i preimenovati (preporuka).** Stranica bi se zvala, na primer, „Your conquest club“, uz rečenicu da izbor ne utiče na takmičenja. Sekcija u lobiju bi bila „Gather your club“. Izmena je mala, a pravila ostaju ista.
- **B. Sakriti ulaz dok osvajanje ne proradi.** Najpoštenije je dok izbor nema efekta, ali link kasnije treba vratiti. Može i zajedno sa A.
- **C. Povezati sa lobijem.** Izabrani klub bi bio unapred ponuđen. To je zgodno, ali učvršćuje utisak da je reč o istoj stvari i menja dogovoreni dizajn.

Pre odluke proverite sa Markom Zecom, koji je autor izbora kluba i osvajanja, da li izbor treba da važi samo za osvajanje. To zaključujem iz naziva specifikacije i grane, jer samu specifikaciju nemam.

##### Dopuna prve stavke

Ista specifikacija kaže da član ulazi preko „Join“ **na kartici tima**. Znači da je put bio dobro zamišljen, ali ekran jače ističe drugo dugme.

Kad izaberete pravac, prelazim na treću stavku: poziciju koja je na mapi tačna, a server je odbija.

## 7. Korisnik

> Objasni i preimenuj
> Beležim taj predlog i prelazim na treću stavku; kod ne diram

### Agent

Zabeleženo za drugu stavku: **objasniti i preimenovati**. Za treću proveravam pravilo o svežini pozicije i šta o njemu kažu specifikacije.

#### Stavka 3: server odbija poziciju koja je na mapi tačna

**Dopunjujem raniji nalaz.** Ovo nije slučajnost: u timskoj trci se dešava **svakom igraču koji pritisne „Solve“ a da pre toga nije dodirnuo mapu**.

##### Zašto se to dešava

Server prihvata poziciju samo ako je postavljena u poslednjih 30 sekundi. A odbrojavanje pred trku traje isto toliko:

1. Ana postavi poziciju u lobiju i uđe.
2. Posle ulaska više ne može da je menja, jer mapa u lobiju tada služi samo za prikaz.
3. Odbrojavanje traje 30 sekundi, pa je pozicija zastarela čim trka počne.
4. Na stranici trke vidi zeleni kvadrat na pravom mestu i pritisne „Solve“.
5. Dobija „Please update your location“, iako se nije pomerila.

Izlaz je da ponovo dodirne isto mesto. Pritom se na mapi gotovo ništa ne promeni, pa ne vidi šta je time popravila.

##### Zašto je to problem za korisnika

- **Mapa i server govore suprotno.** Mapa pokazuje da je Ana na mestu, a ne pokazuje da je pozicija stara.
- **Poruka navodi na pogrešan zaključak.** Zvuči kao „nisi na dobrom mestu“, a znači „potvrdi da si još tu“.
- **Dešava se u najgorem trenutku**, kad vreme već teče. Tekst iznad mape kaže da se prvo postavi pozicija, ali kvadrat je već tu, pa korak deluje završeno.

**Ocena:** ozbiljno usporava, ali ne blokira, jer ponovni dodir rešava problem.

##### Pravilo je već delimično zaobiđeno

Kad igrač jednom dodirne mapu na stranici trke, stranica tu poziciju ponovo šalje pre svakog izazova, koliko god vremena da je prošlo. Zato pravilo od 30 sekundi ne dokazuje da je igrač još tu. Pogađa samo onoga ko na toj stranici još nije dodirnuo mapu.

##### Moguća rešenja

- **A. Potvrda jednim dodirom (preporuka).** Ako pozicija nije potvrđena na stranici trke, uz izazov stoji: „Are you still here?“ i dugme „Yes, start“. Igrač svesno potvrđuje, bez gađanja tačke na mapi. Server ostaje isti.
- **B. Automatsko slanje.** Stranica sama pošalje poslednju sačuvanu poziciju. Najbrže je za igrača, ali pravilo o svežini tada praktično ne važi.
- **C. Samo bolja poruka.** Na primer: „Your position is older than 30 seconds. Tap the map to confirm it.“ To je najmanja izmena, ali zastoj ostaje.

Tekst poruke iz C vredi popraviti i uz A, jer se isto odbijanje javlja u lobiju, kvizovima i društvenim izazovima.

##### Pregled sve tri stavke

| Stavka | Ocena | Predlog |
|---|---|---|
| 1. Pogrešan tim | blokira cilj | ekran vodi u tim kluba |
| 2. Izbor kluba | ozbiljno zbunjuje | objasniti i preimenovati |
| 3. Odbijena pozicija | ozbiljno usporava | potvrda jednim dodirom, ako se složite |

Zajednički uzrok je isti: **sistem zna nešto važno što ekran ne kaže**, bilo da je to tim u koji ulaziš, svrha izbora ili starost pozicije. To može da bude i glavna poruka zapisa.

## 8. Korisnik

> Ova stavka nema previše smisla, s obzirom da će u stvarnom korišćenju aplikacije biti korišćen GPS

### Agent

Slažem se, povlačim je. Analizirao sam simulator pozicije kao da je konačan način rada. GPS će sam slati svežu poziciju, pa igrač neće morati ništa da potvrđuje. I specifikacija lokacijskih izazova kaže da se pozicija postavlja klikom na mapu samo „dok izvor pozicije nije telefon“.

#### Šta to menja u ostalim nalazima

| Nalaz | Sa GPS-om |
|---|---|
| Teško je pogoditi krug od 50 m na mapi | otpada, jer se pozicija više ne bira dodirom |
| Pozicija se ne može postaviti tastaturom | otpada iz istog razloga |
| Krug okupljanja nije nacrtan (lobi i izazov) | **ostaje**, čak je važniji: igrač koji hoda mora da vidi kuda ide |
| Pogrešan tim i izbor kluba | ostaju, ne zavise od pozicije |

GPS će doneti svoja pitanja, kao što su odbijena dozvola i nepreciznost signala u odnosu na 50 m. To sada ne možemo da ispitamo, pa bih u zapisu samo naveo da nije obuhvaćeno.

#### Predlog za treće mesto

Preporučujem **„Invite club“ koji zatvara prijavu tima**. Ne zavisi od GPS-a i pripada samoj srži toka kluba:

- Član vidi dva dugmeta jedno pored drugog: „Register club as team“ i „Invite club“. Razlika nije objašnjena.
- Ako izabere „Invite club“, klub u tom lobiju više ne može da se prijavi kao tim. Upozorenja nema, a nema ni opoziva.
- Posledica pada na ceo klub, a odluku može da donese bilo koji član.

Druga mogućnost su **takmičenja zakopana na telefonu**: prva kartica je oko dva ekrana ispod vrha stranice. Taj problem pogađa više ljudi, ali je blaži, jer korisnik na kraju ipak stigne do cilja.

## 9. Korisnik

> Poziv i prijava kluba
> Razrađujem zašto „Invite club“ trajno zatvara prijavu tima; samo analiza

### Agent

#### Stavka 3: „Invite club“ zatvara prijavu tima

##### Šta korisnik vidi

U timskom takmičenju, u sekciji „Your club“:

> Gather Planinarsko drustvo for this competition. The other members get a notification.
> **[ Register club as team ]** [ Invite club ]

Tekst opisuje samo ono što je zajedničko: obaveštenje. Razliku ne pominje:

| | Register club as team | Invite club |
|---|---|---|
| Nastaje tim kluba | da | ne |
| Članovi igraju zajedno | da, u tim ulaze samo članovi | samo ako se sami dogovore |
| Zatvara onu drugu opciju | da, ali gubitak je mali jer su članovi već obavešteni | **da, i klub ostaje bez svog tima** |

##### Kako nastaje problem

1. Bojan želi da okupi klub i pritisne „Invite club“, jer zvuči kao prirodan prvi korak: prvo pozovem ljude, pa se prijavimo.
2. Oba dugmeta nestaju. Umesto njih piše da je klub pozvan.
3. Ana kasnije želi da prijavi klub kao tim, ali dugmeta više nema. Ne piše ni zašto, ni ko je to odlučio.

Server odbija i direktan pokušaj: „This club is already registered or invited to this lobby.“ Poziv ne može da se povuče.

##### Zašto je to ozbiljno

- **Lakši izbor ima trajnu posledicu**, a ekran to ne kaže.
- **Jedan član odlučuje za ceo klub**, i to sa bilo kog mesta.
- **Zaobilazni put je slabiji.** Neko od članova može da napravi običan tim, ali u njega može da uđe bilo ko, a sistem u njega raspoređuje i strance.

**Ocena:** blokira cilj „igramo kao klub“ u tom lobiju, ali samo ako se prvo izabere poziv.

##### Da li je to namerno?

Specifikacija kaže da su to **dve odvojene radnje** i da klub ima **najviše jedan tim** u lobiju. Nigde ne kaže da poziv isključuje prijavu, a pominje samo grešku „klub je već prijavljen ili pozvan“. Testovi proveravaju dvostruku prijavu, ali ne i prijavu posle poziva. Zato ovo više liči na nenameran propust nego na odluku.

##### Moguća rešenja

- **A. Dozvoliti prijavu posle poziva (preporuka).** Posle poziva ostaje dugme „Register club as team“. Pravilo o jednom timu i dalje važi. Članovi bi dobili i drugo obaveštenje, što je opravdano jer sada imaju svoj tim. Traži malu izmenu pravila u lobiju i jedan nov test. Uz to treba objasniti dugmad, na primer: „Your members play together in one team“ i „Your members join any team“.
- **B. Samo objasniti.** Ista objašnjenja, uz upozorenje da posle poziva prijava nije moguća. Pravilo ostaje isto, ali greška i dalje ne može da se ispravi.
- **C. Povlačenje poziva.** Najfleksibilnije, ali najskuplje: nova komanda i pitanje šta sa već poslatim obaveštenjima.

##### Završni pregled

| Stavka | Ocena | Predlog |
|---|---|---|
| 1. Pogrešan tim | blokira cilj | ekran vodi u tim kluba |
| 2. Izbor kluba | ozbiljno zbunjuje | objasniti i preimenovati |
| 3. Poziv zatvara prijavu | blokira cilj, uslovno | dozvoliti prijavu posle poziva, ako se složite |

Sve tri stavke dele isti obrazac: **slične opcije imaju bitno različite posledice, a ekran ih ne objašnjava pre klika.** Predlažem da to bude glavni zaključak zapisa.

## 10. Korisnik

> Samo objasni
> Beležim jasnije tekstove i upozorenje, pravilo ostaje; pa predlog zapisa

### Agent

Zabeleženo za treću stavku: **samo objasniti, pravilo ostaje**. Ovo je nacrt celog zapisa:

---

### Upotrebljivost: takmičenje kluba

**Obuhvat:** od izbora kluba, preko okupljanja u lobiju, do rezultata trke, na širini telefona (390 px). Jedna osoba je vođena kroz ekran, a ostali igrači su simulirani.

**Glavni zaključak:** slične opcije imaju bitno različite posledice, a ekran ih ne objašnjava pre klika.

##### 1. Član kluba može da završi u protivničkom timu
- **Ozbiljnost:** blokira cilj
- **Gde:** stranica lobija, glavno dugme „Join“
- **Šta se dešava:** dugme uvodi u lobi, ali ne i u tim kluba. Na startu sistem igrača bez tima raspoređuje u neki drugi tim.
- **Dokaz:** u probi je član kluba tako raspoređen kod protivnika. Njegov klub je pobedio, a on nije dobio poene.
- **Predlog:** kad je klub registrovan, glavno dugme vodi u tim kluba, a „Join without my club“ je sporedna opcija. Igrač bez tima vidi upozorenje.
- **Gotovo je kada:** član jednim klikom sa vrha stranice uđe u tim svog kluba.

##### 2. Izbor kluba ne kaže čemu služi
- **Ozbiljnost:** ozbiljno zbunjuje
- **Gde:** stranica „Your club“ i istoimena sekcija u lobiju
- **Šta se dešava:** izbor se zaključava na 30 dana, a ne važi za takmičenja. Lobi zato ponovo traži da se izabere klub.
- **Dokaz:** izbor se u kodu koristi samo na svojoj stranici. Uveden je za osvajanje, koje još nije završeno.
- **Predlog:** različiti nazivi, na primer „Your conquest club“ i „Gather your club“, i jedna rečenica o svrsi pre potvrde.
- **Gotovo je kada:** korisnik pre potvrde vidi na šta izbor utiče, a na šta ne.
- **Proveriti:** sa autorom izbora kluba, da li izbor važi samo za osvajanje.

##### 3. „Invite club“ zatvara prijavu tima bez upozorenja
- **Ozbiljnost:** blokira cilj, ako se prvo izabere poziv
- **Gde:** sekcija „Your club“ u lobiju
- **Šta se dešava:** posle poziva klub u tom lobiju ne može da se prijavi kao tim, a poziv ne može da se povuče.
- **Dokaz:** server odbija prijavu posle poziva. Provereno direktnim pozivom, ne klikom.
- **Predlog:** kratko objašnjenje uz svako dugme, a uz poziv i upozorenje: „After inviting, your club can't register as a team in this lobby.“ U individualnom takmičenju upozorenje nije potrebno.
- **Gotovo je kada:** korisnik pre klika vidi razliku i posledicu.
- **Ostaje:** pogrešan izbor i dalje ne može da se ispravi, jer se pravilo ne menja.

##### Nije obuhvaćeno
- Ponašanje sa pravim GPS-om. Pozicija se sada postavlja klikom na mapu.
- Čitač ekrana, kontrast, prekid veze i širina računara.
- Provera sa stvarnim korisnicima. Nalazi su zato pretpostavke koje vredi potvrditi sa 3–5 ljudi.

---

Preporučujem da ga prvo sačuvamo u `.workspace`, jer `docs/` sadrži nastavni materijal platformskog tima. Kad tim prihvati nalaze, svaku stavku je lako pretvoriti u poseban zadatak. U zapis nisam uneo manje nalaze, kao što su takmičenja zakopana na telefonu i odsečena tabela rezultata. Mogu da ih dodam kao kratak spisak na kraju.

## 11. Korisnik

> Sačuvaj kao markdown dokument ovu konverzaciju u direktorijum `docs/analysis/MOJ-GITHUB-UNAME`. Ako je usput generisan interesantan propratni sadržaj (npr. prototipovi ili skripte za analizu), sačuvaj njih odvojeno.
>
> Na kraju formiraj commit na grani analysis/MOJ-GITHUB-UNAME i uradi push. Zatim ispiši ovde u konzolu punu adresu commita na centralnom repozitorijumu. Primer: https://github.com/Clean-CaDET/tutor/commit/9d3f671042e91bda63e20dfdbe9c31204f9d6b12
