# Stare curentă a proiectului

> Document generat prin inspecția directă a codului din repo (nu din istoricul de
> conversație). Reflectă starea de pe branch-ul `master`, commit `b5f3028`.
> Rol: hartă tehnică exactă a aplicației, utilă la pregătirea susținerii licenței.

---

## 1. Arhitectură și structură de foldere

Soluția are 4 proiecte .NET 10 (fără fișier `.sln` la rădăcină — proiectele se
deschid direct din `src/`/`tests/`), cu dependințe strict într-un singur sens
(`Web` → `Infrastructure` → `Application` → `Domain`):

| Proiect | Rol | Dependințe (ProjectReference) | Pachete NuGet cheie |
|---|---|---|---|
| `ProiectLicenta.Domain` | Entități, enum-uri, interfețe de marcaj | — | `Microsoft.Extensions.Identity.Stores` (doar `IdentityUser<TKey>` etc., fără EF Core — vezi §4 decizii) |
| `ProiectLicenta.Application` | DTO-uri, interfețe de servicii, politici de autorizare | Domain | `Microsoft.AspNetCore.Authorization` |
| `ProiectLicenta.Infrastructure` | EF Core, implementări de servicii, job-uri de fundal, handler de autorizare | Domain, Application | `Microsoft.EntityFrameworkCore.SqlServer`, `Microsoft.AspNetCore.Identity.EntityFrameworkCore`, `QuestPDF 2025.7.0`, `Microsoft.Extensions.Hosting.Abstractions` |
| `ProiectLicenta.Web` | Blazor Web App (Interactive Server), pagini, layout, JS interop | Domain, Application, Infrastructure | `CsvHelper 33.1.0` |

`tests/ProiectLicenta.Tests` (xUnit) conține un singur fișier de teste momentan
(vezi §6).

### Structură de foldere pe proiect (2–3 niveluri)

**`ProiectLicenta.Domain`**
```
Common/       BaseEntity, ITenantEntity, ISoftDeletable, EnumEticheteExtensions
Constants/    RoluriGlobale, ClaimTipuri
Entities/     Tenant, ApplicationUser, Proiect, TaskItem, TaskDependency, Resursa,
              TaskResursa, WorkLog, CheltuialaProiect, EvenimentCalendar, Alerta,
              RolProiect, TaskComment, TaskAttachment, Tag, TaskTag, AuditLog,
              Invitation
Enums/        StatusProiect, StatusTask, Prioritate, RolProiectTip, TipResursa,
              CategorieCheltuiala, TipEvenimentCalendar, TipDependentaTask,
              TipAlerta, StatusInvitatie, TipActiuneAudit
```

**`ProiectLicenta.Application`** (organizat pe modul funcțional, nu pe tip de fișier)
```
Authorization/   PoliticiAutorizare, RolProiectRequirement
Common/Interfaces/  ICurrentUserContext
Proiecte/ Taskuri/ Resurse/ Costuri/ Calendar/ Alerte/ Invitatii/ Utilizatori/
Dashboard/ Cautare/
  → fiecare folder: DTO-uri (…Dto, …FormDto) + interfața de serviciu I…Service
```

**`ProiectLicenta.Infrastructure`**
```
Authorization/    RolProiectAuthorizationHandler
BackgroundJobs/   AlertaBackgroundJob
Data/
  Configurations/   17 clase IEntityTypeConfiguration<T> (una per entitate business)
  Migrations/       4 migrații EF Core
  AppDbContext.cs, DbSeeder.cs
Identity/         AppUserClaimsPrincipalFactory
Services/         14 implementări (ProiectService, TaskItemService, ResursaService,
                   CheltuialaService, EvenimentCalendarService, AlertaService,
                   AlertaGenerationService, AlertaNotifier, InvitationService,
                   TaskCommentService, WorkLogService, UserDirectoryService,
                   UserThemeService, GlobalSearchService, DashboardService)
```

**`ProiectLicenta.Web`**
```
Components/
  Account/        Pages/Login.razor, Pages/AccessDenied.razor, Shared/RedirectToLogin,
                   IdentityRedirectManager, IdentityRevalidatingAuthenticationStateProvider,
                   IdentityComponentsEndpointRouteBuilderExtensions
  Common/         OraSelector.razor, DataRoHelper.cs
  Layout/         MainLayout, NavMenu, AlertaToastHost, CautareGlobala, ReconnectModal
  Pages/          Home, Counter, Weather, Error, NotFound,
                   Proiecte/ (Index, Creeaza, Editeaza, Detalii, Board, Gantt, Costuri,
                              Taskuri/Creeaza, Taskuri/Editeaza)
                   Resurse/ (Index, Creeaza, Editeaza)
                   Calendar/ (Index, Creeaza, Editeaza)
                   Alerte/ (Index)
                   Invitatii/ (Index, Creeaza, Accepta)
  App.razor, Routes.razor, _Imports.razor
Services/         CurrentUserContext.cs (implementarea Web a ICurrentUserContext)
wwwroot/
  css/app.css (+ .razor.css per componentă — CSS isolation)
  js/          gantt-interop.js, dashboard-interop.js
  lib/         bootstrap, apexcharts, frappe-gantt (vendorizate local, nu CDN)
Program.cs
```

---

## 2. Entități de domeniu

Toate entitățile de business moștenesc `BaseEntity` (`Id: Guid`, `CreatedAt`,
`CreatedBy`, `UpdatedAt`, `ModifiedBy`, `RowVersion` — concurency token SQL Server
`rowversion`, `EsteSters`) și implementează `ISoftDeletable`. Majoritatea implementează
și `ITenantEntity` (`TenantId: Guid`) — excepțiile sunt `ApplicationUser` și
`Invitation` (motivul e o decizie arhitecturală explicită, vezi §4).

| Entitate | Proprietăți principale | Relații |
|---|---|---|
| `Tenant` | Nume, Slug, EsteActiv | 1→* `ApplicationUser`, 1→* `Proiect` |
| `ApplicationUser : IdentityUser<Guid>` | TenantId, Nume, Prenume, EsteActiv, TemaPreferata, UltimaAutentificare | *→1 `Tenant` (FK simplu, fără filtru global) |
| `Invitation` | Email, Prenume, Nume, RolGlobal, Token (unic), Status, DataExpirare, ProiectId?, RolProiect? | *→1 `Tenant`, *→0..1 `Proiect` |
| `Proiect` | Nume, Descriere, DataInceput, DataFinalizarePlanificata, DataFinalizareReala?, Status, FinalizatAutomat, Prioritate, BugetPlanificat | *→1 `Tenant`; 1→* `TaskItem`, `RolProiect`, `CheltuialaProiect`, `EvenimentCalendar` |
| `TaskItem` | Titlu, Descriere, DataInceput, DataScadenta, DataFinalizareReala?, Status, Prioritate, ProcentFinalizare (0-100), EsteMilestone, OreEstimate?, AsignatUtilizatorId?, ParentTaskId? (subtask) | *→1 `Proiect`; auto-referință `ParentTask`/`Subtaskuri`; *→0..1 `ApplicationUser` (asignat); 1→* `TaskDependency` (ambele capete), `TaskResursa`, `WorkLog`, `TaskComment`, `TaskAttachment`, `TaskTag` |
| `TaskDependency` | PredecesorTaskId, SuccesorTaskId, TipDependenta (enum), IntarziereZile (poate fi negativ) | *→1 `TaskItem` (Predecesor), *→1 `TaskItem` (Succesor) |
| `Resursa` | Nume, Tip (enum), CostPerUnitate, UnitateMasura, UtilizatorId?, EsteActiva | *→0..1 `ApplicationUser`; 1→* `TaskResursa` |
| `TaskResursa` (join Task↔Resursa) | CantitateAlocata, CostEstimat | *→1 `TaskItem`, *→1 `Resursa` |
| `WorkLog` | Data, OreLucrate, Descriere? | *→1 `TaskItem`, *→1 `ApplicationUser` |
| `CheltuialaProiect` | Descriere, Suma, DataCheltuiala, Categorie (enum) | *→1 `Proiect`, *→0..1 `TaskItem` |
| `EvenimentCalendar` | Titlu, Descriere?, DataInceput, DataSfarsit, EsteToataZiua, TipEveniment (enum) | *→0..1 `Proiect` (null = eveniment la nivel de tenant) |
| `Alerta` | Mesaj, TipAlerta (enum), EsteCitita, DataDeclansare | *→1 `ApplicationUser`, *→0..1 `Proiect`, *→0..1 `TaskItem` |
| `RolProiect` | Rol (enum `RolProiectTip`: Owner/Contributor/Viewer) | *→1 `Proiect`, *→1 `ApplicationUser` — **tabela citită de handler-ul de autorizare custom** |
| `TaskComment` | Continut | *→1 `TaskItem`, *→1 `ApplicationUser` |
| `TaskAttachment` | NumeFisier, CaleStocare, TipContent, DimensiuneBytes, IncarcatDe | *→1 `TaskItem`, *→1 `ApplicationUser` |
| `Tag` / `TaskTag` | Nume, Culoare (hex) | join many-to-many Task↔Tag |
| `AuditLog` | EntitateTip, EntitateId, Actiune (enum), Detalii? (JSON) | *→0..1 `ApplicationUser` — **entitate definită, dar neconectată la niciun flux de scriere efectiv (vezi §5)** |

### Diagramă textuală a relațiilor

```
Tenant 1───* ApplicationUser
Tenant 1───* Proiect
Tenant 1───* Invitation (FK, fără navigare inversă pe Tenant.Invitatii)

Proiect 1───* TaskItem
Proiect 1───* RolProiect *───1 ApplicationUser      (matrice de acces per-proiect)
Proiect 1───* CheltuialaProiect
Proiect 1───* EvenimentCalendar (opțional, poate fi null=Proiect)

TaskItem 1───* TaskItem            (ParentTask / Subtaskuri, auto-referință)
TaskItem *───* TaskItem            (prin TaskDependency: Predecesor / Succesor)
TaskItem 1───* TaskResursa *───1 Resursa
TaskItem 1───* WorkLog *───1 ApplicationUser
TaskItem 1───* TaskComment *───1 ApplicationUser
TaskItem 1───* TaskAttachment *───1 ApplicationUser
TaskItem *───* Tag                 (prin TaskTag)
TaskItem 1───* CheltuialaProiect   (opțional, o cheltuială poate/nu ține de un task)

ApplicationUser 1───* Alerta
ApplicationUser 1───* Resursa      (opțional, resursă de tip Umana legată de un user)
```

---

## 3. Sitemap / route-uri

Toate rutele, cu excepția celor marcate `[AllowAnonymous]`, cad sub
`SetFallbackPolicy(RequireAuthenticatedUser())` din `Program.cs`. Accesul pe
proiect (Viewer/Contributor/Owner) e verificat programatic în `OnInitializedAsync`
al fiecărei pagini (`AuthorizationService.AuthorizeAsync(user, ProiectId, policy)`),
nu prin `@attribute [Authorize(Policy=...)]` — pentru că politica are nevoie de
`ProiectId`-ul din rută ca resursă (`IAuthorizationRequirement` cu `TResource`).

```
/                                          Dashboard (Home.razor) — autentificat, orice rol global
/counter, /weather                         Pagini template implicite Blazor, nefolosite funcțional
/Account/Login                             [AllowAnonymous] — autentificare
/Account/AccessDenied                      [AllowAnonymous]
/invitatie/accepta?Token=...               [AllowAnonymous] — acceptare invitație + creare cont

/proiecte                                  Listă proiecte accesibile userului curent (orice rol)
/proiecte/nou                              [Authorize(Roles="TenantAdmin,ProjectManager")] — creare proiect
/proiecte/{ProiectId}                      Detalii proiect: taskuri (filtrare/sortare/export CSV) + echipă (doar Owner)
/proiecte/{ProiectId}/editeaza             Editare proiect — acces implicit doar dacă RolCurent==Owner (verificat în UI)
/proiecte/{ProiectId}/board                Board Kanban (drag&drop status) — necesită orice rol pt. vizualizare, Contributor+ pt. mutare
/proiecte/{ProiectId}/gantt                Diagramă Gantt interactivă (Frappe Gantt) — idem
/proiecte/{ProiectId}/costuri              Buget, cheltuieli, ore estimate vs. lucrate — idem
/proiecte/{ProiectId}/taskuri/nou          Contributor+ — creare task
/proiecte/{ProiectId}/taskuri/{TaskId}     Editare task + dependențe + resurse alocate + work log + comentarii — Viewer poate vedea, Contributor+ poate edita, Owner poate modera comentarii

/resurse                                   Listă resurse tenant
/resurse/nou                               [Authorize(Roles="TenantAdmin,ProjectManager")]
/resurse/{ResursaId}                       [Authorize(Roles="TenantAdmin,ProjectManager")] — editare

/calendar                                  Grid lunar (RO, săptămâna începe Luni) — autentificat
/calendar/nou                              Creare eveniment
/calendar/{EvenimentId}/editeaza           Editare eveniment

/alerte                                    Listă alerte proprii, generare la vizitare + buton "Reverifică"

/invitatii                                 [Authorize(Roles="TenantAdmin")] — listă invitații tenant
/invitatii/nou                             [Authorize(Roles="TenantAdmin")] — trimite invitație
```

---

## 4. Funcționalități implementate (pe module)

### Autentificare & autorizare

- **ASP.NET Core Identity** (`AddIdentityCore<ApplicationUser>` + `AddRoles<IdentityRole<Guid>>`
  + `AddEntityFrameworkStores<AppDbContext>`), fără flux de înregistrare publică —
  userii apar doar din `DbSeeder` sau din acceptarea unei invitații.
- **Roluri globale** (`RoluriGlobale`): `TenantAdmin`, `ProjectManager`, `TeamMember`
  — controlează acces la nivel de secțiune (`resurse/nou`, `proiecte/nou`,
  `/invitatii`), prin `[Authorize(Roles="...")]` / `<AuthorizeView Roles="...">`.
- **Roluri per-proiect** (`RolProiectTip`: `Owner=0 < Contributor=1 < Viewer=2`,
  valoare mai mică = privilegiu mai mare) — contribuția originală a lucrării.
  Handler custom `RolProiectAuthorizationHandler : AuthorizationHandler<RolProiectRequirement, Guid>`
  (`ProiectLicenta.Infrastructure/Authorization/`) primește `ProiectId` ca resursă
  (`Guid`), citește claim-ul `NameIdentifier`, caută rândul din `RoluriProiect`
  și cere `rolProiect.Rol <= requirement.RolMinimNecesar`. Politicile sunt
  înregistrate în `Program.cs` prin `AddAuthorizationBuilder().AddPolicy(...)`
  cu 3 nume constante (`PoliticiAutorizare.ProiectViewer/ProiectContributor/ProiectOwner`).
- Claim custom `tenant_id` (`ClaimTipuri.TenantId`) și `nume_afisat` adăugate la
  login prin `AppUserClaimsPrincipalFactory : UserClaimsPrincipalFactory<ApplicationUser, IdentityRole<Guid>>`.
- `ICurrentUserContext` (interfață în Application, implementare `CurrentUserContext`
  în `ProiectLicenta.Web/Services` — legată de `AuthenticationStateProvider`, nu
  poate sta în Infrastructure) — instantaneu per-circuit al userului curent,
  auto-inițializare idempotentă (`AsigureazaInitializareAsync`), apelată explicit
  de fiecare metodă de serviciu înainte de orice interogare (nu se bazează pe
  ordinea de randare Blazor părinte→copil).

### Multitenancy

Filtrele globale EF Core sunt aplicate **prin reflecție**, în `AppDbContext.ApplyGlobalQueryFilters`,
peste toate `entityType`-urile modelului, în funcție de ce interfețe implementează:

```csharp
private void SetSoftDeleteAndTenantFilter<TEntity>(ModelBuilder builder)
    where TEntity : class, ISoftDeletable, ITenantEntity
{
    builder.Entity<TEntity>().HasQueryFilter(e => !e.EsteSters && e.TenantId == _currentUserContext.TenantId);
}
```
(variante separate `SetSoftDeleteFilter`/`SetTenantFilter` pentru entitățile care
implementează doar una din cele două interfețe). `_currentUserContext.TenantId`
e citit **la fiecare execuție a query-ului**, nu la construirea modelului — de-aceea
filtrul rămâne corect chiar dacă `AppDbContext` a fost instanțiat înainte ca
`ICurrentUserContext` să se populeze.

Entități filtrate automat (implementează `ITenantEntity`): `Proiect`, `TaskItem`,
`TaskDependency`, `Resursa`, `TaskResursa`, `WorkLog`, `CheltuialaProiect`,
`EvenimentCalendar`, `Alerta`, `RolProiect`, `TaskComment`, `TaskAttachment`,
`Tag`, `TaskTag`, `AuditLog`.

Entități **excluse deliberat**: `ApplicationUser` și `Invitation` — găsite
ÎNAINTE ca tenantul să fie cunoscut (login, acceptare invitație), filtrarea pe
`TenantId` se face manual, explicit, la fiecare interogare relevantă (`.Where(u => u.TenantId == tenantId)`).
Cod din afara unui circuit Blazor autentificat (`AlertaBackgroundJob`,
`AlertaGenerationService`, și metodele care creează propriul `IServiceScopeFactory`-scope
ca `GetNumarNecititeAsync`/`GlobalSearchService.CautaAsync`) folosește
`.IgnoreQueryFilters()` + filtrare manuală, pentru că `ICurrentUserContext`-ul
acelui scope nu e (și nu poate fi) inițializat.

### CRUD proiecte/taskuri, dependențe

- `ProiectService`/`TaskItemService` (Infrastructure) — CRUD complet + soft delete.
- Creatorul unui proiect devine automat `Owner` (`RolProiect`) — singura sursă de
  acces la un proiect e tabela `RoluriProiect`.
- Gestionare echipă (doar Owner): adăugare membru, schimbare rol, revocare —
  cu gardă explicită `ArRamaneFaraOwnerAsync` (nu poți schimba/elimina singurul Owner).
- **Dependențe între taskuri**: `TaskDependency` cu 4 tipuri standard
  (`FinishToStart`, `StartToStart`, `FinishToFinish`, `StartToFinish`) +
  `IntarziereZile` (lag, poate fi negativ = lead). Validare la adăugare
  (auto-dependență, duplicat), fără detectare de cicluri.
- **Automatizare finalizare proiect** (`TaskItemService.VerificaAutomatizareFinalizareAsync`,
  apelată după orice creare/schimbare de status de task): dacă toate taskurile
  unui proiect ajung `Finalizat`, proiectul trece automat la `StatusProiect.Finalizat`
  și `Proiect.FinalizatAutomat = true`. Simetric: dacă apare un task neterminat
  pe un proiect finalizat *automat*, proiectul revine la `InDesfasurare`. O
  finalizare manuală (din formular) șterge `FinalizatAutomat`, deci nu mai poate
  fi redeschisă automat.
- `%Finalizare` urmărește statusul (`DeFacut`=0, `InLucru`=50, `InRevizuire`=80,
  `Finalizat`=100), editabil manual doar când statusul e `Blocat`.

### Gantt

- Librărie **Frappe Gantt** (MIT, vendorizată local în `wwwroot/lib/frappe-gantt`,
  nu prin CDN), instanțiată prin JS interop (`wwwroot/js/gantt-interop.js`).
- `view_mode: 'Day'`, `view_mode_select: true`, `language: 'ro'`, `readonly_progress: true`
  (progresul nu se schimbă prin drag pe bară, doar din formular).
- **Drag** (mutare) și **resize** (durată) pe bare — `on_date_change` din Frappe
  declanșează un callback JS **debounced 400ms** (Frappe emite evenimentul la
  fiecare graniță de zi traversată în timpul unui singur drag, nu o dată la
  final), care apoi cheamă `[JSInvokable] Gantt.OnDateChangeAsync` prin
  `DotNetObjectReference`. Un `SemaphoreSlim(1,1)` server-side (`_blocareActualizare`)
  previne suprapunerea a două actualizări simultane pe același `AppDbContext` scoped.
- **Avertizări de dependență încălcată**: `Gantt.RecalculeazaAvertizari()` (client
  Blazor, nu server) verifică fiecare `TaskDependency` împotriva datelor curente
  ale celor două taskuri, pe baza tipului de dependență + `IntarziereZile`. Nu
  blochează mutarea — doar afișează un `alert-warning` cu mesaje și marchează
  bara cu o clasă CSS suplimentară (`-violare`); cerința explicită e "lasă
  utilizatorul să decidă".
- Viewer vede diagrama read-only (`readOnly = true` transmis la `init`, dedus din
  policy `ProiectContributor`).

### Board Kanban

- 5 coloane fixe = valorile `StatusTask` (`DeFacut`, `InLucru`, `InRevizuire`,
  `Finalizat`, `Blocat`). Nativ HTML5 drag-and-drop (`draggable`, `@ondragstart`,
  `@ondragover:preventDefault`, `@ondrop`), fără librărie JS externă.
- Filtre client-side: prioritate, asignat (inclusiv "Neasignat"), termen
  (întârziate / următoarele 7 zile).
- Mutarea unui card = `TaskItemService.ActualizeazaStatusAsync` (același efect ca
  schimbarea statusului din formular — actualizează și `%Finalizare` implicit).
- Reautorizare server-side (`poateEdita`, calculat din `AuthorizationService` la
  încărcare) — atributul `draggable` e doar indiciu vizual client, nu o garanție.

### Resurse/costuri, WorkLog

- `Resursa` (tip `Umana`/`Echipament`/`Material`), opțional legată de un
  `ApplicationUser`. CRUD restricționat la `TenantAdmin`/`ProjectManager`.
- `TaskResursa` (alocare resursă↔task): `CostEstimat = CantitateAlocata * Resursa.CostPerUnitate`,
  calculat la alocare (nu recalculat automat dacă `CostPerUnitate` se schimbă ulterior).
- `WorkLog` (ore lucrate efectiv, per user/task/dată) — separat de `OreEstimate`
  (planificat pe task).
- Pagina `/proiecte/{id}/costuri`: `CosturiSumarDto` agregă buget planificat,
  total cheltuit (`CheltuialaProiect`), total estimat resurse alocate, total ore
  estimate vs. total ore lucrate — 4 surse de date diferite, agregate live.

### Calendar + OraSelector

- Grid lunar randat server-side (tabel HTML, nu librărie JS de calendar),
  convenție românească (săptămâna începe Luni — `DayOfWeek.Sunday` tratat special
  pentru că `(int)DayOfWeek.Sunday == 0`).
- `EvenimentCalendar` opțional legat de un proiect (null = eveniment la nivel de
  tenant); 4 tipuri (`Sedinta`, `Termen`, `Milestone`, `Altele`).
- **`OraSelector.razor`** (`Components/Common/`) — componentă custom, două
  `<select>` (oră 00-23, minut 00-59) în loc de `<input type="time">` nativ.
  Motiv explicit în cod: `<input type="time">` e randat de browser cu formatul
  lui local (12h/24h), care nu poate fi forțat din server — deci pentru
  consistență cross-browser/cross-regiune, ora e afișată integral prin literali
  controlați de aplicație.

### Alerte

- Mecanism proactiv: `AlertaBackgroundJob : IHostedService, IAsyncDisposable`
  (`ProiectLicenta.Infrastructure/BackgroundJobs/`) — `PeriodicTimer`, interval
  configurabil din `appsettings.json` (`AlerteJob:IntervalMinute`, implicit **15
  minute**). Prima rulare e imediată la pornirea aplicației (nu așteaptă primul
  tick), utilă pentru demo.
- Fiecare tick creează un scope DI propriu (`IServiceScopeFactory.CreateAsyncScope()`)
  și rulează `IAlertaGenerationService.GenereazaAlerteAsync`, care **nu** depinde
  de `ICurrentUserContext` (nu există circuit Blazor în fundal) — scanează toți
  tenanții cu `.IgnoreQueryFilters()`.
- Două reguli de generare (`AlertaGenerationService`):
  1. **Termene** — taskuri neterminate, asignate, cu `DataScadenta` depășită
     (`TaskIntarziat`) sau în următoarele 7 zile (`TermenApropiat`).
  2. **Buget depășit** — pentru fiecare proiect unde `total cheltuieli > BugetPlanificat`,
     câte o alertă `BugetDepasit` per Owner al proiectului.
  Deduplicare: nu se generează a doua oară aceeași alertă pentru aceeași pereche
  (user, task, tip) / (user, proiect) pentru buget.
- **Notificare live** (fără SignalR/Hub custom — folosește direct circuitul
  Blazor Server): `IAlertaNotifier` (`AlertaNotifier`, `AddSingleton` — un singur
  registru pe tot procesul) ține un dicționar `userId → { abonamentId → callback }`
  (`ConcurrentDictionary` imbricat). `NavMenu` și `AlertaToastHost` se abonează
  în `OnInitializedAsync` (`Aboneaza`) și se dezabonează la `Dispose`. Când
  `AlertaGenerationService` salvează alerte noi, apelează `NotificaAsync` pentru
  fiecare user vizat — dacă are un circuit activ, primește instant: `NavMenu`
  incrementează badge-ul, `AlertaToastHost` afișează un toast (auto-dispariție
  după 7 secunde, `@key`-uite pe `Id`).
- `GetNumarNecititeAsync` (apelat din `NavMenu`, poate rula concurent cu
  DbContext-ul paginii curente) își creează propriul scope DI, la fel ca job-ul
  de fundal (vezi §4 Multitenancy).

### Invitații și onboarding

Flux (`InvitationService`, Infrastructure):
1. `TenantAdmin` creează o invitație (`/invitatii/nou`) — email, prenume/nume,
   rol global, opțional un proiect + rol pe proiect. Validări: user existent cu
   acel email în tenant, invitație pending deja existentă. `Token` = GUID
   `"N"`, valabilitate 7 zile (`ZileValabilitate`).
2. Link generat conține `?Token=...` → `/invitatie/accepta` (`[AllowAnonymous]`).
3. La deschidere, `GetByTokenAsync` caută invitația fără filtru de tenant (userul
   nu e autentificat), expiră automat dacă `DataExpirare` a trecut.
4. Utilizatorul setează parola (`EditForm` + `[SupplyParameterFromForm]`,
   validare manuală `editContext.Validate()` — **fără** `@rendermode InteractiveServer`,
   pattern identic cu `Login.razor`; motivul e documentat explicit în
   `decizii-arhitecturale.md` #6).
5. `AcceptAsync`: creează `ApplicationUser`, îl adaugă la rolul global din
   invitație, opțional adaugă un rând `RolProiect` dacă invitația avea proiect
   atașat, marchează invitația `Acceptata`.
6. Se face `SignOutAsync` explicit înainte de `SignInAsync` cu noul cont (evită
   cazul în care cel ce deschide linkul e deja autentificat cu alt cont).

### SignalR

**Nu există un Hub SignalR custom în aplicație.** Notificările live (badge alerte,
toast-uri) folosesc circuitul Blazor Server implicit (care intern rulează peste
SignalR, dar fără endpoint/Hub scris manual) plus mecanismul in-memory
`IAlertaNotifier` descris mai sus (pub/sub per proces, nu per conexiune SignalR
explicită).

### Export PDF

- `DashboardService.GenereazaRaportPdfAsync()` (Infrastructure), librăria
  **QuestPDF 2025.7.0** (licență `Community`, setată explicit în `Program.cs` —
  `QuestPDF.Settings.License = LicenseType.Community`, altfel aruncă excepție).
- Conținut: antet (nume tenant + dată generare), 4 stat tiles (proiecte active,
  taskuri deschise, taskuri întârziate, alerte necitite), două bare orizontale
  proporționale desenate manual în PDF (proiecte/taskuri după status — aceeași
  logică vizuală ca graficele ApexCharts de pe Dashboard, dar statice, fără JS),
  tabel buget pe proiect (cu % utilizat, roșu dacă depășit), tabel taskuri cu
  termen apropiat/întârziate, numerotare pagini în footer.
- Descărcare: bytes transmiși prin JS interop (`dashboardInterop.downloadFile`)
  către un `Blob` + link temporar `<a download>` (Blazor Server nu are acces la
  filesystem-ul clientului).

### Export CSV

- `Proiecte/Detalii.razor` — buton "Exportă CSV" pe lista de taskuri, folosind
  **CsvHelper 33.1.0**. Exportă exact lista curentă afișată (deja filtrată +
  sortată client-side de user), nu o interogare separată.
- `UTF8Encoding(true)` explicit (scrie BOM), altfel Excel interpretează greșit
  diacriticele ca ANSI/Windows-1252.

### Dashboard

- `Home.razor` (`/`), grafice **ApexCharts** (vendorizat local `wwwroot/lib/apexcharts`),
  randate prin `wwwroot/js/dashboard-interop.js`:
  - `renderStatusBarChart` — bar chart orizontal, distributed (o culoare per
    categorie), folosit de două ori: "Proiecte după status" și "Taskuri după status".
  - `renderBudgetRadial` — radial bar (gauge) cu gradient, "Buget utilizat"
    (roșu dacă >100%).
  - `countUp` — animație number count-up pe cele 4 stat tiles (proiecte active,
    taskuri deschise, taskuri întârziate, alerte necitite), easing ease-out-quart,
    respectă `prefers-reduced-motion`.
  - Mini-sparkline-uri SVG randate **server-side în C#** (nu ApexCharts) pentru
    "taskuri finalizate / zi" și "alerte generate / zi" pe ultimele 14 zile —
    pe date reale agregate în `DashboardService` (`DataFinalizareReala`/`DataDeclansare`
    grupate pe zi), nu simulate.
  - `animateFill` — bare de progres buget per proiect, animate cu `transform: scaleX`
    (compositor-only, evită layout thrash).
- Toate culorile de "chrome" (etichete, grid) sunt recalculate în JS din atributul
  `data-theme` de pe `<html>`, pentru că ApexCharts nu poate citi variabile CSS
  custom la runtime — de-aceea comutarea temă/dark-light (`NavMenu.ToggleTemaAsync`)
  face un `forceLoad: true` complet, nu doar comutare client-side.
- Filtrare interactivă (tab-uri per proiect) peste secțiunea "Buget pe proiect" și
  "Taskuri cu termen apropiat" — client-side, fără reload de date.

---

## 5. Ce nu e încă implementat / limitări cunoscute

- **`AuditLog`** — entitatea și configurația EF Core există, dar nu există niciun
  cod de producție care scrie efectiv rânduri în `JurnaleAudit`. `TipActiuneAudit`
  (Creare/Modificare/Ștergere/Autentificare) e definit, dar neutilizat.
- **`TaskAttachment`** — entitate + configurare EF completă, dar nu există niciun
  serviciu (`ITaskAttachmentService` nu există) sau UI de upload/download —
  funcționalitatea de atașamente pe task nu e conectată la nicio pagină.
- **`Tag`/`TaskTag`** — entități complete în model, dar nu există serviciu sau UI
  pentru gestionarea etichetelor pe taskuri.
- **Detectare cicluri în dependențe** — `TaskItemService.AddDependencyAsync`
  validează doar auto-dependență și duplicat; nu verifică dacă adăugarea unei
  dependențe creează un ciclu (A depinde de B, B depinde de A, indirect).
- **Recalcul `TaskResursa.CostEstimat`** — calculat o singură dată la alocare
  (`cantitate * CostPerUnitate`); dacă `Resursa.CostPerUnitate` se modifică
  ulterior, alocările existente nu se actualizează automat.
- **Fără flux de înregistrare publică** — singurele căi de a obține un cont sunt
  seed-ul de dezvoltare sau acceptarea unei invitații; nu există `/Account/Register`.
- **`DbSeeder`** rulează doar în `Development` (`app.Environment.IsDevelopment()`),
  gândit exclusiv pentru mediul de dezvoltare/demo, nu pentru producție.
- **Fără fișier `.sln`** la rădăcina soluției — proiectele sunt referențiate direct
  prin `.csproj`, fără un fișier de soluție Visual Studio generat/commit-uit.
- **Pagini template Blazor implicite** (`Counter.razor`, `Weather.razor`) rămase
  din scheletul inițial `dotnet new blazor`, nefolosite funcțional în aplicație.
- **Fără teste de integrare end-to-end** — singurul fișier de test acoperă un
  singur handler (vezi §6); nu există teste pentru servicii (`ProiectService`,
  `TaskItemService` etc.), pentru filtrul global de tenant direct pe `AppDbContext`,
  sau teste UI/bUnit pentru componentele Blazor.
- **Fără rate-limiting/audit pe generarea invitațiilor** sau pe alte acțiuni
  sensibile (revocare membru, ștergere proiect).

---

## 6. Teste și validări făcute

### Teste automate

`tests/ProiectLicenta.Tests/Authorization/RolProiectAuthorizationHandlerTests.cs`
(xUnit, EF Core InMemory) — 5 teste care verifică `RolProiectAuthorizationHandler`
izolat (fără hosting ASP.NET Core complet):

- `Owner_satisface_orice_rol_minim_necesar` — Owner trece toate cele 3 politici.
- `Contributor_nu_satisface_cerinta_de_Owner` — dar trece Contributor/Viewer.
- `Viewer_satisface_doar_cerinta_de_Viewer`.
- `Utilizator_fara_RolProiect_e_refuzat`.
- `Owner_dintr_un_alt_tenant_e_refuzat_desi_are_rol_pe_alt_tenant` — confirmă
  că filtrul global de `TenantId` din `AppDbContext` scoate rândul din
  `RoluriProiect` înainte ca handler-ul să-l vadă, chiar dacă `ProiectId`-ul
  "împrumutat" e valid pe alt tenant. Acesta e testul explicit de **izolare
  multitenant confirmată** la nivelul mecanismului de autorizare.

Nu există (încă) teste pentru servicii Infrastructure, pentru filtrele globale
EF Core direct pe entități de business, sau teste de UI.

### Testare manuală (documentată în `decizii-arhitecturale.md`)

Bug-uri găsite și reparate prin testare manuală, cu cauza + fix-ul înregistrate:

1. Login blocat de filtrul global de tenant (`ApplicationUser` implementa greșit
   `ITenantEntity`) — reparat, izolare confirmată ulterior prin testul automat de mai sus.
2. Fișiere statice (CSS/JS) blocate de `FallbackPolicy` pe pagina de login —
   reparat cu `MapStaticAssets().AllowAnonymous()`.
3. Submit de formular eșuat fără `FormName` unic pe `<EditForm>` — reparat pe
   toate cele 5+ formulare din aplicație.
4. Citire `UserId`/`TenantId` înainte de inițializare, din cauza presupunerii
   greșite despre ordinea `OnInitializedAsync` părinte→copil în Blazor —
   reparat prin auto-inițializare idempotentă + eliminarea parametrilor
   `userId`/`tenantId` din semnăturile serviciilor.
5. Formular de acceptare invitație care pierdea datele tastate, pentru vizitatori
   neautentificați, din cauza `@rendermode InteractiveServer` fără `/_blazor`
   exceptat de la `FallbackPolicy` — reparat prin trecerea la randare statică +
   `[SupplyParameterFromForm]`, testat manual explicit cu un utilizator "curat"
   (fără sesiune anterioară), nu doar cu un admin deja logat (care mascase bug-ul
   inițial).
6. Concurență pe `AppDbContext` scoped per circuit — `InvalidOperationException`
   la navigare pe `/alerte` din cauza `NavMenu` și paginii interogând simultan —
   reparat cu `IServiceScopeFactory` per-metodă pentru codul apelabil din layout
   persistent (`NavMenu`, `CautareGlobala`).
7. `<select>` de rol echipă rămas vizual pe valoarea respinsă de server (gardă
   "ultimul Owner") — verificat direct în baza de date (SQL) că rolul nu se
   schimbase, deși UI arăta altceva — reparat cu `@key` incremental pe rând.

Nu există un raport separat de testare de performanță, securitate (pen-testing)
sau accesibilitate — validările sunt cele documentate mai sus, făcute incremental
pe măsura implementării fiecărui modul.
