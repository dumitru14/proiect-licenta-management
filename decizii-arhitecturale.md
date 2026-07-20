# Decizii arhitecturale

Acest fișier ține evidența deciziilor tehnice mai puțin evidente, luate pe parcursul
implementării, împreună cu justificarea lor — util la susținerea licenței, ca să pot
explica de ce lucrurile arată așa cum arată.

## 1. `ApplicationUser` locuiește în `ProiectLicenta.Domain`, nu în `Infrastructure`

**Decizie:** `ApplicationUser : IdentityUser<Guid>` este definit în stratul Domain,
alături de celelalte entități (Proiect, TaskItem etc.). Pentru asta, proiectul Domain
a primit o singură dependență externă: pachetul NuGet `Microsoft.Extensions.Identity.Stores`
(conține doar clasele abstracte `IdentityUser<TKey>`, `IdentityRole<TKey>` etc., **fără**
EF Core). Notă: inițial implementa și `ITenantEntity`, dar asta s-a dovedit greșit —
vezi decizia #2 mai jos.

**De ce:**
- Multe entități de business (TaskItem.AsignatUtilizatorId, WorkLog.UtilizatorId,
  RolProiect.UtilizatorId, Alerta.UtilizatorId ș.a.m.d.) au nevoie de o referință
  directă la utilizator, cu navigation property inclusă.
- Dacă `ApplicationUser` ar fi stat în Infrastructure (unde e de obicei configurat
  ASP.NET Core Identity cu EF Core), Domain ar fi trebuit să depindă de Infrastructure
  ca să poată face referire la el — asta încalcă regula de bază a Clean Architecture
  (straturile de sus nu depind de straturile de jos, dependența merge doar într-o
  direcție, spre Domain).
- Varianta alternativă (un `Guid UtilizatorId` simplu, fără navigation property, plus
  o interfață separată `IUtilizator` doar cu datele necesare) ar fi adăugat complexitate
  fără beneficiu real la scara acestui proiect.

**Cost acceptat:** Domain nu mai este 100% "fără dependențe externe" — are dependența
minimă pe abstracțiile Identity. Acest cost e considerat acceptabil, pentru că
`Microsoft.Extensions.Identity.Stores` nu aduce cu el EF Core, SQL Server sau orice
altă infrastructură concretă — doar tipuri (POCO-like) din care se moștenește.

**Alternativă respinsă:** definirea lui `ApplicationUser` în Infrastructure și expunerea
către Domain doar a unui `Guid` + eventual o interfață minimală de tip `IUtilizator`.
Respinsă pentru complexitate suplimentară nejustificată la acest nivel al aplicației.

## 2. `ApplicationUser` și `Invitation` NU implementează `ITenantEntity`

**Bug găsit (pasul 4, testare manuală):** după ce am legat filtrul global de TenantId
în `AppDbContext`, login-ul nu mai găsea niciun utilizator — `SignInManager` căuta
userul după email, iar EF Core genera `SELECT ... FROM AspNetUsers WHERE 0 = 1`.

**Cauza:** `ApplicationUser` implementa `ITenantEntity`, deci intra automat sub filtrul
global `e.TenantId == _currentUserContext.TenantId`. Dar la login, `_currentUserContext.TenantId`
e mereu `null` — nimeni nu e autentificat încă, deci tenantul nu poate fi cunoscut. EF
Core traduce `TenantId == null` (unde TenantId e coloană non-nullable) în `WHERE 0 = 1`,
adică "niciun rând, niciodată". Practic, filtrul de izolare multitenant bloca exact
interogarea care ar fi trebuit să găsească userul ca să-i stabilească tenantul.

**Fix:** am scos `ITenantEntity` de pe `ApplicationUser` (rămâne doar `ISoftDeletable`).
Coloana `TenantId` rămâne — e nevoie de ea în alte părți (seed, afișare, viitor management
de useri) — dar nu se mai filtrează automat global; orice interogare de tipul "userii
tenantului X" trebuie să facă `.Where(u => u.TenantId == tenantId)` explicit, la locul
respectiv, nu prin filtrul global.

Am aplicat aceeași reparație preventiv și pe `Invitation`: acceptarea unei invitații se
va face tot de cineva neautentificat (dă click pe un link cu Token, nu e logat încă),
deci ar fi lovit exact aceeași problemă când construim fluxul de invitații.

**Regulă generală, de reținut:** orice entitate care trebuie găsită ÎNAINTE ca tenantul
să fie cunoscut (login, acceptare invitație, reset de parolă) nu trebuie să implementeze
`ITenantEntity`. Filtrul global e potrivit doar pentru entitățile de business accesate
DUPĂ ce utilizatorul e deja autentificat și tenantul e stabilit (Proiect, TaskItem,
Resursa, RolProiect etc.).

## 3. Fișierele statice (CSS/JS) trebuie exceptate explicit de la FallbackPolicy

**Bug găsit (pasul 4, testare manuală):** pagina de login apărea complet nestilizată —
Bootstrap nu se încărca.

**Cauza:** am setat un `FallbackPolicy` global (`RequireAuthenticatedUser()`) ca tot ce
nu are `[AllowAnonymous]` să ceară autentificare. Dar `app.MapStaticAssets()` (Blazor Web
App, .NET 8+) înregistrează fișierele statice ca endpoint-uri reale în routing, nu ca
middleware clasic — deci intrau și ele sub FallbackPolicy, iar un vizitator neautentificat
(pe pagina de login) nu mai putea încărca `bootstrap.min.css`.

**Fix:** `app.MapStaticAssets().AllowAnonymous();` — exceptăm explicit fișierele statice
de la FallbackPolicy.

## 4. Fiecare `<EditForm>` are nevoie de `FormName` unic

**Bug găsit (pasul 5, testare manuală):** submit pe formularul de creare proiect dădea
eroarea *"The POST request does not specify which form is being submitted"*.

**Cauza:** în Blazor Web App (.NET 8+), orice `<form>`/`<EditForm>` trece printr-un
mecanism unificat de dispatch al POST-urilor, care trebuie să știe cărui formular îi
aparține fiecare submit — indiferent dacă pagina e static SSR sau `@rendermode
InteractiveServer`. Fără un `FormName` explicit, framework-ul nu poate decide care
handler procesează cererea.

**Fix:** am adăugat `FormName="..."` (valoare unică per pagină) pe toate cele 5
`EditForm`-uri din aplicație: `login`, `creare-proiect`, `editare-proiect`,
`creare-task`, `editare-task`.

**Regulă generală, de reținut:** orice `<EditForm>` nou adăugat (Resurse, Calendar,
Alerte etc., la pașii următori) trebuie să primească de la început un `FormName` unic
— altfel apare aceeași eroare la primul submit.

## 5. `ICurrentUserContext` nu se mai populează din `MainLayout.razor` — se auto-inițializează idempotent

**Bug găsit (pasul 5, testare manuală):** `/proiecte` pica la afișare cu
`InvalidOperationException: Nullable object must have a value`, pe
`CurrentUserContext.UserId!.Value` din `Index.razor`.

**Cauza:** design-ul inițial (pasul 4) populariza `ICurrentUserContext` o singură dată,
din `MainLayout.razor.OnInitializedAsync()`. Presupuneam că părintele (MainLayout) își
termină întotdeauna inițializarea înainte ca pagina-copil (Index) să înceapă pe a ei —
**presupunere greșită**: Blazor nu garantează această ordine strictă între
`OnInitializedAsync` ale componentelor părinte și copil; pot rula concurent. Rezultatul:
uneori pagina citea `UserId`/`TenantId` înainte ca MainLayout să apuce să le seteze.

**Fix:** am schimbat `ICurrentUserContext` dintr-un obiect "setat din exterior" (`Seteaza(...)`)
într-unul care se auto-inițializează, idempotent: `Task AsigureazaInitializareAsync()`.
Fiecare metodă din serviciile Infrastructure (`ProiectService`, `TaskItemService`) o apelează
și o așteaptă (`await`) ÎNAINTE de orice interogare pe `AppDbContext` — deci garanția nu
mai depinde de ordinea de randare Blazor, ci de faptul că fiecare cale de cod care
citește TenantId/UserId trece, mai întâi, prin inițializare. `MainLayout` o mai apelează
și el (best-effort, optimizare pt. cazul comun), dar nu mai e sursa unică a garanției.

Implementarea (`CurrentUserContext`) s-a mutat din Infrastructure în `ProiectLicenta.Web/Services`,
pentru că depinde de `AuthenticationStateProvider` — un tip Blazor, nu EF Core/Infrastructure.

**Regulă generală, de reținut:** nu ne bazăm niciodată pe ordinea de inițializare
părinte→copil din Blazor pentru corectitudine. Orice serviciu care are nevoie de
UserId/TenantId trebuie să apeleze `AsigureazaInitializareAsync()` chiar el, la începutul
metodei — la fel ca la Resurse, Calendar etc., la pașii următori.

**Addendum — fix-ul de mai sus a fost incomplet:** după ce am schimbat serviciile,
eroarea a apărut identic, la aceeași linie. Motivul: `Index.razor` apela
`ProiectService.GetProiecteAccesibileAsync(CurrentUserContext.UserId!.Value)` —
argumentul `CurrentUserContext.UserId!.Value` se evaluează de către **apelant**
(Index.razor), înainte ca `GetProiecteAccesibileAsync` să apuce să înceapă execuția
și să cheme `AsigureazaInitializareAsync()` pe dinăuntru. În C#, argumentele unei
metode se evaluează complet înainte de apelul propriu-zis — deci garanția din
interiorul serviciului venea prea târziu.

**Fix real:** am scos complet parametrii `userId`/`tenantId` din semnăturile
`IProiectService`/`ITaskItemService`/`IUserDirectoryService`. De vreme ce serviciile au
deja `ICurrentUserContext` injectat prin constructor, nu are niciun sens ca apelantul
să-l mai citească și să-l paseze — asta era, de fapt, greșeala de design inițială.
Acum fiecare metodă citește `_currentUserContext.UserId`/`.TenantId` **intern**, DUPĂ
ce a așteptat `AsigureazaInitializareAsync()`, în aceeași metodă async — nu mai există
un punct din care apelantul poate citi valoarea prea devreme.

**Regulă (revizuită):** un serviciu care are acces la `ICurrentUserContext` nu trebuie
să primească UserId/TenantId ca parametru de la apelant, niciodată — indiferent cât
de "evident" pare că apelantul îl are deja la îndemână. Orice parametru de genul ăsta
e o invitație la exact acest bug.

## 6. `@rendermode InteractiveServer` nu funcționează pentru pagini `[AllowAnonymous]`

**Bug găsit (pasul de invitații, testare manuală):** pe `/invitatie/accepta` (singura
pagină din aplicație accesibilă unui vizitator neautentificat), formularul de setare
a parolei arăta mereu erorile "Parola e obligatorie" / "Confirmarea parolei e
obligatorie", indiferent ce se completa în câmpuri.

**Cauza:** pagina avea `@rendermode InteractiveServer`, care are nevoie de un circuit
SignalR live (endpoint intern `/_blazor`). Dar `FallbackPolicy` din `Program.cs`
(`RequireAuthenticatedUser()`) se aplică implicit oricărui endpoint care nu e exceptat
explicit — iar `/_blazor` nu era exceptat (spre deosebire de fișierele statice, vezi
decizia #3). Un vizitator neautentificat nu putea deci niciodată stabili un circuit
interactiv, pe nicio pagină din aplicație. Fără circuit, `EditForm` cade pe mecanismul
de POST static "unified dispatch" (vezi decizia #4) — dar componenta reconstruită la
acel POST pornea cu un model complet nou, gol, pentru că nu foloseam
`[SupplyParameterFromForm]` (presupunerea greșită: "InteractiveServer nu are nevoie
de el", adevărat doar când circuitul chiar reușește să se conecteze). Rezultat: orice
valoare tastată se pierdea, garantat, de fiecare dată — nu era o cursă (race), ci un
eșec sistematic pentru orice utilizator neautentificat.

**De ce a "mers" la primul test manual:** browserul avea o sesiune încă autentificată
dintr-un test anterior (ca `TenantAdmin`), deci circuitul se conecta normal și
mascase bug-ul. Un invitat real, niciodată autentificat, l-ar fi lovit de fiecare dată.

**Fix:** `/invitatie/accepta` a fost adusă la același model ca `Login.razor` — singura
altă pagină `[AllowAnonymous]` din aplicație — fără `@rendermode` (randare statică
server-side), `[SupplyParameterFromForm]` pe modelul de input, `EditForm` cu
`method="post"` și validare manuală (`editContext.Validate()`) în handler-ul de submit.

**Regulă generală, de reținut:** orice pagină `[AllowAnonymous]` care are nevoie de
un formular NU trebuie să folosească `@rendermode InteractiveServer` (sau alt mod
interactiv), decât dacă endpoint-ul `/_blazor` e exceptat explicit de la
`FallbackPolicy`. Modelul sigur, deja validat în acest proiect, e cel din
`Login.razor`: randare statică + POST real + `[SupplyParameterFromForm]`.
