using ProiectLicenta.Domain.Common;
using ProiectLicenta.Domain.Enums;

namespace ProiectLicenta.Domain.Entities;

/// <summary>Notificare/alertă destinată unui utilizator (ex: termen apropiat, task întârziat).</summary>
public class Alerta : BaseEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public Guid UtilizatorId { get; set; }
    public ApplicationUser Utilizator { get; set; } = null!;

    public Guid? ProiectId { get; set; }
    public Proiect? Proiect { get; set; }

    public Guid? TaskItemId { get; set; }
    public TaskItem? TaskItem { get; set; }

    public string Mesaj { get; set; } = string.Empty;

    public TipAlerta TipAlerta { get; set; } = TipAlerta.Sistem;

    public bool EsteCitita { get; set; }

    public DateTime DataDeclansare { get; set; }
}
