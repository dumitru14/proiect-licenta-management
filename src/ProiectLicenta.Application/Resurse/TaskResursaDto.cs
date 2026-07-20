namespace ProiectLicenta.Application.Resurse;

/// <summary>O alocare a unei resurse pe un task, cu costul estimat deja calculat.</summary>
public class TaskResursaDto
{
    public Guid Id { get; set; }
    public Guid ResursaId { get; set; }
    public string ResursaNume { get; set; } = string.Empty;
    public string UnitateMasura { get; set; } = string.Empty;
    public decimal CantitateAlocata { get; set; }
    public decimal CostEstimat { get; set; }
}
