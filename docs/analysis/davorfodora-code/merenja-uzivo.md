# Merenja uživo (lažni API, pregledač, 2026-12-25)
U1 Gost otvori /exploration/tours/{id} -> kartica "Log in to see the tour" -> prijava -> završi na "/". Tura izgubljena.
U2 /exploration/active: tour-executions vraća 500 tokom 14 s, pa se oporavi. 36 s kasnije stranica i dalje "Could not load your active tour"; mock posle prekida nije dobio NIJEDAN zahtev. Provera na 10 s je trajno stala dok se ne klikne Try again.
U3 /social/create, sesija istekla (401), Save draft -> "Could not create the blog."; 0 linkova ka /login; zaglavlje i dalje pokazuje prijavljenog korisnika. Klik na Clubs: nijedan dijalog, a posle Back sva polja su prazna.
U4 20 ruta na 320 i 375 px: scrollWidth == širina ekrana na svima. Nema vodoravnog skrola (sa malo podataka u spiskovima).
U5 document.title je "Explorer" na svih 20 ruta.
Odbačeno: "gost na turi nema dugme" (mock je greškom puštao gosta, pravi server traži prijavu). Odbačeno: "8 linkova bez imena" (stavke zatvorenog menija, visibility: hidden).
