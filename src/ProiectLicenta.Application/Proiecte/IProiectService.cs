using ProiectLicenta.Application.Utilizatori;
using ProiectLicenta.Domain.Enums;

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

    /// <summary>
    /// Gestionarea echipei (RolProiect) pt. un proiect existent. Nu verifică singură
    /// că apelantul e Owner — pagina o apelează doar după ce a validat policy-ul
    /// ProiectOwner (același model ca la editarea/ștergerea proiectului).
    /// </summary>
    Task<List<MembruEchipaDto>> GetMembriEchipaAsync(Guid proiectId);

    /// <summary>Userii tenantului curent care NU au încă niciun rol pe acest proiect — pt. dropdown-ul de adăugare.</summary>
    Task<List<UtilizatorDto>> GetUtilizatoriDisponibiliAsync(Guid proiectId);

    Task<(bool Succes, string? Eroare)> AdaugaMembruAsync(Guid proiectId, Guid utilizatorId, RolProiectTip rol);

    /// <summary>Eroare dacă ar lăsa proiectul fără niciun Owner.</summary>
    Task<(bool Succes, string? Eroare)> SchimbaRolMembruAsync(Guid rolProiectId, RolProiectTip rolNou);

    /// <summary>Eroare dacă ar lăsa proiectul fără niciun Owner.</summary>
    Task<(bool Succes, string? Eroare)> RevocaMembruAsync(Guid rolProiectId);
}
