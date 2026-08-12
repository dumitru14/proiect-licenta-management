using ProiectLicenta.Domain.Entities;
using ProiectLicenta.Domain.Enums;

namespace ProiectLicenta.Infrastructure.Data;

/// <summary>
/// Scriere efectivă în JurnaleAudit. CreatedBy/ModifiedBy de pe entități arată doar
/// "ultima" modificare — AuditLog e jurnalul cronologic explicit, cu o intrare per
/// acțiune, citit de pagina /proiecte/{id}/istoric.
/// </summary>
public static class AuditLogExtensions
{
    public static void InregistreazaAudit(
        this AppDbContext context,
        Guid tenantId,
        Guid? utilizatorId,
        Guid? proiectId,
        string entitateTip,
        Guid entitateId,
        TipActiuneAudit actiune)
    {
        context.JurnaleAudit.Add(new AuditLog
        {
            TenantId = tenantId,
            UtilizatorId = utilizatorId,
            ProiectId = proiectId,
            EntitateTip = entitateTip,
            EntitateId = entitateId,
            Actiune = actiune
        });
    }
}
