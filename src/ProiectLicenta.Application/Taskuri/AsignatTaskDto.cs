namespace ProiectLicenta.Application.Taskuri;

/// <summary>Un rând din lista de asignați a unui task (TaskAsignat + datele userului).</summary>
public class AsignatTaskDto
{
    public Guid UtilizatorId { get; set; }
    public string NumeComplet { get; set; } = string.Empty;
}
