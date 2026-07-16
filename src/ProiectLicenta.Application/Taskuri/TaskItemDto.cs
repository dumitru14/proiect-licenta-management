using ProiectLicenta.Domain.Enums;

namespace ProiectLicenta.Application.Taskuri;

public class TaskItemDto
{
    public Guid Id { get; set; }
    public Guid ProiectId { get; set; }
    public Guid? ParentTaskId { get; set; }
    public string? ParentTaskTitlu { get; set; }

    public string Titlu { get; set; } = string.Empty;
    public string? Descriere { get; set; }

    public DateTime DataInceput { get; set; }
    public DateTime DataScadenta { get; set; }
    public DateTime? DataFinalizareReala { get; set; }

    public StatusTask Status { get; set; }
    public Prioritate Prioritate { get; set; }
    public int ProcentFinalizare { get; set; }
    public bool EsteMilestone { get; set; }
    public decimal? OreEstimate { get; set; }

    public Guid? AsignatUtilizatorId { get; set; }
    public string? AsignatNumeComplet { get; set; }
}
