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

    /// <summary>
    /// True doar dacă statusul curent Finalizat a fost setat de automatizarea "toate
    /// taskurile finalizate", nu manual de un user — vezi TaskItemService pt. logica
    /// automatizării. Distincția contează la adăugarea unui task nou pe un proiect deja
    /// finalizat: doar o finalizare automată se poate "redeschide" automat, nu una aleasă
    /// explicit de Owner.
    /// </summary>
    public bool FinalizatAutomat { get; set; }

    public Prioritate Prioritate { get; set; } = Prioritate.Medie;

    public decimal BugetPlanificat { get; set; }

    /// <summary>
    /// Arhivare — distinctă de EsteSters (soft-delete). Un proiect arhivat rămâne complet
    /// funcțional și accesibil (taskuri, Board, Gantt, costuri, istoric — toate neschimbate),
    /// doar ascuns din lista principală/Dashboard, ca să nu aglomereze vederea implicită.
    /// </summary>
    public bool EsteArhivat { get; set; }

    public ICollection<TaskItem> Taskuri { get; set; } = new List<TaskItem>();
    public ICollection<RolProiect> RoluriProiect { get; set; } = new List<RolProiect>();
    public ICollection<CheltuialaProiect> Cheltuieli { get; set; } = new List<CheltuialaProiect>();
    public ICollection<EvenimentCalendar> Evenimente { get; set; } = new List<EvenimentCalendar>();
}
