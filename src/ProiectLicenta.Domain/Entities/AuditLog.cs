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

    /// <summary>Numele tipului de entitate afectată (ex: "Proiect", "TaskItem").</summary>
    public string EntitateTip { get; set; } = string.Empty;

    public Guid EntitateId { get; set; }

    public TipActiuneAudit Actiune { get; set; }

    /// <summary>Detalii suplimentare (ex: diff JSON între valorile vechi și noi).</summary>
    public string? Detalii { get; set; }
}
