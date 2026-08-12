using ProiectLicenta.Domain.Enums;

namespace ProiectLicenta.Application.Proiecte;

/// <summary>Detaliile complete ale unui proiect (pagina de Detalii).</summary>
public class ProiectDto
{
    public Guid Id { get; set; }
    public string Nume { get; set; } = string.Empty;
    public string? Descriere { get; set; }
    public DateTime DataInceput { get; set; }
    public DateTime DataFinalizarePlanificata { get; set; }
    public DateTime? DataFinalizareReala { get; set; }
    public StatusProiect Status { get; set; }
    public bool FinalizatAutomat { get; set; }
    public Prioritate Prioritate { get; set; }
    public decimal BugetPlanificat { get; set; }
    public bool EsteArhivat { get; set; }
    public RolProiectTip RolCurent { get; set; }
}
