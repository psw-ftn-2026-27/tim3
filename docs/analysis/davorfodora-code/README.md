# Analiza upotrebljivosti korisničkog interfejsa

Pitanje: da li istraživač, autor ture i administrator mogu da završe posao bez pogađanja, bez gubitka
unetog rada i bez zaglavljivanja?

**Odgovor:** osnovni tokovi su dobro postavljeni, ali aplikacija slabo podnosi prekide. Kad istekne
sesija, padne veza ili se izgubi odgovor, korisnik gubi rad ili dobije netačnu sliku. Od 80 nalaza
tri su najteža: gubitak rada pri isteku sesije (F2), gubitak rada pri odlasku sa strane (F1) i mapa
koja ne radi bez miša ili dodira (P1).

## Čitaj ovim redom

1. [`problem-i-resenje.md`](problem-i-resenje.md): problem u fokusu, rešenje i podsetnik za odbranu
2. [`pitanja-za-odbranu.md`](pitanja-za-odbranu.md): osam teških pitanja sa odgovorima
3. [`nalazi.md`](nalazi.md): svi nalazi po težini, šta je dobro, šta je odbačeno i granice analize
4. [`razgovor.md`](razgovor.md): tok razgovora
5. [`kriterijumi.md`](kriterijumi.md) i [`merenja-uzivo.md`](merenja-uzivo.md): šta je mereno i kako

## Propratni sadržaj

- `izvestaji/`: celi izveštaji pet agenata i runde osporavanja
- `prototip/`: pet zakrpa za frontend i lažni API za pregled ekrana bez baze
- `skripte/contrast.mjs`: računa kontrast boja u obe teme
- `ekrani/`: slike pre i posle

Zakrpe odgovaraju radnom direktorijumu grane `platforma/tours-izgled` od 25. 12. 2026, sa tada
nekomitovanim izmenama. Na čist `development` ne mogu da se primene. Iz korena
repozitorijuma:

```bash
git apply --directory=frontend docs/analysis/davorfodora-code/prototip/1-istekla-sesija.patch
```

Aplikacija nije menjana.

Pregled bez baze, iz foldera `frontend/`:

```bash
node ../docs/analysis/davorfodora-code/prototip/mock-api.mjs
```

```bash
npx ng serve --port 4300 --proxy-config ../docs/analysis/davorfodora-code/prototip/proxy.json
```
