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

    Task RevocaAsync(Guid invitationId);

    /// <summary>Null dacă tokenul nu există, invitația a expirat sau nu mai e în așteptare.</summary>
    Task<InvitationAcceptDto?> GetByTokenAsync(string token);

    /// <summary>Creează contul ApplicationUser, atribuie rolul global (și cel per-proiect, dacă a fost setat).</summary>
    Task<(bool Succes, string? Eroare)> AcceptAsync(string token, string parola);
}
