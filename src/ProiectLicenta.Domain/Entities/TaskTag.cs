using ProiectLicenta.Domain.Common;

namespace ProiectLicenta.Domain.Entities;

/// <summary>Tabelă de legătură many-to-many Task &lt;-&gt; Tag.</summary>
public class TaskTag : BaseEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public Guid TaskItemId { get; set; }
    public TaskItem TaskItem { get; set; } = null!;

    public Guid TagId { get; set; }
    public Tag Tag { get; set; } = null!;
}
