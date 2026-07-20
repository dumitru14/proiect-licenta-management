using ProiectLicenta.Domain.Enums;

namespace ProiectLicenta.Application.Alerte;

public class AlertaDto
{
    public Guid Id { get; set; }
    public string Mesaj { get; set; } = string.Empty;
    public TipAlerta TipAlerta { get; set; }
    public bool EsteCitita { get; set; }
    public DateTime DataDeclansare { get; set; }
    public Guid? ProiectId { get; set; }
    public string? ProiectNume { get; set; }
    public Guid? TaskItemId { get; set; }
    public string? TaskItemTitlu { get; set; }
}
