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

    /// <summary>Taskuri finalizate pe zi, ultimele 14 zile (index 0 = acum 13 zile, ultimul = azi) — date reale din DataFinalizareReala, pt. mini-sparkline.</summary>
    public List<int> TaskuriFinalizatePe14Zile { get; set; } = new();

    /// <summary>Alerte generate pe zi, ultimele 14 zile — date reale din DataDeclansare, pt. mini-sparkline.</summary>
    public List<int> AlertePe14Zile { get; set; } = new();

    /// <summary>Câte zile a trecut termenul celui mai vechi task întârziat (0 dacă niciunul).</summary>
    public int CeaMaiVecheIntarziereZile { get; set; }

    /// <summary>Proiecte create în ultimele 30 de zile — context pt. tile-ul "Proiecte active".</summary>
    public int ProiecteNoiUltimele30Zile { get; set; }
}
