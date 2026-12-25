# Kriterijumi analize upotrebljivosti

## Viši cilj
Da li istraživač, autor ture i administrator mogu da završe svoj posao bez pogađanja, bez
gubitka unetog rada i bez zaglavljivanja? Ne ocenjujemo lepotu niti da li kod prati vodič
sam po sebi: odstupanje je nalaz samo ako korisniku nešto otežava.

## Predmet
Radni direktorijum /Users/davor/Desktop/ProjectPSW/frontend/src, UKLJUČUJUĆI nekomitovane izmene
(grana platforma/tours-izgled). Backend se čita samo da se potvrdi ponašanje (npr. koju poruku
greške vraća, ko sme da pozove endpoint).

## Ključni tokovi
- T1 Gost: početna -> spisak tura -> pregled ture -> registracija/prijava -> nazad na turu
- T2 Istraživač kupuje: tura/paket -> korpa -> kupon/poklon kartica -> kupovina -> kupljena tura
- T3 Istraživač obilazi: kupljena tura -> pokretanje -> aktivna tura -> izazov -> kraj
- T4 Autor: nova tura -> ključne tačke -> objavljivanje -> paket/kupon
- T5 Igre: spisak -> kviz/lokacija/društveni/tematski izazov -> rezultat -> napredak
- T6 Zajednica: blog (pisanje, čitanje, komentar), klub (članstvo, hronika), praćenje
- T7 Administrator: kvizovi, izazovi, uplate u novčanik, keševi

## Sekcije (jedan agent po sekciji)
1. Navigacija i pronalaženje: ulazi do svake stranice, ćorsokaci, povratak, uloge, povratak posle prijave
2. Povratna informacija i stanje sistema: učitavanje, greška, prazno, uspeh, dupli klik, zastareli podaci
3. Forme, sprečavanje i oporavak od grešaka: validacija, gubitak rada, nepovratne radnje, poruke
4. Pristupačnost: tastatura, fokus, čitač ekrana, kontrast, pokret, veličina mete
5. Konzistentnost, jezik, telefon i kognitivno opterećenje: isti pojam/radnja svuda, uski ekran

## Težina
- 4 blokira: korisnik ne može da završi ključni tok, ili trajno gubi rad/novac
- 3 ozbiljno: završava uz zaobilaznicu, pogrešno razume stanje, ili je isključena grupa korisnika
- 2 umereno: usporava ili zbunjuje, ali se sam oporavi
- 1 sitno

## Dokaz (obavezan)
Svaki nalaz: putanja:linija koja je zaista pročitana, konkretan scenario (ko, šta klikne, šta vidi),
posledica, predlog najmanje izmene u okviru pravila iz frontend/AGENTS.md, težina, sigurnost
(potvrđeno u kodu / verovatno / treba videti na ekranu). Bez dokaza nema nalaza.
