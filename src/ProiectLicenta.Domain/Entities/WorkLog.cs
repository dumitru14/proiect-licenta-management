using ProiectLicenta.Domain.Common;

namespace ProiectLicenta.Domain.Entities;

/// <summary>Înregistrare de ore lucrate de un utilizator pe un task, la o dată anume.</summary>
public class WorkLog : BaseEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public Guid TaskItemId { get; set; }
    public TaskItem TaskItem { get; set; } = null!;

    public Guid UtilizatorId { get; set; }
    public ApplicationUser Utilizator { get; set; } = null!;

    public DateTime Data { get; set; }

    public decimal OreLucrate { get; set; }

    public string? Descriere { get; set; }
}
