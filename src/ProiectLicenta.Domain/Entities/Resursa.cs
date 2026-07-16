using ProiectLicenta.Domain.Common;
using ProiectLicenta.Domain.Enums;

namespace ProiectLicenta.Domain.Entities;

public class Resursa : BaseEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public string Nume { get; set; } = string.Empty;

    public TipResursa Tip { get; set; } = TipResursa.Umana;

    public decimal CostPerUnitate { get; set; }

    /// <summary>Ex: "ora", "bucata", "zi".</summary>
    public string UnitateMasura { get; set; } = "ora";

    /// <summary>Dacă resursa e de tip Umana, poate fi legată de un utilizator din sistem.</summary>
    public Guid? UtilizatorId { get; set; }
    public ApplicationUser? Utilizator { get; set; }

    public bool EsteActiva { get; set; } = true;

    public ICollection<TaskResursa> Alocari { get; set; } = new List<TaskResursa>();
}
