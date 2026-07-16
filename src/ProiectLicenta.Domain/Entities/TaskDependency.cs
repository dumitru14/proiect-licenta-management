using ProiectLicenta.Domain.Common;
using ProiectLicenta.Domain.Enums;

namespace ProiectLicenta.Domain.Entities;

/// <summary>Dependență între două taskuri, folosită la randarea și validarea diagramei Gantt.</summary>
public class TaskDependency : BaseEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public Guid PredecesorTaskId { get; set; }
    public TaskItem PredecesorTask { get; set; } = null!;

    public Guid SuccesorTaskId { get; set; }
    public TaskItem SuccesorTask { get; set; } = null!;

    public TipDependentaTask TipDependenta { get; set; } = TipDependentaTask.FinishToStart;

    /// <summary>Decalaj (în zile) aplicat peste regula de dependență; poate fi negativ (lead).</summary>
    public int IntarziereZile { get; set; }
}
