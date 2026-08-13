using Microsoft.AspNetCore.Identity;
using ProiectLicenta.Domain.Common;

namespace ProiectLicenta.Domain.Entities;

/// <summary>
/// Utilizator ASP.NET Core Identity, extins cu apartenența la tenant.
///
/// Nu implementează ITenantEntity: la login, UserManager caută userul după email
/// ÎNAINTE să existe vreun tenant cunoscut (nimeni nu e autentificat încă), deci un
/// filtru global pe TenantId ar bloca exact interogarea care trebuie să găsească
/// userul (vezi decizii-arhitecturale.md). TenantId rămâne o coloană normală, iar
/// orice listare "userii tenantului X" se filtrează explicit, la locul interogării.
///
/// TenantId e nulabil din același motiv, dus un pas mai departe: contul unic
/// PlatformOwner (vezi RoluriGlobale.PlatformOwner) nu aparține niciunui tenant, nu
/// doar temporar (ca la login), ci structural. Cu TenantId = null, orice interogare
/// pe o entitate ITenantEntity ("TenantId == currentUserContext.TenantId") devine
/// "WHERE TenantId = NULL", pe care SQL nu-l potrivește niciodată — PlatformOwner nu
/// vede date de tenant prin construcție, nu printr-o verificare de permisiune
/// separată (vezi decizii-arhitecturale.md, decizia despre PlatformOwner).
/// </summary>
public class ApplicationUser : IdentityUser<Guid>, ISoftDeletable
{
    public Guid? TenantId { get; set; }

    public string Nume { get; set; } = string.Empty;

    public string Prenume { get; set; } = string.Empty;

    public bool EsteActiv { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UltimaAutentificare { get; set; }

    public bool EsteSters { get; set; }

    /// <summary>"dark" sau "light" — preferința de temă, salvată pe user (nu local) ca
    /// să se sincronizeze pe orice dispozitiv se autentifică, vezi IUserThemeService.</summary>
    public string TemaPreferata { get; set; } = "dark";

    public Tenant? Tenant { get; set; }
}
