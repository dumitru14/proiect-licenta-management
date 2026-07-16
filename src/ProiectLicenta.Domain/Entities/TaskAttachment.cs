using ProiectLicenta.Domain.Common;

namespace ProiectLicenta.Domain.Entities;

public class TaskAttachment : BaseEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public Guid TaskItemId { get; set; }
    public TaskItem TaskItem { get; set; } = null!;

    public string NumeFisier { get; set; } = string.Empty;

    /// <summary>Cale/URL către stocarea fișierului (disc local sau blob storage).</summary>
    public string CaleStocare { get; set; } = string.Empty;

    public string TipContent { get; set; } = string.Empty;

    public long DimensiuneBytes { get; set; }

    public Guid IncarcatDe { get; set; }
    public ApplicationUser Utilizator { get; set; } = null!;
}
