namespace ProiectLicenta.Application.Dashboard;

public class TaskTermenDto
{
    public Guid TaskId { get; set; }
    public Guid ProiectId { get; set; }
    public string ProiectNume { get; set; } = string.Empty;
    public string Titlu { get; set; } = string.Empty;
    public DateTime DataScadenta { get; set; }
    public bool EsteIntarziat { get; set; }
}
