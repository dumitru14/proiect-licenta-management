namespace ProiectLicenta.Application.Proiecte;

/// <summary>
/// Toate metodele operează implicit asupra utilizatorului/tenantului curent — citite
/// intern din ICurrentUserContext, nu primite ca parametri. Așa evităm ca apelantul
/// (o pagină Blazor) să fie nevoit să citească CurrentUserContext.UserId/TenantId
/// direct, sincron, ca argument — exact greșeala care a provocat bug-ul din
/// decizii-arhitecturale.md #5 (argumentele se evaluează înainte ca metoda să apuce
/// să aștepte inițializarea contextului).
/// </summary>
public interface IProiectService
{
    /// <summary>Proiectele pe care userul curent are (indirect, prin RolProiect) vreun rol asignat.</summary>
    Task<List<ProiectListItemDto>> GetProiecteAccesibileAsync();

    Task<ProiectDto?> GetByIdAsync(Guid proiectId);

    /// <summary>Creează proiectul și asignează automat creatorul ca Owner pe el.</summary>
    Task<Guid> CreateAsync(ProiectFormDto dto);

    Task UpdateAsync(Guid proiectId, ProiectFormDto dto);

    Task SoftDeleteAsync(Guid proiectId);
}
