# Analiza efektivnosti automatskih testova: isplata Epic pretplate (Payment)

Autor: StrahinjaBesevic · Datum: 2026-12-30 · Analizirani kod: grana `payment/raspodela-epic-uplate`,
commit `43eec9a3` (raspodela završenog Epic meseca autorima prošetanih tura).

Ovaj dokument beleži razgovor sa agentom (Claude Code). Student je zadao zadatak i prepustio agentu da
izabere vrstu analize, pa su potezi agenta opisani redom, zajedno sa pitanjima koja je student postavljao usput.

Propratni sadržaj u ovom direktorijumu:

- `mutate.py`: skripta koja ubacuje mutante, pokreće `Payment.Tests` i vraća kod.
- `coverage_of.py`: ispis pokrivenosti redova za fajlove Epic isplate iz Coverlet izveštaja.
- `prototip-vreme-kao-parametar.patch`: prototip rešenja (servis dobija trenutak spolja, novi integracioni test).

---

## Potez 1: Koju analizu i kako je precizirati

**Zadatak studenta:** „Uradi ovo ti kao agent, sam odredi koji test da se uradi.”

**Izbor agenta:** *efektivnost automatskih testova da pronađu regresije*, nad kodom koji je student sam napisao:
raspodela Epic uplate (`EpicPayoutCalculation`, `SubscriptionPayout`, `SubscriptionSettlementService`,
adapter `ReachedTours`, `EarningsSummary`). Kod je svež, tiče se novca i ima jasna pravila (P2–P8), pa je
regresija skupa, a lako je reći šta je ispravno ponašanje.

**Zašto ne ostati na „analiziraj kvalitet testova”:** lekcija `testovi/2-aspekti-kvaliteta-testa.md` kaže da je
pokrivenost koda samo delimično korisna. Ona beleži da je red izvršen, ne da je ishod proveren. Zato
analiza ne meri koliko je koda „pogođeno”, nego postavlja konkretna pitanja:

1. **Da li test pada kad se pravilo pokvari?** Za svako poslovno pravilo isplate (udeo 50%, kupljena, sopstvena
   i besplatna tura ne učestvuju, zaokruživanje nadole, ostatak platformi) postoji li test koji bi pao?
2. **Da li je pokriven i pozitivan put kroz sve slojeve?** Domen može biti dobro testiran jediničnim testovima,
   a da integracioni test nikad ne prođe kroz servis, repozitorijume i adapter ka drugom modulu sa
   *stvarnim* udelom autora.
3. **Da li imena testova obećavaju ono što proveravaju?** Test čije ime kaže „tura prošetana dva puta se broji
   jednom” mora zaista da namesti takav ulaz.
4. **Da li početni podaci (seed) zaobilaze kod koji testiramo?** Ako seed sam pravi isplatu pozivom domena,
   testovi zarade vide udele, ali servis koji isplatu pravi ostaje neproveren.

Van baze znanja: metoda kojom se ovo meri je **mutaciono testiranje**. U produkcioni kod se ubaci jedna
mala namerna greška (mutant) i pokrenu se testovi. Ako bar jedan test padne, mutant je *ubijen*. Ako svi
prođu, mutant je *preživeo*, i to je regresija koju skup testova ne bi primetio. Udeo ubijenih mutanata je
mera zaštite od regresija koja, za razliku od pokrivenosti, zavisi od provera u testovima. Ovde je rađeno
ručno, skriptom od 14 mutanata, bez novog alata (npr. Stryker.NET), jer nove biblioteke idu preko
platformskog tima.

### Pitanje studenta: „Kako ja ovo da prezentujem, objasni jednostavno šta se od mene traži”

Agent je objasnio da se traže dve stvari: link do commita sa ovim dokumentom i usmena odbrana od tri minuta
(koju analizu, koji problem, koje rešenje). Na traženje „jednostavnije” dao je analogiju: kao kad proveravaš
alarm u kući, pa namerno otvoriš prozor i gledaš da li će zazvoniti. Ubacuje se greška, i ako testovi ne padnu,
alarm ne radi.

---

## Potez 2: Sprovedena analiza

### Postupak

1. Kopija repozitorijuma (`git worktree`) na commitu `43eec9a3`, da mutacije ne diraju radni direktorijum.
2. Osnovni prolaz: ceo `Payment.Tests` (jedinični i integracioni testovi, PostgreSQL lokalno) prolazi za oko 80 s.
3. Za svaki mutant: izmena jednog izraza, ceo `Payment.Tests`, vraćanje fajla (`mutate.py`).

### Rezultati

| Mutant | Namerna greška | Ishod |
|---|---|---|
| M01 | autori dele 60% umesto 50% | ubijen |
| M02 | kupljena tura ipak učestvuje u podeli | ubijen |
| M03 | besplatna tura učestvuje u podeli | ubijen |
| M04 | pretplatnikova sopstvena tura učestvuje | ubijen |
| M05 | `DistinctBy` uklonjen (tura se ne broji jednom) | **preživeo** |
| M06 | zaokruživanje naviše umesto nadole | ubijen |
| M07 | proizvod paketa učestvuje kao tura (u domenu) | **preživeo** |
| M08 | platforma zadržava celu uplatu i pored udela | ubijen |
| M09 | šetnja posle meseca ulazi u podelu | ubijen |
| M10 | servis ne čita kupljene ture kupca | **preživeo** |
| M11 | novi novčanik autora se ne dodaje u repozitorijum | **preživeo** |
| M12 | isplata se ne čuva | ubijen |
| M13 | adapter ka Exploration uvek vraća praznu listu | **preživeo** |
| M14 | Epic uplata se računa platformi i pre isplate | ubijen |

**9 od 14 ubijeno (64%).** Raspored je važniji od broja:

- **Domen (M01–M04, M06, M08, M14): svi ubijeni.** Jedinični testovi `EpicPayoutCalculationTests` i
  `EarningsSummaryTests` dobro štite pravila podele.
- **M05 i M07 su ekvivalentni mutanti.** Repozitorijum (`ProductRepository.GetByTourIdsAsync`) već vraća samo
  proizvode tura, ne paketa, i svaku turu jednom, pa domen ne može da vidi duplikat ni paket kroz stvarni tok.
  Nalaz ipak postoji: test
  `A_bought_tour_the_buyers_own_tour_and_a_free_tour_do_not_take_part_and_a_tour_walked_twice_counts_once`
  stavlja duplikat u listu *prošetanih* tura, gde `Contains` duplikat ionako ne primećuje, a ne u listu
  *proizvoda*, gde `DistinctBy` radi. Ime obećava proveru koju test ne pravi (pitanje 3).
- **Servis i adapter (M10, M11, M13): preživeli.** Ovo je glavni problem i tema poteza 3.

### Pokrivenost naspram mutanata

Pokrivenost redova (Coverlet, `backend/coverage.runsettings`, ceo `Payment.Tests`) za iste fajlove:

| Fajl | Pokriveni redovi | Pokrivenost | Preživeli mutanti |
|---|---|---|---|
| `EpicPayoutCalculation.cs` | 22/22 | 100% | M05, M07 (ekvivalentni) |
| `SubscriptionPayout.cs` | 14/14 | 100% | – |
| `EarningsSummary.cs` | 36/36 | 100% | – |
| `ReachedTours.cs` | 6/6 | **100%** | **M13** |
| `SubscriptionSettlementService.cs` | 48/56 | 86% | **M10**, M11 |

`ReachedTours.cs` ima 100% pokrivenosti, a greška koja ga potpuno isključuje prolazi neprimećeno. Red sa
čitanjem kupljenih tura (M10) je takođe izvršen, a pogrešna vrednost u njemu ne obara nijedan test. Jedino
M11 bi pokrivenost nagovestila: neizvršeni redovi servisa (8 od 56) su upravo pravljenje novčanika autora u
`GetWalletsAsync`. To je praktična potvrda tvrdnje iz lekcije: niska pokrivenost je siguran znak da nešto nije
testirano, ali visoka nije garancija kvaliteta.

Napomena o ponovljivosti: prvo pokretanje integracionih testova posle izgradnje kopije jednom je oborilo svih 6
testova `SubscriptionSettlementTests` za 12 ms (pad pri pokretanju test hosta, ne provera). Ponovljeno
pokretanje je prošlo, i greška se više nije javila ni u jednom kasnijem prolazu.

---

## Potez 3: Problem u fokusu i rešenje

### Problem: pozitivan put isplate nije testiran kroz sve slojeve

Jedini integracioni test isplate je
`Settling_pays_out_an_ended_epic_month_before_renewing_and_a_walk_after_the_month_does_not_take_part`.
On proverava slučaj u kome **nijedan autor ne dobija ništa**: šetnja je posle meseca, pa je
`Shares` prazan, a platforma dobija celu uplatu. Zbog toga:

- **M13** (adapter ka Exploration uvek vraća praznu listu) prolazi, jer je prazna lista upravo ono što test očekuje.
  Kad bi neko pokvario poziv ka `IExplorationApi`, nijedan autor nikad ne bi bio isplaćen, a CI bi bio zelen.
- **M11** (novi novčanik autora se ne čuva) prolazi, jer u testu nema autora kome se pravi novčanik.
  U produkciji bi novac nestao: udeo bi bio upisan u isplatu, a novčanik ne bi postojao.
- **M10** (servis ne čita kupljene ture) prolazi, jer pravilo „kupljena tura ne učestvuje” proverava samo
  jedinični test domena, koji dobija spisak kupljenih tura kao argument.

Testovi zarada (`EarningsAnalyticsQueryTests`, `PlatformEarningsQueryTests`) vide pozitivne udele, ali samo
zato što `EpicEarningsSeed` pravi isplatu direktnim pozivom `EpicPayoutCalculation.PayOut`, mimo servisa
(pitanje 4). Seed tako prikriva rupu umesto da je zatvori.

**Uzrok je vreme.** Komentar u `EpicPayoutSeed` kaže: „A run reaches its key points at the moment of the call,
so no seed can place one in the month.” `TourExecution.ReachKeyPoint` (Exploration) upisuje
`DateTime.UtcNow`, a `SubscriptionSettlementService.SettleAsync` takođe sam čita `DateTime.UtcNow`. Šetnja je
uvek „sada”, a isplaćuje se samo mesec koji se *završio*, pre „sada”. Šetnja unutar završenog meseca je zato
nemoguća u testu, pa je pozitivan scenario ostao nenapisan.

### Kako izgleda rešenje

Ideja: **servis dobija trenutak spolja umesto da ga sam čita.** To je obrazac koji Payment domen već koristi,
jer `EpicPayoutCalculation.PayOut`, `Subscription.MarkPaidOut` i `SubscriptionPurchase.Subscribe` primaju
`moment`. Nije novi koncept, samo se isti obrazac podiže sloj iznad.

```cs
// SubscriptionSettlementService: trenutak dolazi od pozivaoca.
public async Task SettleAsync(Guid subscriptionId, DateTime now)

// SubscriptionSettlementJob: pravi posao prosleđuje stvarno vreme.
await settlement.SettleAsync(subscriptionId, DateTime.UtcNow);
```

Sada test može da „premota” vreme bez diranja Exploration modula: Epic mesec u seedu počinje *juče*, šetnja je
*sada* (dakle u mesecu), a test zove isplatu dan posle kraja meseca:

```cs
await settlement.SettleAsync(EpicPayoutSeed.EpicWalkedInTheMonth.Id, month.Term.EndsAt.AddDays(1));

var authorsPart = month.PaidInEc * EpicPayoutCalculation.AuthorsSharePercent / 100;
payout.Shares.Should().ContainSingle(share => share.TourId == ProductSeed.CityWalk.TourId && share.AmountInEc == authorsPart);
payout.PlatformShareInEc.Should().Be(month.PaidInEc - authorsPart);
authorWallet.Balance.Should().Be(authorsPart);   // novčanik autora je napravljen i sačuvan
```

Test proverava ishode koje vidi korisnik (udeo u isplati, stanje novčanika autora, deo platforme), a ne
redosled poziva unutar servisa, pa ostaje otporan na refaktorisanje.

**Provera prototipa** (`prototip-vreme-kao-parametar.patch`, primenjen na kopiju, nije deo ove grane):

| Mutant | Bez prototipa | Sa prototipom |
|---|---|---|
| M09 šetnja posle meseca ulazi u podelu | ubijen | ubijen |
| M10 servis ne čita kupljene ture | preživeo | preživeo |
| M11 novi novčanik autora se ne čuva | preživeo | **ubijen** |
| M12 isplata se ne čuva | ubijen | ubijen |
| M13 adapter ka Exploration vraća praznu listu | preživeo | **ubijen** |

Ceo `Payment.Tests` sa prototipom prolazi (osnovni prolaz ~87 s), a postojeći testovi su promenjeni samo
dodavanjem argumenta `DateTime.UtcNow`.

### Razmotrene alternative

- **`TimeProvider` umesto parametra.** Platforma ga već koristi u `NamedCache`, pa nije nova biblioteka. Ali
  test host je zajednički za sve testove, pa bi pomeranje vremena za jedan test tražilo zamenu servisa po
  testu, što je novi obrazac u test okviru (platformski tim). Parametar je manja izmena unutar Payment modula.
- **Promena `ReachKeyPoint` da primi trenutak.** Rešilo bi seed, ali menja domen Exploration modula (tuđi tim) zbog
  testa Payment modula. Odbačeno jer modul koji ima problem rešava ga kod sebe.
- **Lažni `IReachedTours` u testu.** Ubio bi M11, ali ne i M13, jer bi zaobišao baš adapter koji je rupa.

### Šta ostaje

- M10 i uz prototip traži još jedan scenario: pretplatnik je u mesecu prošetao i turu koju je *kupio*, a ona ne sme
  da dobije udeo. To je druga šetnja u istom seedu i jedna provera više.
- Test `..._and_a_tour_walked_twice_counts_once` treba ili da stavi duplikat u listu proizvoda, ili da se
  preimenuje, jer ime ne odgovara proveri.

## Potez 4: Pitanja studenta posle analize

Posle prvog čuvanja student je tražio da mu se rezultati objasne jednostavnije i postavio niz pitanja. Ovde su
ukratko pitanja i odgovori agenta.

**„Šta smo mi zapravo zaključili?”**
Testovi štite pravila računanja (procenti, zaokruživanje, koje ture učestvuju), ali ne i ceo put isplate kroz
servis, bazu i Exploration modul. Visoka pokrivenost to ne otkriva.

**„Zašto su testovi padali?”**
Zato što smo kod kvarili namerno. Pravi kod prolazi sve testove. Pad testa posle namerne greške je željeni
ishod, jer znači da je test primetio grešku. Loše je kad test prođe, jer bi takva greška otišla u produkciju.

**„Kakvo vreme? O čemu pričaš?”**
Agent je objasnio na primeru. Isplaćuje se samo Epic mesec koji se *završio*, i to samo ture na koje je korisnik
išao *u tom mesecu*. Kad test napravi šetnju, kod joj upiše današnji datum, a isplata takođe gleda današnji
datum. Test bi morao da ima šetnju u mesecu i mesec koji je već prošao, a to je nemoguće ako je šetnja danas.

**„Znači treba da se pošalje mesec dana unapred kao parametar za testiranje?”**
Da. Test prosleđuje datum posle kraja meseca (`month.Term.EndsAt.AddDays(1)`), a pravi dnevni posao stvarno
vreme (`DateTime.UtcNow`). Logika isplate ostaje ista, a menja se samo ko joj kaže koji je dan. Poenta nije sam
parametar, nego test u kome autor stvarno dobije novac. Parametar je samo ono što taj test omogućava.

**„Objasni šta su ovi mutacioni testovi.”**
Van baze znanja: mutaciono testiranje ne dodaje nove testove, nego proverava postojeće. U kod se ubaci mala
namerna greška (mutant) i pokrenu se testovi. Ako padnu, mutant je *ubijen*, a ako prođu, *preživeo* je i
tu je rupa. Ispravan naziv je „mutaciono testiranje”, a ne „mutacioni testovi”.

**„Šta tačno znači zaključak da je fajl 100% pokriven, a greška prolazi?”**
Jedini test isplate prolazi kroz red u `ReachedTours.cs` koji pita Exploration modul, ali u tom testu je tačan
odgovor prazna lista (šetnja je posle meseca). Mutant koji uvek vraća praznu listu daje isti rezultat, pa test
ne vidi razliku. Pokrivenost kaže da je test *prošao kroz* red, a ne da bi primetio da je red pogrešan.

**„Kako je prošlo 9 od 14, šta su ostali testovi testirali?”**
Tih 14 su greške, a ne testovi. Računanje su uhvatili jedinični testovi `EpicPayoutCalculationTests` i
`EarningsSummaryTests`. Šetnju posle meseca i nesačuvanu isplatu uhvatio je integracioni test
`SubscriptionSettlementTests`. Koji je test pao zaključeno je iz onoga što testovi proveravaju, jer skripta nije
beležila imena palih testova.

**„Ne kontam ovo za šetnje.”**
Agent je objasnio domen od početka. Epic pretplata daje pristup plaćenim turama. „Šetnja” znači da je korisnik
išao na turu i stigao do bar jedne ključne tačke, a to beleži Exploration. Na kraju meseca Payment pita
Exploration na kojim je turama korisnik bio, polovinu uplate podeli autorima tih tura, a ostatak zadrži
platforma. Primer: 100 EC i dve ture, pa svaki autor dobije 25 EC, a platforma 50 EC.

**„Da li to u aplikaciji zapravo radi? Kako najbitnija stvar nije testirana?”**
Radi. Novi test iz prototipa prošao je bez izmene logike isplate: autor je dobio tačan deo i novac mu je stigao u
novčanik. Nije bilo testirano jer taj test nije mogao da se napiše dok kod sam čita datum, a testovi zarada su
isplate dobijali iz početnih podataka napravljenih mimo servisa. Testovi ne služe da dokažu da kod radi danas,
nego da uhvate kad ga neko pokvari sutra.

**„Realno, o ovome se ne može pričati 3 minuta.”**
Tri minuta su gornja granica. Za dodatni sadržaj agent je predložio tri stvari: da se pokaže jedan mutant uživo
(pravi poziv `IExplorationApi` naspram `Task.FromResult(new List<Guid>())`), da se objasni zašto su odbačene
druge opcije (izmena Exploration modula, lažni Exploration u testu) i da se kaže šta ostaje (scenario sa
kupljenom turom za M10).

---

## Sažetak za odbranu (3 minuta)

1. **Analiza:** efektivnost testova da uhvate regresije u isplati Epic pretplate, mutacionim testiranjem:
   14 namernih grešaka i provera da li testovi padnu.
2. **Problem:** domen je dobro zaštićen, ali greške u servisu i adapteru ka Exploration prolaze (M10, M11, M13),
   jer ne postoji test u kome autor stvarno dobije novac. Uzrok je to što servis sam čita trenutno vreme, pa test ne
   može da smesti šetnju u završen mesec.
3. **Rešenje:** servis dobija trenutak kao parametar (kao domen već dobija `moment`). Posao prosleđuje stvarno
   vreme, a test vreme posle kraja meseca. Novi integracioni test proverava udeo autora, njegov novčanik i deo
   platforme i ubija M11 i M13.
