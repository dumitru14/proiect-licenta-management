using ProiectLicenta.Domain.Common;
using ProiectLicenta.Domain.Enums;

namespace ProiectLicenta.Domain.Entities;

public class TaskItem : BaseEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public Guid ProiectId { get; set; }
    public Proiect Proiect { get; set; } = null!;

    public string Titlu { get; set; } = string.Empty;

    public string? Descriere { get; set; }

    public DateTime DataInceput { get; set; }

    public DateTime DataScadenta { get; set; }

    public DateTime? DataFinalizareReala { get; set; }

    public StatusTask Status { get; set; } = StatusTask.DeFacut;

    public Prioritate Prioritate { get; set; } = Prioritate.Medie;

    /// <summary>0-100, folosit direct în bara Gantt.</summary>
    public int ProcentFinalizare { get; set; }

    public decimal? OreEstimate { get; set; }

    public ICollection<TaskDependency> DependenteCaSuccesor { get; set; } = new List<TaskDependency>();
    public ICollection<TaskDependency> DependenteCaPredecesor { get; set; } = new List<TaskDependency>();
    public ICollection<TaskResursa> ResurseAlocate { get; set; } = new List<TaskResursa>();

    /// <summary>Utilizatorii responsabili de task — many-to-many, vezi TaskAsignat.</summary>
    public ICollection<TaskAsignat> Asignati { get; set; } = new List<TaskAsignat>();
    public ICollection<WorkLog> WorkLogs { get; set; } = new List<WorkLog>();
    public ICollection<TaskComment> Comentarii { get; set; } = new List<TaskComment>();
    public ICollection<TaskAttachment> Atasamente { get; set; } = new List<TaskAttachment>();
    public ICollection<TaskTag> Etichete { get; set; } = new List<TaskTag>();
}
