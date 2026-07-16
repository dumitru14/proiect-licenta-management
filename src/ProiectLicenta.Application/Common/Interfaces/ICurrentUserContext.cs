namespace ProiectLicenta.Application.Common.Interfaces;

/// <summary>
/// Instantaneul utilizatorului curent (per circuit Blazor / per request), populat din
/// claim-urile principalului autentificat. AppDbContext citește TenantId de aici la
/// fiecare interogare, pentru filtrul global de izolare multitenant.
///
/// Nu citim direct din HttpContext în Infrastructure: într-un circuit Blazor Server
/// interactiv, HttpContext nu mai e garantat disponibil după randarea inițială (SSR
/// statică). Sursa corectă a identității în interactivitate este AuthenticationStateProvider.
///
/// <see cref="AsigureazaInitializareAsync"/> e idempotentă (se populează o singură dată
/// per scope) și TREBUIE apelată, cu await, înainte de a citi UserId/TenantId — de-asta
/// fiecare metodă din serviciile Infrastructure o apelează prima, înainte de orice
/// interogare pe AppDbContext. Nu ne bazăm pe ordinea de randare părinte→copil din Blazor
/// (MainLayout vs. pagină): nu e garantată, iar OnInitializedAsync-urile pot rula concurent.
/// </summary>
public interface ICurrentUserContext
{
    Guid? UserId { get; }

    Guid? TenantId { get; }

    bool EsteAutentificat { get; }

    Task AsigureazaInitializareAsync();
}
