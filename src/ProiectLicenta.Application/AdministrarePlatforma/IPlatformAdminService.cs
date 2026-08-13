namespace ProiectLicenta.Application.AdministrarePlatforma;

/// <summary>
/// Administrare la nivel de platformă — accesibilă doar rolului PlatformOwner (vezi
/// RoluriGlobale.PlatformOwner). Diferit de restul serviciilor din Application: nu
/// operează "în tenantul curent" (PlatformOwner nu are unul), ci peste toți tenanții.
/// </summary>
public interface IPlatformAdminService
{
    /// <summary>Toți tenanții platformei, cu numărul de utilizatori și de proiecte al fiecăruia.</summary>
    Task<List<TenantAdminDto>> GetTenantiAsync();

    /// <summary>
    /// Creează un tenant nou și invitația pentru primul lui TenantAdmin (prin
    /// IInvitationService.CreateForTenantAsync, fluxul deja existent de invitații).
    /// Dacă invitația eșuează (ex. email deja folosit pe platformă), tenantul nou creat
    /// e șters — un tenant fără niciun TenantAdmin nu e utilizabil.
    /// </summary>
    Task<(bool Succes, string? Token, string? Eroare)> CreeazaTenantAsync(TenantNouFormDto dto);
}
