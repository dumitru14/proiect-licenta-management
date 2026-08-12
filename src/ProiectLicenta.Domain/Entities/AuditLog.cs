using ProiectLicenta.Domain.Common;
using ProiectLicenta.Domain.Enums;

namespace ProiectLicenta.Domain.Entities;

/// <summary>Istoric de acțiuni asupra entităților, pentru trasabilitate (cine, ce, când).</summary>
public class AuditLog : BaseEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    /// <summary>Null pentru acțiuni de sistem, fără utilizator asociat.</summary>
    public Guid? UtilizatorId { get; set; }
    public ApplicationUser? Utilizator { get; set; }

    /// <summary>
    /// Proiectul căruia îi aparține entitatea afectată — denormalizat direct aici (nu
    /// dedus prin join la TaskItem/CheltuialaProiect/RolProiect), ca istoricul unui
    /// proiect să rămână corect și pentru entități soft-șterse între timp (care ar
    /// dispărea din join din cauza filtrului global de soft-delete). Null pentru acțiuni
    /// fără proiect asociat.
    /// </summary>
    public Guid? ProiectId { get; set; }

    /// <summary>Numele tipului de entitate afectată (ex: "Proiect", "TaskItem").</summary>
    public string EntitateTip { get; set; } = string.Empty;

    public Guid EntitateId { get; set; }

    public TipActiuneAudit Actiune { get; set; }

    /// <summary>Detalii suplimentare (ex: diff JSON între valorile vechi și noi).</summary>
    public string? Detalii { get; set; }
}
