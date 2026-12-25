# Merenja uživo

Pregledač, frontend iz radnog direktorijuma i lažni API (`prototip/mock-api.mjs`), 25. 12. 2026.

| # | Scenario | Pre | Prototip |
|---|---|---|---|
| U1 | Gost otvori turu, klikne „Log in", prijavi se | Završi na `/`, tura izgubljena | Vrati se na istu turu |
| U2 | Aktivna tura, endpoint pada 14 s (prototip: 12 s) | Cela strana postaje greška; 36 s posle oporavka nijedan nov zahtev | Mapa i pravac ostaju uz poruku; 12 s posle oporavka poruka nestaje |
| U3 | Aktivna tura, mapa umanjena sa 15 na 13 | Prva sledeća provera vraća 15 i ponovo traži rutu (3 zahteva za 22 s) | Ostaje 13, 1 zahtev za 24 s |
| U4 | Pisanje bloga, sesija istekne, „Save draft" | „Could not create the blog.", 0 linkova ka prijavi, zaglavlje kao da je prijavljen | Traka traži lozinku, tekst ostaje, „Save draft" zatim uspeva |
| U5 | Ista forma, klik na Clubs pa Back | Nema pitanja, sva polja prazna | Pita; „Keep editing" čuva tekst. Prazna ili obrisana forma i uspešno čuvanje ne pitaju |
| U6 | Kupovina uspe, veza pukne pre odgovora | „Your cart is empty", bez ijedne poruke; zaglavlje i dalje pokazuje 1 stavku | „We could not confirm your purchase…" sa linkovima na My trips i novčanik; broj nestaje. Isto u pregledu korpe u zaglavlju |
| U7 | Enter u naslovu bloga | Odmah šalje pravljenje i objavu | Nijedan zahtev, tekst ostaje |
| U8 | 20 ruta, naslov kartice | Svuda „Explorer" | Nije menjano (P4) |
| U9 | 320 px, ivice elemenata na 12 ruta | Van ekrana samo trake sa karticama na `/games` i `/payment/gift-cards`, i skroluju se | |
| U10 | Aktivna tura: server odbije proveru (400), padne samo čitanje, napuštanje bez veze, 401 | Nije mereno | Sa obe zakrpe mapa ostaje u sva četiri slučaja; za 400 se vidi serverska poruka, za 401 traka |
| U11 | Korpa otvorena sa isteklom sesijom | Nije mereno; po kodu kartica „Log in" | Traka i „Loading cart…", a posle prijave korpa se učita |
| U12 | Odjava dok strana čeka prijavu | | Početna za gosta, traka nestaje |
| U13 | Kupovina: 400, zatim 500, zatim uspeh | Nije mereno | 400: samo serverska poruka; 500: „We could not confirm…", korpa puna; uspeh: račun bez poruke |
| U14 | Pravljenje ture samo tastaturom: Tab na mapu, Enter | Nije mereno; po kodu nije moguće | Vide se prsten i nišan, Enter dodaje tačku i fokus prelazi na njen naziv |
| U15 | Aktivna tura samo tastaturom: pomeranje, pa Enter četiri puta na po 12 s | Nije mereno | Poslednja tri Entera šalju istu tačku, mapa se ne pomera sama. Prvi je pao usred animacije pomeranja i poslao tačku 62 px dalje |
| U16 | „Publish", pa link pre odgovora servera | Nije mereno | Pitanje kaže da blog još može biti objavljen; „Keep editing" pušta objavu do kraja |

Prvo merenje širine (`scrollWidth`) bilo je slepo, jer `body` ima `overflow-x: clip`, pa je U9
ponovljen po ivicama elemenata. Spiskovi su imali malo podataka i kratke nazive.
