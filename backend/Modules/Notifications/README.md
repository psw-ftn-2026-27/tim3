# Modul Notifications

Modul Notifications je platformski modul zadužen za obaveštenja korisnika: čuva ih, prikazuje primaocu i prima ih od drugih modula. Sastoji se od tri projekta. Projekat `Notifications` sadrži sam modul, projekat `Notifications.Contracts` kontrakt `INotificationsApi` za slanje obaveštenja i zatvaranje veza iz drugih modula, a projekat `Notifications.Tests` njegove testove. Studenti ovaj modul koriste kroz njegove krajnje tačke i kontrakt, ali ga ne menjaju i iz svojih modula referenciraju samo `Notifications.Contracts`. Jedini deo modula koji timovi menjaju je spisak tipova u `NotificationTypeRegistry`, i to svojim PR-om uz pregled platforme (vidi „Kako modul koriste drugi“).

## Problem koji rešava

Korisnik treba na vreme da sazna šta se desilo u vezi sa njim (utišan je u četu, izazov je završen, kupovina je potvrđena) i da jednim klikom stigne na tu stranicu. Kada bi svaki tim pravio svoj sistem obaveštenja, korisnik bi imao više spiskova i više brojača, a isto pravilo o tome ko vidi koje obaveštenje bi se ponavljalo i razlikovalo od modula do modula.

Zato obaveštenja čuva jedan modul. Modul koji šalje obaveštenje zna samo kome ga šalje, kog je tipa, šta piše u njemu i na koju stranicu vodi. Ne zna kako se obaveštenje čuva ni kako stiže do korisnika, pa način isporuke može da se promeni bez izmene modula koji šalju.

## Pravila

- Obaveštenje ima primaoca, tip, naslov, tekst, vreme kreiranja, oznaku da li je pročitano i opcionu adresu stranice.
- Naslov i tekst ne smeju biti prazni niti samo od razmaka.
- Adresa je relativna adresa unutar aplikacije: počinje sa `/` (npr. `/chat/tours/<id>`). Adresa koja počinje sa `//`, sadrži `\` ili je puna adresa drugog sajta (`https://...`) se odbija, pa obaveštenje nikada ne vodi korisnika van aplikacije.
- Tip ima stalan ključ oblika `modul.dogadjaj`, malim slovima, sa crticom između reči događaja (npr. `chats.moderation`, `games.challenge-completed`), ime za korisnika i modul koji ga šalje. Obaveštenje sa tipom koji nije registrovan u `NotificationTypeRegistry` se odbija.
- Korisnik vidi samo svoja obaveštenja. Tuđe obaveštenje ne može da označi kao pročitano ni da obriše.
- Novo obaveštenje je nepročitano. Broj nepročitanih jednak je broju nepročitanih obaveštenja prijavljenog korisnika.
- Ponovno označavanje pročitanog obaveštenja ništa ne menja.
- Korisnik jednom radnjom označava sva svoja obaveštenja kao pročitana.
- Obrisano obaveštenje nestaje bez traga.
- Obaveštenje se prvo sačuva, pa se odmah isporuči kroz SignalR u sve otvorene veze primaoca, bez osvežavanja stranice. Kroz vezu korisnik prima samo svoja obaveštenja. Obaveštenje poslato korisniku koji nema otvorenu vezu (nije prijavljen) čuva se i vidi se pri sledećem učitavanju. Ako isporuka ne uspe, obaveštenje ostaje sačuvano, a pošiljalac dobija grešku.
- Modul ne proverava da li primalac postoji. Modul koji šalje već ima identifikator svog korisnika.
- Korisnik može da isključi registrovan tip obaveštenja. Obaveštenje isključenog tipa tom korisniku se ne pravi, pa se ne čuva i ne isporučuje, ni kada tip kasnije ponovo uključi. Isključen tip važi samo za tog korisnika, a obaveštenja koja je već dobio ostaju. Nov tip je podrazumevano uključen.

## Krajnje tačke

- `GET /api/notifications?page=1&pageSize=20` vraća `{ "items": [{ "id": ..., "title": "...", "text": "...", "link": "..." ili null, "createdAt": "...", "isRead": ... }], "totalCount": ... }`, samo obaveštenja prijavljenog korisnika, od najnovijeg ka najstarijem.
- `GET /api/notifications/unread-count` vraća `{ "count": ... }`, broj nepročitanih obaveštenja prijavljenog korisnika.
- `POST /api/notifications/<id>/read` označava obaveštenje kao pročitano i vraća odgovor sa statusnim kodom 204. Kada obaveštenje ne postoji, vraća 404; kada obaveštenje pripada drugom korisniku, vraća 400.
- `POST /api/notifications/read-all` označava sva obaveštenja prijavljenog korisnika kao pročitana i vraća 204.
- `DELETE /api/notifications/<id>` briše obaveštenje i vraća 204. Kada obaveštenje ne postoji, vraća 404; kada pripada drugom korisniku, vraća 400.
- `GET /api/notifications/preferences` vraća sve registrovane tipove grupisane po modulu: `[{ "module": "Chats", "types": [{ "key": "chats.moderation", "displayName": "Chat moderation", "enabled": ... }] }]`, za prijavljenog korisnika.
- `PUT /api/notifications/preferences/<ključ tipa>` sa telom `{ "enabled": true }` ili `{ "enabled": false }` uključuje ili isključuje tip za prijavljenog korisnika i vraća 204. Ponovni poziv ništa ne menja. Kada tip nije registrovan, vraća 400.

Sve krajnje tačke traže prijavljenog korisnika, bilo koje uloge; neprijavljen dobija odgovor sa statusnim kodom 401. Korisnik uvek stiže iz prijave, nikada iz zahteva. Slanje obaveštenja nema krajnju tačku: obaveštenja šalju samo moduli, kroz kontrakt.

Veza za isporuku je SignalR hub na adresi `/hubs/notifications`. Otvara je samo prijavljen korisnik: klijent šalje JWT token kao `access_token` u adresi, jer WebSocket ne nosi zaglavlje, a bez važećeg tokena pregovaranje (`POST /hubs/notifications/negotiate`) vraća 401. Token u adresi može da završi u logovima servera ili proksija; to je poznat kompromis SignalR-a, pa se token iz adrese čita samo za putanju huba, nikada za ostatak API-ja. Server može i da zatvori sve veze jednog korisnika, na zahtev drugog modula kroz kontrakt; klijentu tada poručuje da se ne povezuje ponovo. Nova veza se time ne zabranjuje: ko ima važeći JWT, može da je otvori. Hub nema metode koje klijent poziva; server šalje događaj `notificationReceived` sa istim oblikom kao jedna stavka liste (`{ "id": ..., "title": "...", "text": "...", "link": ..., "createdAt": "...", "isRead": false }`).

Klik na obaveštenje nije posebna krajnja tačka: klijent pozove `POST /api/notifications/<id>/read`, pa ode na adresu obaveštenja, ako je ima.

## Kontrakt

`Notifications.Contracts` sadrži interfejs `INotificationsApi` sa dve metode:

```csharp
Task SendAsync(Guid recipientId, string typeKey, string title, string text, string? link = null);
void CloseConnections(Guid userId);
```

Metoda `SendAsync` prima samo proste vrednosti: primaoca, ključ tipa, naslov, tekst i opcionu adresu. Kontrakt ne referencira ništa, pa ne nosi ni spisak tipova; spisak je u `NotificationTypeRegistry` u `Core`. Svaka izmena kontrakta dogovor je među timovima.

Metoda `CloseConnections` zatvara sve otvorene veze korisnika, a ako ih nema, ne radi ništa. Koristi je samo Identity, posle zabrane naloga. Ne čuva ništa i ne proverava da li je korisnik zabranjen.

## Kako modul koriste drugi

Ovo je uputstvo za timove koji žele da obaveste korisnika.

1. **Izaberite tip.** Tip treba da bude događaj koji bi korisnik želeo posebno da isključi, na primer „moderacija četa“ ili „završen izazov“. Nemojte praviti jedan tip za ceo modul (`games.general`), jer bi korisnik onda mogao da isključi samo sve ili ništa. Nemojte ni praviti poseban tip za svaku sitnu razliku u tekstu: utišavanje i ukidanje utišavanja su isti tip `chats.moderation`, sa različitim naslovom i tekstom.
2. **Registrujte tip svojim PR-om.** U `Modules/Notifications/Notifications/Core/Notifications/NotificationTypeRegistry.cs` dodajte jedan red u spisak `Registrations`, sa ključem oblika `vaš-modul.dogadjaj`, imenom za korisnika i imenom modula, na primer `new("games.challenge-completed", "Challenge completed", "Games")`. Ime za korisnika pišite na engleskom, kao i celu aplikaciju. To je jedina izmena u ovom modulu koju tim pravi sam, i to u posebnom PR-u koji pregleda platformski tim. Ključ je stalan: kada je jednom u upotrebi, ne menja se, jer je sačuvan uz svako poslato obaveštenje.
3. **Referencirajte kontrakt.** Platformski tim dodaje referencu na `Notifications.Contracts` u `Application` projekat vašeg modula (sve nove zavisnosti idu preko platforme). Nikada ne referencirajte projekat `Notifications`; arhitektonski test to proverava.
4. **Pozovite `INotificationsApi` posle svog čuvanja.** Servis koji obaveštava ubrizgava `INotificationsApi` kroz konstruktor i poziva `SendAsync` tek posle svog `SaveChangesAsync`, na kraju komande:

   ```csharp
   var muted = chat.Mute(moderatorId, userId, privileges);
   await _unitOfWork.SaveChangesAsync();

   if (muted)
   {
       await _notificationsApi.SendAsync(
           userId, "chats.moderation", "You were muted in a chat", "...", "/chat/tours/<id>");
   }
   ```

   Slanje se izvršava u transakciji modula Notifications, a ne u vašoj. Zato prvo sačuvajte svoju promenu: ako slanje ne uspe, vaša promena ostaje sačuvana, a korisnik dobija grešku. Ne hvatajte izuzetak (`try/catch`); servisi ga ne hvataju ni na drugim mestima.
5. **Naslov i tekst pišite na engleskom i šaljite samo kada se nešto zaista promenilo.** Aplikacija je na engleskom, pa i obaveštenje mora biti. Ako vaša radnja nekad ništa ne menja (ponovno utišavanje istog korisnika), metoda agregata neka vrati da li je nešto promenila, a servis neka pošalje obaveštenje samo tada; tako korisnik ne dobija isto obaveštenje dva puta.
6. **Adresa je stranica klijenta, a ne krajnja tačka servera.** Pošaljite relativnu adresu stranice na koju korisnik treba da stigne (npr. `/chat/tours/<id>`), ili `null` kada obaveštenje ne vodi nigde. Ako stranica više ne postoji, poruku prikazuje sama ta stranica, a ne sistem obaveštenja.

Prvi modul koji ovako šalje obaveštenja je Chats (`ChatModerationService`), pa je on primer. Isporuka u realnom vremenu ne menja ništa kod pošiljaoca: isti poziv `SendAsync` i čuva i isporučuje obaveštenje. Ni isključivanje tipova ne menja ništa kod pošiljaoca: on uvek pozove `SendAsync`, a modul Notifications sam odluči da obaveštenje isključenog tipa ne napravi.

## Odstupanje od strukture modula

Kao i Chats, modul ima jedan projekat sa direktorijumima `Api`, `Core` i `Infrastructure`, umesto pet projekata, i poseban projekat `Notifications.Contracts` za kontrakt, kao Maps. Obaveštenja se čuvaju u sopstvenoj šemi `notifications`.

- `Core` sadrži agregat `Notification` (jedno obaveštenje je jedan agregat, a ne spisak u korisniku koji bi rastao bez granice), čiji konstruktor proverava naslov i tekst i od adrese pravi vrednosni objekat `NotificationLink`, a metode `MarkAsRead` i `EnsureBelongsTo` odbijaju korisnika koji nije primalac. Sadrži i agregat `NotificationPreference` u `Core/NotificationPreferences/` (jedan po korisniku; čuva samo ključeve isključenih tipova, pa korisnik koji ništa nije menjao nema zapis), sa metodama `Disable` i `Enable`, koje primaju tip iz registra, `Accepts` i `Notify`, koja vraća novo obaveštenje ili ništa kada je tip isključen, i interfejsima `INotificationPreferenceRepository` i `INotificationPreferenceReadRepository`. Grupa `NotificationSettings` ima klase `NotificationSettingsService` (metoda `SetTypeEnabledAsync`, koja zapis pravi pri prvoj izmeni) i `NotificationSettingsQueries` (metoda `GetPreferencesAsync`, koja ključeve isključenih tipova čita kroz read repozitorijum i spaja ih sa registrom). Sadrži i vrednosni objekat `NotificationType`, koji proverava oblik ključa, registar `NotificationTypeRegistry` (statička klasa sa spiskom `NotificationTypeRegistration` i metodom `Resolve`, koja za registrovan ključ vraća `NotificationType`, a za neregistrovan baca `DomainException`), interfejse `INotificationRepository`, `INotificationReadRepository` i `IUnitOfWork`, grupu slučajeva korišćenja `NotificationInbox` (klase `NotificationInboxService` sa metodama `MarkAsReadAsync`, `MarkAllAsReadAsync` i `DeleteNotificationAsync` i `NotificationInboxQueries` sa metodama `GetNotificationsAsync` i `GetUnreadCountAsync`, i DTO strukturu `UnreadNotificationCountDto`), DTO strukturu `NotificationDto` u `Core/Notifications/`, jer je koriste dve grupe, port `INotificationDelivery`, port `IOpenConnections` za zatvaranje veza korisnika i grupu `NotificationSending` (klasa `NotificationsApi`, koja implementira `INotificationsApi`: od registra dobija tip, učita podešavanja primaoca ili, kada ih nema, napravi podrazumevana samo u memoriji, pozove `Notify` i samo kada dobije obaveštenje ga čuva i posle čuvanja predaje portu `INotificationDelivery`). Označavanje svih nije metoda agregata: servis učita nepročitana obaveštenja korisnika i na svakom pozove `MarkAsRead`.
- `Infrastructure/Persistence/` sadrži `NotificationsDbContext` na šemi `notifications`, EF konfiguraciju i repozitorijume, migracije i `NotificationsModuleInitializer`, koji pri pokretanju primenjuje migracije. Ključ tipa se čuva u koloni `TypeKey`, a adresa u koloni `Link`, koja je prazna kada obaveštenje nema adresu. Ključevi isključenih tipova čuvaju se u koloni `DisabledTypeKeys` (`text[]`) tabele `NotificationPreferences`, sa jedinstvenim indeksom nad korisnikom. Migracije se dodaju komandom `dotnet ef migrations add <Ime> --project Modules/Notifications/Notifications --startup-project Host.Api --context NotificationsDbContext --output-dir Infrastructure/Persistence/Migrations`.
- `Infrastructure/Delivery/` sadrži `NotificationsHub` (SignalR hub sa `[Authorize]`, bez metoda koje klijent poziva), klasu `OpenConnections`, koja implementira `IOpenConnections`, i adapter `SignalRNotificationDelivery`, koji implementira `INotificationDelivery` i kroz `Clients.User(<id primaoca>)` šalje događaj `notificationReceived` u sve veze primaoca. SignalR ume da pošalje poruku svim vezama korisnika, ali ne i da ih zatvori, pa hub svaku vezu upisuje u `OpenConnections` kada se otvori i briše je kada se zatvori. Taj spisak je u memoriji jedne instance servera, kao i same veze. `Host.Api` registruje SignalR, mapira hub na `/hubs/notifications` i samo za tu adresu čita token iz `access_token`. U testovima se adapter zamenjuje ručno napisanom lažnom klasom, po uzoru na Maps (`FakeNotificationDelivery` u `Chats.Tests`, jer obaveštenja šalje Chats).
- `Api` sadrži kontrolere `NotificationInboxController` i `NotificationSettingsController`, koji korisnika čitaju iz prijave i pozivaju servis ili upit.
