using ProiectLicenta.Domain.Common;
using ProiectLicenta.Domain.Enums;

namespace ProiectLicenta.Domain.Entities;

public class Proiect : BaseEntity, ITenantEntity
{
    public Guid TenantId { get; set; }
    public Tenant Tenant { get; set; } = null!;

    public string Nume { get; set; } = string.Empty;

    public string? Descriere { get; set; }

    public DateTime DataInceput { get; set; }

    public DateTime DataFinalizarePlanificata { get; set; }

    public DateTime? DataFinalizareReala { get; set; }

    public StatusProiect Status { get; set; } = StatusProiect.Planificat;

    public Prioritate Prioritate { get; set; } = Prioritate.Medie;

    public decimal BugetPlanificat { get; set; }

    public ICollection<TaskItem> Taskuri { get; set; } = new List<TaskItem>();
    public ICollection<RolProiect> RoluriProiect { get; set; } = new List<RolProiect>();
    public ICollection<CheltuialaProiect> Cheltuieli { get; set; } = new List<CheltuialaProiect>();
    public ICollection<EvenimentCalendar> Evenimente { get; set; } = new List<EvenimentCalendar>();
}
