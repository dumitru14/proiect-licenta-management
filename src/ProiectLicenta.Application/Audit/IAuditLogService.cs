namespace ProiectLicenta.Application.Audit;

public interface IAuditLogService
{
    /// <summary>Istoricul de audit al unui proiect, cronologic descrescător. Nu verifică
    /// singur accesul (Owner) — pagina o apelează doar după ce a validat policy-ul ProiectOwner.</summary>
    Task<List<AuditLogDto>> GetIstoricProiectAsync(Guid proiectId);
}
