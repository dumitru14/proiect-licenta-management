using ProiectLicenta.Domain.Common;

namespace ProiectLicenta.Domain.Entities;

public class Tag : BaseEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public string Nume { get; set; } = string.Empty;

    /// <summary>Culoare hex, folosită la afișarea etichetei în UI.</summary>
    public string Culoare { get; set; } = "#6c757d";

    public ICollection<TaskTag> Taskuri { get; set; } = new List<TaskTag>();
}
