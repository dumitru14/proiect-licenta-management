using ProiectLicenta.Domain.Enums;

namespace ProiectLicenta.Application.Proiecte;

/// <summary>Rând din lista "Membri echipă" a unui proiect — un RolProiect + datele userului.</summary>
public class MembruEchipaDto
{
    public Guid RolProiectId { get; set; }
    public Guid UtilizatorId { get; set; }
    public string NumeComplet { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public RolProiectTip Rol { get; set; }
}
