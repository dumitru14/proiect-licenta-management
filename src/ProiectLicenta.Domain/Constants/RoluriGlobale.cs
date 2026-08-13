namespace ProiectLicenta.Domain.Constants;

/// <summary>
/// Numele rolurilor globale ASP.NET Core Identity (IdentityRole).
/// Diferite de RolProiectTip, care e specific unui singur proiect.
/// </summary>
public static class RoluriGlobale
{
    public const string TenantAdmin = "TenantAdmin";
    public const string ProjectManager = "ProjectManager";
    public const string TeamMember = "TeamMember";

    /// <summary>
    /// Rol unic, deasupra tuturor tenanților — proprietarul platformei. Nu apare în
    /// <see cref="Toate"/>: nu poate fi atribuit prin fluxul normal de invitații (acela
    /// creează mereu useri legați de UN tenant), doar prin seed (vezi DbSeeder).
    /// </summary>
    public const string PlatformOwner = "PlatformOwner";

    /// <summary>Roluri atribuibile unui utilizator legat de un tenant, prin invitație.</summary>
    public static readonly IReadOnlyList<string> Toate = new[]
    {
        TenantAdmin,
        ProjectManager,
        TeamMember
    };
}
