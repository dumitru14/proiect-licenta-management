using ProiectLicenta.Domain.Enums;

namespace ProiectLicenta.Application.Resurse;

public class ResursaDto
{
    public Guid Id { get; set; }
    public string Nume { get; set; } = string.Empty;
    public TipResursa Tip { get; set; }
    public decimal CostPerUnitate { get; set; }
    public string UnitateMasura { get; set; } = string.Empty;
    public Guid? UtilizatorId { get; set; }
    public string? UtilizatorNumeComplet { get; set; }
    public bool EsteActiva { get; set; }
}
