# Da li moji testovi hvataju greške? (Epic isplata, Payment modul)

Autor: StrahinjaBesevic · 2026-12-30 · Ceo razgovor i sve brojke su u [`detalji.md`](detalji.md).

## 1. Šta sam radio

Moj kod deli novac od Epic pretplate autorima tura koje je korisnik prošetao. Hteo sam da znam da li bi testovi
primetili da neko slučajno pokvari taj kod.

Zato sam u kod **namerno ubacio 14 malih grešaka**, jednu po jednu, i posle svake pokrenuo testove.

- Testovi padnu: dobro, greška je uhvaćena.
- Testovi prođu: loše, greška bi otišla u produkciju i niko je ne bi primetio.

Van baze znanja: ovaj postupak se zove **mutaciono testiranje**, a svaka namerna greška je **mutant**.

## 2. Šta sam našao

| Namerna greška | Testovi uhvatili? |
|---|---|
| autor dobije 60% umesto 50% | da |
| kupljena tura dobije deo novca | da |
| besplatna tura dobije deo novca | da |
| zaokruživanje naviše umesto naniže | da |
| **pitanje Exploration modulu „koje je ture prošetao” uvek vrati prazno** | **ne** |
| **novčanik autora se ne sačuva** | **ne** |
| **servis ne proveri koje je ture korisnik kupio** | **ne** |

Ukupno 9 od 14 je uhvaćeno. Pravila računanja su dobro testirana, ali deo koji **povezuje** sve to (servis i poziv
drugog modula) nije.

Zanimljivo: fajl sa pozivom Exploration modula ima **100% pokrivenost**, a greška u njemu ipak prolazi.
Pokrivenost kaže samo da se kod izvršio, a ne da je neko proverio rezultat.

## 3. Zašto se to desilo

Postoji test samo za slučaj kada **niko ne dobije novac**. Nema testa u kome autor stvarno dobije svoj deo.

Takav test nije bilo moguće napisati, jer servis sam uzima **trenutno vreme**. Isplaćuje se samo mesec koji se
završio, a šetnja u testu se uvek desi „sada”. Test zato ne može da namesti šetnju unutar završenog meseca.

## 4. Rešenje

Servis više ne uzima vreme sam, nego ga **dobija kao parametar**:

```cs
public async Task SettleAsync(Guid subscriptionId, DateTime now)
```

- Pravi dnevni posao mu daje sadašnje vreme.
- Test mu daje vreme **mesec dana unapred**, pa je šetnja „sada” u mesecu koji se već završio.

Sa tim sam napisao test u kome autor dobije svoj deo i novac mu stigne u novčanik. Posle toga testovi hvataju i
grešku sa pozivom Exploration modula i grešku sa novčanikom.

Izmena je sačuvana u `prototip-vreme-kao-parametar.patch`, a skripta koja ubacuje greške je `mutate.py`.
