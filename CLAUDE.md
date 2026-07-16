# Proiect de Diplomă — Aplicație suport pentru managementul etapelor proiectelor

## Context academic
- Universitatea Națională de Știință și Tehnologie POLITEHNICA București
- Facultatea de Electronică, Telecomunicații și Tehnologia Informației
- Program de studiu: INF
- Student: Roșca N. Dumitru, grupa 444A

## Descrierea temei
Aplicație web pentru managementul etapelor proiectelor, cu următoarele componente funcționale:
- Modul de gestionare proiecte, taskuri și dependențe între taskuri
- Diagrame Gantt
- Gestionare resurse și costuri
- Calendar și sistem de alerte
- Dashboard cu grafice (rapoarte vizuale asupra stării proiectelor)
- Autentificare și autorizare (control acces pe roluri)
- Soluție **multiuser / multitenant** — mai multe organizații (tenanti) folosesc aceeași aplicație, cu izolarea completă a datelor între ele

## Contribuția originală
Proiectarea și implementarea unei aplicații cu **arhitectură multinivel** pentru managementul etapelor proiectelor software, incluzând mecanismul de securizare multiuser/multitenant al accesului la proiecte.

## Arhitectură impusă (obligatorie — nu se schimbă fără acordul coordonatorului)

| Nivel | Tehnologie |
|---|---|
| Interfață utilizator | Blazor + Razor + Bootstrap |
| Componentă server | .NET Core |
| Persistență date | Microsoft SQL Server (bază de date relațională) |

## Reguli pentru Claude Code în acest proiect

1. **Respectă strict stack-ul de mai sus.** Nu propune React, Node.js, PostgreSQL, MongoDB sau alte alternative — cerința profesorului este fixă.
2. **Arhitectură pe niveluri (layers)** — separă clar:
   - `Presentation` (Blazor components / Razor pages)
   - `Application` / `Business Logic` (servicii, use-case-uri)
   - `Data Access` (Entity Framework Core + SQL Server)
   - `Domain` (entități, modele)
3. **Multitenancy**: fiecare entitate relevantă (Proiect, Task, Resursă etc.) trebuie asociată unui `TenantId`. Toate interogările trebuie filtrate automat după tenant-ul utilizatorului curent — niciun tenant nu trebuie să poată vedea datele altui tenant.
4. **Autentificare/autorizare**: folosește ASP.NET Core Identity, cu roluri (ex: Admin organizație, Manager proiect, Membru echipă).
5. **Explică-mi pe scurt** ce faci la fiecare pas, ca la un începător — sunt la prima aplicație de acest fel.
6. **Progres incremental**: construim modul cu modul (ex: întâi autentificare + tenant, apoi CRUD proiecte, apoi taskuri, apoi Gantt, apoi dashboard), nu totul deodată.
7. **Cod comentat** minimal dar util, ca să pot explica ulterior codul la susținerea licenței.

## Ordinea recomandată de implementare
1. Setup proiect (soluție .NET cu proiectele: Web/Blazor, Application, Domain, Infrastructure/Data)
2. Model de date + migrații Entity Framework Core (Proiect, Task, Resursă, User, Tenant)
3. Autentificare + autorizare + izolare multitenant
4. CRUD proiecte și taskuri, inclusiv dependențe între taskuri
5. Diagramă Gantt (vizualizare)
6. Resurse și costuri
7. Calendar și alerte
8. Dashboard cu grafice
9. Polish UI (folosind skill-ul Impeccable) și testare finală
