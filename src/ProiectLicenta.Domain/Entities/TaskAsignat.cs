using ProiectLicenta.Domain.Common;

namespace ProiectLicenta.Domain.Entities;

/// <summary>
/// Tabelă de legătură many-to-many Task &lt;-&gt; Utilizator — un task poate avea mai
/// mulți asignați (spre deosebire de vechiul TaskItem.AsignatUtilizatorId, unic).
/// Aceeași formă ca TaskResursa (relație Task &lt;-&gt; altceva).
/// </summary>
public class TaskAsignat : BaseEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public Guid TaskItemId { get; set; }
    public TaskItem TaskItem { get; set; } = null!;

    public Guid UtilizatorId { get; set; }
    public ApplicationUser Utilizator { get; set; } = null!;
}
