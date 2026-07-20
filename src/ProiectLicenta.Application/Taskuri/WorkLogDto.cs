namespace ProiectLicenta.Application.Taskuri;

/// <summary>Rând din lista de ore lucrate, afișată pe pagina unui task.</summary>
public class WorkLogDto
{
    public Guid Id { get; set; }
    public DateTime Data { get; set; }
    public decimal OreLucrate { get; set; }
    public string? Descriere { get; set; }
    public string UtilizatorNumeComplet { get; set; } = string.Empty;
}
