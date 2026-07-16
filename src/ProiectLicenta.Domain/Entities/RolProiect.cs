using ProiectLicenta.Domain.Common;
using ProiectLicenta.Domain.Enums;

namespace ProiectLicenta.Domain.Entities;

/// <summary>
/// Atribuirea unui rol unui utilizator pe un proiect anume.
/// Aceasta e tabela citită de Authorization Handler-ul custom — contribuția
/// originală a lucrării: autorizare per-proiect, separată de rolurile globale Identity.
/// </summary>
public class RolProiect : BaseEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public Guid ProiectId { get; set; }
    public Proiect Proiect { get; set; } = null!;

    public Guid UtilizatorId { get; set; }
    public ApplicationUser Utilizator { get; set; } = null!;

    public RolProiectTip Rol { get; set; } = RolProiectTip.Viewer;
}
