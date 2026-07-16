namespace ProiectLicenta.Domain.Common;

/// <summary>
/// Marchează entitățile cu soft delete. Separată de BaseEntity pentru că
/// ApplicationUser (care moștenește IdentityUser, nu BaseEntity) are nevoie
/// de același comportament de filtrare.
/// </summary>
public interface ISoftDeletable
{
    bool EsteSters { get; set; }
}
