# Analiza kvaliteta automatskih testova (Social)

**Autor:** Stefan Sokola (`Lastav1ca`)
**Datum:** 2026-12-28
**Modul:** Social
**Pitanje koje je pokrenulo analizu:** da li smo nabili code coverage ili zaista imamo
testove koji štite od regresije?

---

## 1. Kako je analiza sprovedena

Polazna postavka: **procenat pokrivenosti nije jedinica mere.** Visoka pokrivenost može
pratiti i bezvredne testove. Zato je analiza rađena na dva nivoa:

1. **Test po test** — za svaki test pitanje: *„koja bi ga plausibilna izmena koda
   oborila, i da li bi ta izmena bila stvarna greška?"* Test koji nijedna realna greška
   ne obara ne štiti ni od čega.
2. **Mapa pravila po grupi** — za celu use-case grupu izvučena je lista *pravila*
   (domenska, koordinaciona, autorizaciona) i označeno gde je svako testirano. Tako
   iskaču **rupe** (pravilo bez testa) i **duplikati** (isto pravilo testirano više puta
   na istom nivou).

Oslonac su četiri aspekta kvaliteta testa: zaštita od regresije, otpornost na
refaktorisanje (lažni pozitivi), brzina i lakoća održavanja — uz pravilo da se svako
pravilo testira **jednom, na najnižem nivou gde živi** (pravilo agregata → jedinični
test; koordinacija u aplikacionom servisu → integracioni test kroz HTTP).

Uzeta su dva uzorka mog koda (potvrđeno `git blame`-om da je kod moj).

---

## 2. Uzorak A — BlogAuthoring

Opšti nalaz: **većinom stvarni testovi koji štite od regresije.** Nivoi su uglavnom
tačni, provere gledaju ishod (status + stanje u bazi, ne tekst poruke), brojevi su
relativni na `Arrange`. Tri stvari vrede da se stegnu:

| Oznaka | Nalaz | Dimenzija | Objašnjenje |
|---|---|---|---|
| F1 | Domensko pravilo P2 (veza na turu) testirano **samo** kroz 5 integracionih testova | nivo / brzina | Uslov „veži samo na dostupnu turu, i to samo kad se veza menja" je čisto domensko pravilo na `SetTour`. Najsporiji testovi nose pravilo koje pripada nivou niže; grana „samo kad se veza menja" nema brz test. Rešenje: pravilo u jedinični test, zadržati **jedan** integracioni za koordinaciju sa Exploration-om. |
| F2 | 6 skoro identičnih auth/role testova (anon + admin × create/edit/archive; publish čak izostavljen) | zaštita od regresije | Testiraju **jedan** atribut `[Authorize(Roles="explorer")]` na nivou kontrolera, ne logiku. Nijedna plausibilna izmena ne obara jedan a da ne obori sve. Doktrina traži „jedno odbijanje po sloju", ne po endpointu. Dovoljan jedan 401 + jedan 403. |
| F3 | `New_blog_starts_as_a_draft` proverava `CreatedAt`/`AuthorId` | zaštita od regresije | Direktne dodele u konstruktoru — kategorija „nikakva zaštita od regresije". Smislen je samo `Status == Draft` (ima state-machine). |

Nije defekt: što `Draft_blog_is_published` i `A_blog_that_is_not_published_cannot_be_archived`
postoje i kao jedinični i kao integracioni **nije duplikat** — jedinični proverava pravilo
agregata, integracioni da se to pravilo preslika na 400/perzistenciju (različit ishod).

**Smer problema na ovom uzorku: previše testova (nabijanje) + jedna rupa nivoa.**

---

## 3. Uzorak B — ProfileViewing

Opšti nalaz: **obrnuto od BlogAuthoring-a — mršav i bez nabijanja.** Auth/role urađen
tačno (po jedan 401 i 403), pravilo vidljivosti (P1–P4) na pravom nivou, a suptilni
slučajevi (P4 „skriveno = null" naspram „vidljivo ali prazno = prisutno prazno", P5
korisnik bez profila, P6 nepostojeći → 404) pokriveni kroz HTTP. Kompozicija preko
kontrakata (Exploration ture, Games dostignuća) testirana kroz fake-ove.

| Oznaka | Nalaz | Dimenzija | Objašnjenje |
|---|---|---|---|
| G1 | **Grana „pratilac vidi followers-only segment" (`isFollower = true`) nije integraciono testirana** | zaštita od regresije (rupa) | Detaljno u sekciji 4. Prava rupa gde stvarna greška može da prođe neopaženo. |
| G2 | Test brojača koristi tvrde brojeve (`FollowerCount == 1`, `FollowingCount == 2`) | lažni pozitivi | Vezano za seed; izmena seed-a obara test bez prave greške. Nit, ne defekt — ime seed-a donekle dokumentuje stanje. |
| G3 | 3 + 3 jedinična testa vidljivosti proveravaju isti `SegmentVisible` | brzina / održavanje | Blaga redundansa; nije čist duplikat jer su `IdentityVisibleTo` i `EarnedVisibleTo` zasebne metode koje se mogu nezavisno pogrešno povezati. Prihvatljivo. |

**Smer problema na ovom uzorku: nedostajuća grana (rupa), ne nabijanje.**

Kontrast dva uzorka je poučan: ista analiza hvata oba smera greške — i *previše*
(BlogAuthoring F2) i *premalo* (ProfileViewing G1).

---

## 4. Problem u fokusu — G1

### 4.1 Šta je tačno problem

U `ProfileViewingQueries.GetProfileAsync` upit **sam** računa da li je gledalac pratilac,
pa tu zastavicu prosleđuje domenu:

```csharp
var viewerProfile = await _profileRepository.GetByUserIdAsync(viewerId);
var isFollower = viewerProfile?.Follows(targetUserId) ?? false;

var visible = profile.IdentityVisibleTo(viewerId, isFollower);
var earned  = profile.EarnedVisibleTo(viewerId, isFollower);
```

`isFollower` je **koordinaciona logika** koja živi samo u upitu; agregat samo prima gotovu
zastavicu. Pokrivenost testovima:

- **Jedinični testovi** (`ProfileIdentityVisibilityTests`, `ProfileEarnedVisibilityTests`)
  konstruišu `Profile` direktno i **sami prosleđuju** `isFollower` (true i false). Dokazuju
  da *agregat* poštuje zastavicu, ali zaobilaze upit — `viewerProfile.Follows(...)` se
  nikad ne pozove.
- **Integracioni testovi** (`ProfileViewingQueryTests`) imaju gledaoca koji je ili
  **nepratilac** (followers-only skriveno) ili **vlasnik gleda sebe** (druga grana,
  `isFollower` nebitan).

Nijedan test nema gledaoca **koji jeste pratilac** mete sa followers-only segmentom, koji
proverava da taj segment postaje **vidljiv**.

### 4.2 Zašto je to prava rupa (ključni uvid)

`isFollower = false` je ujedno i **podrazumevana vrednost** (profil nije učitan, ili
`Follows` vrati false). Zato testovi koji očekuju *skriveno* prolaze **i kada bi
`isFollower` uvek bio false.** Postojeći set ne ume da razlikuje „ispravno izračunat
false" od „uvek false".

Konkretni bagovi koji bi **prošli ceo suite zelen**:

- greška u `Follows` (pogrešna kolekcija ili smer veze),
- prosleđen pogrešan identifikator (`viewerId` umesto `targetUserId` ili obrnuto),
- inverzija zastavice.

Posledica: **pratioci ne bi videli ono zbog čega su pratioci** — centralna pozitivna
svrha feature-a — a svi testovi zeleni. To je pad na dimenziji *zaštita od regresije*,
tačno na mestu koordinacije koje jedinični test po definiciji ne doseže.

### 4.3 Zašto rešenje mora biti integracioni test

Bag je u koordinaciji upita (učita `viewerProfile`, pozove `Follows`, prosledi ide), što
se izvršava samo kroz pravi repozitorijum i HTTP put. Još jedan jedinični test bi opet
zaobišao taj put. Zato rešenje ide na nivou integracije — na mapi testiranja tačno tamo
gde jedinični ne doseže.

---

## 5. Rešenje

Jedan **integracioni** test koji pokriva granu `isFollower = true`. Tri uslova moraju da
budu tačna da test ne bi bio lažno zelen:

1. **Meta** ima bar jedan `FollowersOnly` segment sa konkretnom, ne-praznom vrednošću
   (inače se ne razlikuje „filter propustio sadržaj" od „nije ni bilo sadržaja").
2. **Usmerena veza** gledalac → prati → meta, i `viewerId != targetUserId` — da se obore
   bagovi u smeru `Follows` i zamena argumenata.
3. **Diskriminišuća tvrdnja** naspram testa 1: umesto `Null(...)` na followers-only polju,
   `Equal(očekivanaVrednostMete, result.<polje>)`. Uz to upariti i da je `Everyone`
   segment i dalje prisutan — tako test govori celu priču (pratilac vidi oba, nepratilac
   samo jedan).

Skica testa je u zasebnom fajlu: [`skica-integracionog-testa.cs`](skica-integracionog-testa.cs).
Bitno: skica se oslanja na **postojeće seed-ove** — `ThirdExplorer` već prati
`FourthExplorer`, a `FourthExplorer` ima `Everyone` bio i `FollowersOnly` readiness status
— pa rupa može da se zatvori bez ijednog novog seed-a, jednim testom.

> Napomena: rešenje je dokumentovano kao predlog. Test-suite nije menjan u okviru ove
> analize.

---

## 6. Sažetak za odbranu (3 minuta)

1. **Analiza:** test po test („koja realna izmena ga obara?") + mapa pravila po grupi, na
   dva moja uzorka (BlogAuthoring, ProfileViewing). Jedinica mere nije procenat
   pokrivenosti, nego zaštita od regresije na pravom nivou.
2. **Problem (G1):** u `ProfileViewing`, koordinacija `isFollower` (koju računa upit) nije
   integraciono pokrivena ni za jednu granu „pratilac vidi više". Pošto je `false` i
   podrazumevana vrednost, bag tipa „uvek false" bi prošao sve testove — pratioci ne bi
   videli followers-only sadržaj, a suite bi bio zelen.
3. **Rešenje:** jedan integracioni test sa pratiocem kao gledaocem, metom koja ima
   ne-prazan followers-only segment, i diskriminišućom tvrdnjom (segment prisutan i jednak
   očekivanoj vrednosti) naspram postojećeg testa za nepratioca.
