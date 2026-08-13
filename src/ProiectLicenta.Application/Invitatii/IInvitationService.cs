using ProiectLicenta.Application.Proiecte;

namespace ProiectLicenta.Application.Invitatii;

/// <summary>
/// Fluxul de invitații: un TenantAdmin invită un utilizator nou pe email, cu un rol
/// global și, opțional, un rol pe un proiect anume. Nu există serviciu de trimis
/// email-uri configurat — linkul de invitație (cu Token) e afișat direct în UI,
/// pentru ca admin-ul să-l trimită manual.
/// </summary>
public interface IInvitationService
{
    /// <summary>Toate invitațiile tenantului curent (vezi ICurrentUserContext), indiferent de status.</summary>
    Task<List<InvitationDto>> GetInvitatiiTenantCurentAsync();

    /// <summary>Proiectele tenantului curent, pt. dropdown-ul de atribuire rol per-proiect.</summary>
    Task<List<ProiectOptiuneDto>> GetProiecteTenantCurentAsync();

    /// <summary>Creează invitația. Eroare dacă există deja un cont sau o invitație în așteptare pe acel email.</summary>
    Task<(bool Succes, string? Token, string? Eroare)> CreateAsync(InvitationFormDto dto);

    /// <summary>
    /// Creează o invitație pentru un tenant explicit — folosită de PlatformOwner la
    /// înființarea unui tenant nou (PlatformOwner nu are tenant propriu, deci
    /// ICurrentUserContext.TenantId nu se poate folosi ca sursă, ca în CreateAsync).
    /// Verificarea de unicitate a emailului e GLOBALĂ (peste toți tenanții), nu scopată
    /// la un singur tenant ca în CreateAsync: UserName-ul Identity (= email, vezi
    /// DbSeeder/AcceptAsync) trebuie unic pe toată platforma, nu doar per tenant.
    /// </summary>
    Task<(bool Succes, string? Token, string? Eroare)> CreateForTenantAsync(Guid tenantId, InvitationFormDto dto);

    /// <summary>
    /// Creează o invitație din contextul unui proiect anume — apelabilă de orice
    /// utilizator care e Owner pe acel proiect (nu doar TenantAdmin). Verifică server-side
    /// că apelantul curent (din ICurrentUserContext) are într-adevăr rol de Owner în
    /// RolProiect pe proiectId; altfel întoarce eroare. Regula e recursivă în mod natural:
    /// orice utilizator care ajunge Owner pe proiect (prin acceptarea unei asemenea
    /// invitații, sau adăugat direct din "Membri echipă") poate, la rândul lui, invita
    /// alți membri pe același proiect.
    /// </summary>
    Task<(bool Succes, string? Token, string? Eroare)> CreateForProiectAsync(Guid proiectId, InvitationProiectFormDto dto);

    Task RevocaAsync(Guid invitationId);

    /// <summary>Null dacă tokenul nu există, invitația a expirat sau nu mai e în așteptare.</summary>
    Task<InvitationAcceptDto?> GetByTokenAsync(string token);

    /// <summary>Creează contul ApplicationUser, atribuie rolul global (și cel per-proiect, dacă a fost setat).</summary>
    Task<(bool Succes, string? Eroare)> AcceptAsync(string token, string parola);
}
