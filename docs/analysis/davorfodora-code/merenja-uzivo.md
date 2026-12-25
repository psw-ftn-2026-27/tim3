# Merenja uživo

Pregledač, frontend iz radnog direktorijuma i lažni API (`prototip/mock-api.mjs`), 25. 12. 2026.

| # | Scenario | Pre | Prototip |
|---|---|---|---|
| U1 | Gost otvori turu, klikne „Log in", prijavi se | Završi na `/`, tura izgubljena | Vrati se na istu turu |
| U2 | Aktivna tura, endpoint pada 14 s (prototip: 12 s) | Cela strana postaje greška; 36 s posle oporavka nijedan nov zahtev | Mapa i pravac ostaju uz poruku; 12 s posle oporavka poruka nestaje |
| U3 | Aktivna tura, mapa umanjena sa 15 na 13 | Prva sledeća provera vraća 15 i ponovo traži rutu (3 zahteva za 22 s) | Ostaje 13, 1 zahtev za 24 s |
| U4 | Pisanje bloga, sesija istekne, „Save draft" | „Could not create the blog.", 0 linkova ka prijavi, zaglavlje kao da je prijavljen | Traka traži lozinku, tekst ostaje, „Save draft" zatim uspeva |
| U5 | Ista forma, klik na Clubs pa Back | Nema pitanja, sva polja prazna | Nije menjano (F1) |
| U6 | Kupovina uspe, veza pukne pre odgovora | „Your cart is empty", bez ijedne poruke; zaglavlje i dalje pokazuje 1 stavku | Nije menjano (S3) |
| U7 | Enter u naslovu bloga | Odmah šalje pravljenje i objavu | Nije menjano (F9) |
| U8 | 20 ruta, naslov kartice | Svuda „Explorer" | Nije menjano (P4) |
| U9 | 320 px, ivice elemenata na 12 ruta | Van ekrana samo trake sa karticama na `/games` i `/payment/gift-cards`, i skroluju se | |
| U10 | Aktivna tura: server odbije proveru (400), padne samo čitanje, napuštanje bez veze, 401 | Nije mereno | Sa obe zakrpe mapa ostaje u sva četiri slučaja; za 400 se vidi serverska poruka, za 401 traka |
| U11 | Korpa otvorena sa isteklom sesijom | Nije mereno; po kodu kartica „Log in" | Traka i „Loading cart…", a posle prijave korpa se učita |
| U12 | Odjava dok strana čeka prijavu | | Početna za gosta, traka nestaje |

Prvo merenje širine (`scrollWidth`) bilo je slepo, jer `body` ima `overflow-x: clip`, pa je U9
ponovljen po ivicama elemenata. Spiskovi su imali malo podataka i kratke nazive.
