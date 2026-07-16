using ProiectLicenta.Domain.Common;

namespace ProiectLicenta.Domain.Entities;

public class TaskComment : BaseEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public Guid TaskItemId { get; set; }
    public TaskItem TaskItem { get; set; } = null!;

    public Guid UtilizatorId { get; set; }
    public ApplicationUser Utilizator { get; set; } = null!;

    public string Continut { get; set; } = string.Empty;
}
