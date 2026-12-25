# Razgovor

Student je dao jedan zahtev, u noći uoči jutra 25. 12. 2026, i tražio da agent dalje radi sam preko noći. Zato
poteze posle prvog nije pisao student: to su runde u kojima je glavni agent postavljao pitanja, a pet
pomoćnih agenata odgovaralo i osporavalo jedni druge. Poruke agenata su ovde sažete, a njihovi
celi odgovori su u `izvestaji/`.

## Potez 1: zahtev (student)

Uz tekst zadatka „Analiza kvaliteta softvera uz agente":

> nemoj raditi push, ja idem da spavam, pusti 5 agenata da detaljno prodju sekcije upotrebljivosst
> korisincog intefejsa i isrpati dole kako sve sleduje, razmeni par poruka i sam i sa sobom, idi do
> 100% usagea, ja se budim ujutru i moras ovo resiti, odgovori mi sada sa da ili ne ako je da kreni sa
> radom ako je ne objasni mi azsto ne, takodje svaki put ako nije 100% usage razmeni poruke sa sobom i
> kreni opet

**Agent:** Da.

## Potez 2: šta uopšte treba meriti (agent)

**Pitanje:** Šta konkretno znači „upotrebljivo" za ovu aplikaciju, da analiza ne ode u ocenjivanje
izgleda?

**Odgovor:** Viši cilj je da istraživač, autor i administrator završe posao bez pogađanja, bez
gubitka rada i bez zaglavljivanja. Odatle sedam ključnih tokova, pet sekcija, skala težine i pravilo
da nema nalaza bez pročitanog reda koda i konkretnog scenarija. Sve je u `kriterijumi.md`.

## Potez 3: analiza (runda 1)

Svaki agent je dobio jednu sekciju: navigacija i uloge, stanja sistema, forme i oporavak,
pristupačnost, konzistentnost i telefon. Prijavili su 76 nalaza.

Glavni agent je za to vreme gledao prave ekrane. PostgreSQL nije bio dostupan, pa je napisao lažni
API. Pri tome je triput pogrešio i ispravio se:

- „Gost na turi nema nijedno dugme." Povučeno: lažni API je puštao gosta, a pravi server ne pušta.
- „Ništa ne izlazi van ekrana na 320 px." Merenje je bilo slepo zbog `overflow-x: clip`, na šta je
  ukazao agent za pristupačnost. Ponovljeno je drugačije.
- „8 linkova bez imena na svakoj strani." Povučeno: merenje je brojalo stavke zatvorenog menija.

## Potez 4: osporavanje (runda 2)

**Pitanje svakom agentu:** Uzmi tuđi izveštaj i pokušaj da oboriš nalaze. Da li bi predloženo rešenje
stvarno radilo?

**Odgovor:** Osporavano je 54 od 76 nalaza. K13 je oboren, a K4 u glavnom scenariju. Sniženo je jedanaestak težina. Važnije od toga,
nekoliko *rešenja* nije valjalo:

- N14: link ka četu na strani izazova bio bi štetan, jer odlazak sa nje prekida slanje pozicije.
- N5: server odbija nepoznat tip obaveštenja, pa predlog ne bi radio.
- F1: `beforeunload` ne pokriva klik unutar aplikacije, a baš to je scenario iz nalaza.

## Potez 5: problem u fokusu

**Pitanje:** Koji problem zaslužuje detaljno objašnjenje?

**Odgovor:** Istek sesije usred rada (F2). Pogađa svaku stranu, gubi se rad, dokazan je uživo, a
rešava se na jednom mestu. Drugi kandidat, aktivna tura (S1 i S2), dobio je manju ispravku.

**Pitanje:** Zar nije dovoljno da poruka kaže „Log in"?

**Odgovor:** Nije. Odlazak na `/login` uništava stranu, a sa njom i tekst. Zato prijava mora da se desi
preko otvorene strane. Prototip je napravljen u kopiji projekta i izmeren istim scenarijem.

## Potez 6: osporavanje rešenja (runda 3)

**Pitanje:** Pokvari oba prototipa.

**Odgovor:** Oba su imala grešku koju prvo merenje nije pokazalo. Strana čije je čitanje dobilo 401
nije oživljavala posle prijave, a ispravka aktivne ture krila je serversku poruku o poziciji. Oba su
prepravljena i ponovo izmerena. Spisak promena je u `problem-i-resenje.md`.

## Potez 7: provera i dopuna (runda 4)

**Pitanje:** Da li je svaki broj u dokumentima tačan, i šta niko nije pročitao?

**Odgovor:** Nađeno je deset netačnih ili preširokih tvrdnji i sve su ispravljene. Čitanje preskočenih
ekrana dalo je sedam novih nalaza. Najvažniji je D1: izmena lokacijskog izazova briše napredak igrača.

## Potez 8: još tri prototipa i nov korisnik (runda 5)

**Pitanje:** Da li su predložena rešenja za F1, P1 i S3 zaista izvodljiva, i gde bi zapeo neko ko
aplikaciju vidi prvi put?

**Odgovor:** Sva tri su napravljena u kopijama, a glavni scenariji izmereni u pregledaču.
Poklon kartica i uplata proverene su samo u kodu. Svih pet zakrpa radi zajedno:
provera tipova i lint prolaze, kao i 33 od 33 postojeća testa. Osporen je još 21 nalaz i nijedan nije
oboren. Šetnja kroz kupovinu i pravljenje ture dodala je tri nalaza.

## Potez 9: osporavanje nova tri prototipa (runda 6)

**Pitanje:** Šta nova tri prototipa kvare?

**Odgovor:** Tri stvari su ispravljene i ponovo proverene. Pitanje pri odlasku nije govorilo da blog u
objavi ipak može biti objavljen (izmereno). Mapa se sama pomerala, pa bi drugi Enter izabrao pogrešno
mesto (izmereno). Upozorenje o neizvesnoj poklon kartici nestajalo je pred novu potvrdu (samo kod).
Sitnije primedbe su ostale otvorene, u `izvestaji/runda6-prototipovi.md`. Pri ponovnom izvozu zakrpe 5
izostao je nov fajl. Zajednička provera svih pet zakrpa to je otkrila i izvoz je ispravljen.

## Potez 10: stroga odbrana i poslednji nalazi (runda 7)

**Pitanje:** Koje pitanje ispitivača bi oborilo rešenje, i šta još niko nije osporio?

**Odgovor:** Obrazloženje zašto se komanda ne ponavlja bilo je pogrešno. Odgovor 401 znači da komanda nije
izvršena, pa opasnost nije dupla kupovina, nego to što korisnik posle pauze možda više ne želi isto.
Dokument je ispravljen, a osam teških pitanja je u `pitanja-za-odbranu.md`. Poslednjih 11 nalaza je
opstalo, a S1 je spušten sa 3 na 2, jer dugme „Try again" radi.
