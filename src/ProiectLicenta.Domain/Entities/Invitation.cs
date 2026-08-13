using ProiectLicenta.Domain.Common;
using ProiectLicenta.Domain.Enums;

namespace ProiectLicenta.Domain.Entities;

/// <summary>
/// Invitație trimisă unui email pentru a se alătura unui tenant, cu un rol global predefinit.
///
/// Nu implementează ITenantEntity, din același motiv ca ApplicationUser: cel care
/// deschide linkul de invitație nu e autentificat și nu are încă niciun tenant
/// cunoscut, deci căutarea invitației după Token nu trebuie să depindă de filtrul
/// global de tenant (vezi decizii-arhitecturale.md).
/// </summary>
public class Invitation : BaseEntity
{
    public Guid TenantId { get; set; }
    public Tenant Tenant { get; set; } = null!;

    public string Email { get; set; } = string.Empty;

    public string Prenume { get; set; } = string.Empty;

    public string Nume { get; set; } = string.Empty;

    /// <summary>Rolul global (RoluriGlobale) atribuit la acceptarea invitației.</summary>
    public string RolGlobal { get; set; } = string.Empty;

    /// <summary>Token unic, folosit în linkul de invitație.</summary>
    public string Token { get; set; } = Guid.NewGuid().ToString("N");

    public StatusInvitatie Status { get; set; } = StatusInvitatie.Pending;

    public DateTime DataExpirare { get; set; }

    /// <summary>Atribuire opțională de rol pe un proiect anume, aplicată la acceptare (vezi RolProiect).</summary>
    public Guid? ProiectId { get; set; }
    public Proiect? Proiect { get; set; }

    public RolProiectTip? RolProiect { get; set; }

    /// <summary>
    /// True doar pt. invitația de "înființare tenant", creată de PlatformOwner pt. primul
    /// TenantAdmin al unui tenant nou (vezi IInvitationService.CreateForTenantAsync).
    /// Setat o singură dată, la creare — nu se derivă din rolul curent al lui CreatedBy,
    /// pentru că ar rămâne corect chiar dacă rolurile userului creator s-ar schimba
    /// ulterior. Pagina /invitatii a unui tenant exclude aceste invitații: au fost create
    /// DE PlatformOwner PENTRU tenant, nu de cineva DIN tenant către altcineva — a le
    /// afișa alături de invitațiile normale ar sugera greșit că un membru al tenantului
    /// a invitat pe altcineva.
    /// </summary>
    public bool EsteInvitatiePlatforma { get; set; }
}
