using ProiectLicenta.Domain.Enums;

namespace ProiectLicenta.Application.Audit;

/// <summary>Un rând din istoricul de audit al unui proiect.</summary>
public class AuditLogDto
{
    public Guid Id { get; set; }
    public DateTime CreatedAt { get; set; }
    public string? UtilizatorNumeComplet { get; set; }
    public string EntitateTip { get; set; } = string.Empty;
    public Guid EntitateId { get; set; }
    public TipActiuneAudit Actiune { get; set; }
}
