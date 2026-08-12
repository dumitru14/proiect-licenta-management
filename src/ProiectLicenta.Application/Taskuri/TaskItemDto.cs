using ProiectLicenta.Domain.Enums;

namespace ProiectLicenta.Application.Taskuri;

public class TaskItemDto
{
    public Guid Id { get; set; }
    public Guid ProiectId { get; set; }

    public string Titlu { get; set; } = string.Empty;
    public string? Descriere { get; set; }

    public DateTime DataInceput { get; set; }
    public DateTime DataScadenta { get; set; }
    public DateTime? DataFinalizareReala { get; set; }

    public StatusTask Status { get; set; }
    public Prioritate Prioritate { get; set; }
    public int ProcentFinalizare { get; set; }
    public decimal? OreEstimate { get; set; }

    public List<AsignatTaskDto> Asignati { get; set; } = new();

    public string AsignatiNumeComplete => Asignati.Count == 0
        ? "—"
        : string.Join(", ", Asignati.Select(a => a.NumeComplet));
}
