namespace ProiectLicenta.Application.Utilizatori;

/// <summary>
/// Preferința de temă (dark/light) a utilizatorului curent. Salvată pe ApplicationUser
/// (nu local în browser) ca să se sincronizeze pe orice dispozitiv se autentifică userul.
/// </summary>
public interface IUserThemeService
{
    /// <summary>"dark" sau "light". Implicit "dark" dacă userul nu e autentificat sau nu are preferință salvată.</summary>
    Task<string> GetTemaCurentaAsync();

    Task SetTemaAsync(string tema);
}
