using ProiectLicenta.Domain.Common;

namespace ProiectLicenta.Domain.Entities;

/// <summary>Tabelă de legătură many-to-many Task &lt;-&gt; Resursa, cu cantitate și cost alocat.</summary>
public class TaskResursa : BaseEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public Guid TaskItemId { get; set; }
    public TaskItem TaskItem { get; set; } = null!;

    public Guid ResursaId { get; set; }
    public Resursa Resursa { get; set; } = null!;

    public decimal CantitateAlocata { get; set; }

    public decimal CostEstimat { get; set; }
}
