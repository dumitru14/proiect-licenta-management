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

## 7. Job-ul de fundal de alerte (`AlertaBackgroundJob`) NU poate folosi `ICurrentUserContext`

**Context:** generarea alertelor (termen apropiat/depășit, buget depășit) a fost mutată
dintr-un calcul "la cerere" (la vizitarea paginii `/alerte`) într-un `IHostedService`
(`AlertaBackgroundJob`) cu `PeriodicTimer`, care rulează automat la interval fix
(implicit 15 minute, configurabil din `appsettings.json`, cheia `AlerteJob:IntervalMinute`)
cât timp aplicația e pornită.

**Problema:** toate celelalte servicii din Infrastructure (`ProiectService`,
`AlertaService` etc.) citesc tenantul/userul curent din `ICurrentUserContext`, care la
rândul lui citește din `AuthenticationStateProvider` — populat dintr-un circuit Blazor
autentificat (vezi interfața `ICurrentUserContext`). Un `IHostedService` rulează în
fundal, fără nicio cerere HTTP și fără niciun circuit — nu există "userul curent", pentru
că nu există niciun user conectat la momentul respectiv. Job-ul trebuie oricum să
proceseze **toți tenanții deodată** (nu unul singur), deci conceptul de "tenant curent"
nici nu se aplică.

**Fix:** `IAlertaGenerationService` (motorul efectiv de generare, extras din
`AlertaService`) NU primește `ICurrentUserContext` ca dependință și nu îl folosește
deloc. Toate interogările lui folosesc explicit `.IgnoreQueryFilters()` — altfel filtrul
global de tenant (care citește `_currentUserContext.TenantId`, rămas `null` pentru că
nimeni nu a apelat `AsigureazaInitializareAsync()`) ar produce `WHERE TenantId = NULL`,
adică zero rânduri, pe orice tenant — exact bug-ul din decizia #2, dar de data asta
lovit sistematic, la fiecare rulare a job-ului, nu doar la login. Fiindcă filtrul
combinat e și de soft-delete (`SetSoftDeleteAndTenantFilter`), `IgnoreQueryFilters()`
dezactivează ambele condiții deodată — de-aici, fiecare interogare din
`AlertaGenerationService` re-adaugă manual `!EsteSters`, ca să nu proceseze rânduri
șterse logic.

**Regulă generală, de reținut:** orice cod care rulează în afara unui circuit Blazor
autentificat (job-uri de fundal, task-uri programate, orice `IHostedService`) NU trebuie
să depindă de `ICurrentUserContext` — dacă are nevoie de date din `AppDbContext`, trebuie
să folosească `.IgnoreQueryFilters()` explicit și să gestioneze singur, la nivel de
interogare, atât izolarea pe tenant (dacă e cazul), cât și excluderea rândurilor
soft-șterse (`!EsteSters`). `AlertaService` (folosit interactiv, din UI) rămâne
neschimbat la citire — doar generarea (`GenereazaAlerteAsync`) a fost mutată să delege
către `IAlertaGenerationService`, ca să nu existe două implementări divergente ale
acelorași reguli de alertare.

**De reținut și despre `PeriodicTimer`:** fiecare tick al job-ului își creează propriul
scope DI (`IServiceScopeFactory.CreateAsyncScope()`), pentru că `AppDbContext` e
`Scoped` — nu poate fi refolosit între rulări succesive sau ținut viu pe toată durata
aplicației. Prima rulare se face imediat la pornirea `IHostedService` (înainte de primul
tick al timer-ului), ca alertele să fie vizibile din start, nu doar după ce trece un
interval întreg — util mai ales la demo.

## 8. `NavMenu` nu poate folosi `AppDbContext`-ul circuitului — `IDbContextFactory` pt. citiri din layout

**Bug găsit (badge-ul de alerte necitite, testare manuală):** la deschiderea paginii
`/alerte`, aplicația arunca `InvalidOperationException: A second operation was started
on this context instance before a previous operation completed` — crash complet al
paginii, nu doar un badge greșit.

**Cauza:** `AppDbContext` e înregistrat `Scoped`, iar în Blazor Server un scope DI ține
cât un întreg circuit (o sesiune de browser conectată), nu cât o componentă — deci
`NavMenu` și pagina curentă (`Alerte/Index`, în acest caz) primesc, prin injectare de
dependințe, **aceeași instanță** de `AppDbContext`. Când am conectat badge-ul
(`NavMenu.IncarcaNumarAlerteAsync()`, apelat din `OnInitializedAsync` și din
`OnLocationChanged`), am creat primul caz din aplicație în care DOUĂ componente diferite
din același circuit fac interogări pe DB în paralel: la navigare, `NavMenu` pornea
`AlertaService.GetNumarNecititeAsync()` exact când `Alerte/Index.OnInitializedAsync()`
pornea `AlertaService.GenereazaAlerteAsync()` — ambele pe același `_context`. EF Core
interzice explicit asta (`ConcurrencyDetector`), indiferent dacă e vorba de fire de
execuție diferite sau doar de operații async întrețesute pe același
`SynchronizationContext` (cazul de-aici) — un `await` care nu s-a terminat încă, plus un
alt `await` pornit între timp pe aceeași instanță, e mereu interzis.

**Prima încercare de fix (greșită):** înlocuirea `AddDbContext<AppDbContext>()` cu
`AddDbContextFactory<AppDbContext>()` în `Program.cs`, plus `AlertaService.GetNumarNecititeAsync()`
folosind `IDbContextFactory<AppDbContext>.CreateDbContextAsync()`. Presupunerea (greșită):
`AddDbContextFactory` ar continua să înregistreze și `AppDbContext` ca serviciu scoped,
injectabil direct, neschimbat pentru restul aplicației. **Nu e adevărat** — la pornire,
aplicația a picat imediat cu `InvalidOperationException: Cannot resolve scoped service
'ICurrentUserContext' from root provider`: fabrica EF Core creează contextele folosind
un provider capturat la înregistrare (efectiv root), nu scope-ul din care e apelată, deci
nu poate rezolva dependința scoped `ICurrentUserContext` a lui `AppDbContext`. Am revenit
la `AddDbContext<AppDbContext>()`, neschimbat.

**Fix real:** `AlertaService` primește acum `IServiceScopeFactory` (exact ca
`AlertaBackgroundJob`, decizia #7) — `GetNumarNecititeAsync()` își creează propriul
scope DI (`_scopeFactory.CreateAsyncScope()`) și cere din el un `AppDbContext` separat
(`scope.ServiceProvider.GetRequiredService<AppDbContext>()`), nu `_context` (cel al
circuitului). Un scope nou înseamnă și un `ICurrentUserContext` nou, neinițializat
(pentru că nu apelăm `AsigureazaInitializareAsync()` pe el) — deci filtrul global de
tenant ar întoarce mereu 0 rânduri; de-aia interogarea folosește `.IgnoreQueryFilters()`
și filtrează explicit după `userId`-ul deja cunoscut (citit din `ICurrentUserContext`-ul
CORECT, cel al circuitului, înainte de a crea scope-ul nou).

**Regulă generală, de reținut:** orice serviciu ale cărui metode pot fi apelate din
DOUĂ componente diferite ale aceluiași circuit (ex: și dintr-un layout persistent, ca
`NavMenu`/`MainLayout`, și dintr-o pagină) NU trebuie să folosească `AppDbContext`-ul
injectat direct (scoped pe circuit) pentru acea metodă — riscă coliziune cu orice altă
interogare pornită de altă componentă în același moment. Soluția e `IServiceScopeFactory`
(nu `IDbContextFactory` — vezi mai sus de ce), exact ca la job-ul de fundal (decizia #7):
practic, orice cod care NU e garantat că rulează singur, secvențial, ca "stăpânul" unic
al `_context`-ului circuitului, ar trebui să-și ceară propriul scope, cu propriul
`AppDbContext`.

## 9. `<select value="@x" @onchange="...">` nu revine vizual la valoarea corectă după o operație respinsă de server

**Bug găsit (pagina "Membri echipă", testare manuală):** la editarea echipei unui
proiect, am adăugat o gardă care blochează schimbarea rolului singurului `Owner` (ca
proiectul să nu rămână fără niciun Owner). Testat live: la încercarea de schimbare,
mesajul de eroare apărea corect ("Nu poți schimba rolul singurului Owner al
proiectului.") — dar dropdown-ul de rol rămânea vizual pe valoarea greșită (aleasă de
user), deși în baza de date rolul nu se schimbase deloc (verificat direct cu SQL).
Un user real ar fi putut crede eronat că schimbarea a reușit.

**Cauza:** `<select>`-ul era legat printr-un `value="@m.Rol"` (atribut, o singură
direcție) + `@onchange="e => SchimbaRol(...)"` — nu `@bind`/`@bind-value`. Când
serverul respinge schimbarea, `m.Rol` revine la valoarea originală după reîncărcarea
listei, iar noua randare încearcă din nou `value="Owner"` — dar Blazor compară noua
valoare cu **ultima valoare pe care el însuși a randat-o** ("Owner", de dinainte de
click-ul userului), le găsește identice și **nu retrimite atributul `value` către DOM**.
Browserul, între timp, își schimbase deja `.value` la interacțiunea userului (asta a
declanșat `onchange`-ul), independent de urmărirea internă a lui Blazor — cele două
rămân desincronizate, iar select-ul afișează vizual alegerea respinsă la nesfârșit,
până la următoarea navigare/reîncărcare completă a paginii.

**Fix:** `@key="(m.RolProiectId, echipaVersiune)"` pe `<tr>`-ul care conține select-ul,
unde `echipaVersiune` e un contor incrementat la fiecare reîncărcare a listei de
membri. Un `@key` diferit îi spune lui Blazor să **arunce elementul DOM vechi și să
creeze unul nou**, în loc să facă diff pe cel existent — elementul nou pornește curat,
cu `value` setat corect de la zero, indiferent ce făcuse userul pe cel vechi.

**Regulă generală, de reținut:** orice `<select>` (sau alt element) legat printr-un
`value="@x"` unidirecțional + handler custom de eveniment (nu `@bind`), care poate
rămâne pe ecran cu aceeași valoare "din perspectiva Blazor" chiar și după o operație
respinsă de server, riscă exact acest bug. Dacă operația poate eșua și trebuie ca UI-ul
să revină clar la starea reală, cea mai sigură reparație e un `@key` care se schimbă
la fiecare reîncărcare a datelor — nu doar „speranța" că Blazor va re-randa atributul.

## 10. `PlatformOwner`: `ApplicationUser.TenantId` devine `Guid?`, nu un tenant-sentinelă fals

**Context:** rolul `PlatformOwner` (contribuția pt. administrarea platformei, deasupra
tuturor tenanților) are nevoie de un cont care nu aparține niciunui tenant existent.
Două variante posibile: (a) `ApplicationUser.TenantId` devine `Guid?`, cu `null` pentru
acest cont, sau (b) un `Tenant` fals de tip "Platformă", căruia i-ar fi atribuit contul.

**Decizie:** varianta (a) — `TenantId` nulabil.

**De ce se potrivește exact acestui model:** decizia #2 de mai sus stabilise deja
regula "orice entitate care trebuie găsită ÎNAINTE ca tenantul să fie cunoscut nu
trebuie să implementeze `ITenantEntity`" pentru `ApplicationUser`/`Invitation` la
login. `PlatformOwner` e aceeași observație, dusă un pas mai departe: nu doar că
tenantul "nu e încă cunoscut" la un moment dat (ca la login), ci nu există niciodată
pentru acest cont. `ICurrentUserContext.TenantId` era deja `Guid?` de la început, cu
un caz real deja tratat în cod (`GlobalSearchService`, `if (TenantId is null) return`)
— singurul lucru care lipsea era o sursă legitimă pentru acel `null`. Cu `TenantId =
null`, filtrul global (`e.TenantId == _currentUserContext.TenantId`) devine, pentru
orice entitate `ITenantEntity`, `WHERE TenantId = NULL` — SQL nu potrivește asta cu
nicio coloană `TenantId` nenulă, deci PlatformOwner nu vede date de tenant **structural**,
nu pentru că i s-a ascuns un buton din UI.

**De ce varianta (b), tenant-sentinelă, a fost respinsă:** ar fi contrazis chiar
comentariul de pe `Tenant` ("organizația care folosește aplicația" — PlatformOwner nu
e o organizație client), ar fi trebuit exclusă manual din orice listare/numărare de
tenanți (inclusiv din pagina `/admin/tenanti` construită special pt. asta — mai multă
excepție specială, nu mai puțină), și ar fi lăsat un `TenantId` viu, de care s-ar fi
putut agăța din greșeală rânduri `ITenantEntity` reale (un `Proiect` creat greșit pe
tenantul "Platformă" ar fi trecut de filtrul global ca fiind valid). Cu `null`, acest
gen de greșeală e imposibil structural.

**Impact mecanic:** singura schimbare reală necesară în afara tipului propriu-zis a
fost `AppUserClaimsPrincipalFactory` — claim-ul `tenant_id` se adaugă acum doar dacă
`user.TenantId.HasValue`; pentru PlatformOwner pur și simplu nu se adaugă, iar
`ICurrentUserContext.TenantId` rămâne `null` prin același `Guid.TryParse` deja existent
în `CurrentUserContext`. Restul codului care citește `ApplicationUser.TenantId` era deja
fie o comparație (`u.TenantId == tenantId`, validă și pt. `Guid?`), fie o atribuire
dintr-un `TenantId` deja rezolvat, nenulabil, al altei entități — fără nicio schimbare.

**Regulă generală, de reținut:** când o entitate are nevoie legitimă de "fără tenant"
(nu temporar, ca la login, ci permanent, ca un cont de platformă), varianta corectă e
`Guid?` pe coloana `TenantId`, nu un rând fals în tabela părinte. Un `null` explicit e
mai sigur decât un ID valid dar fals: nu poate fi confundat, din greșeală, cu un tenant
real de nicio interogare existentă sau viitoare.
