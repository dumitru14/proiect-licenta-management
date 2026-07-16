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

    public static readonly IReadOnlyList<string> Toate = new[]
    {
        TenantAdmin,
        ProjectManager,
        TeamMember
    };
}
