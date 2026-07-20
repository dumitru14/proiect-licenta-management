namespace ProiectLicenta.Application.Dashboard;

/// <summary>Toate datele agregate pentru pagina de dashboard, într-un singur apel.</summary>
public class DashboardDto
{
    public int ProiecteActive { get; set; }
    public int TaskuriDeschise { get; set; }
    public int TaskuriIntarziate { get; set; }
    public int AlerteNecitite { get; set; }

    public List<ProiectStatusCountDto> ProiectePeStatus { get; set; } = new();
    public List<TaskStatusCountDto> TaskuriPeStatus { get; set; } = new();
    public List<BugetProiectDto> BugetPeProiect { get; set; } = new();
    public List<TaskTermenDto> TaskuriTermenApropiat { get; set; } = new();
}
