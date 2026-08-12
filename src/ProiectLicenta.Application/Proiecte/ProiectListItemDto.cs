using ProiectLicenta.Domain.Enums;

namespace ProiectLicenta.Application.Proiecte;

/// <summary>Rând din lista de proiecte accesibile utilizatorului curent.</summary>
public class ProiectListItemDto
{
    public Guid Id { get; set; }
    public string Nume { get; set; } = string.Empty;
    public StatusProiect Status { get; set; }
    public Prioritate Prioritate { get; set; }
    public DateTime DataFinalizarePlanificata { get; set; }

    public bool EsteArhivat { get; set; }

    /// <summary>Rolul utilizatorului curent pe acest proiect — determină ce butoane apar în UI.</summary>
    public RolProiectTip RolCurent { get; set; }
}
