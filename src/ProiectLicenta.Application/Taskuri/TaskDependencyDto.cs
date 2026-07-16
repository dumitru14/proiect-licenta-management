using ProiectLicenta.Domain.Enums;

namespace ProiectLicenta.Application.Taskuri;

public class TaskDependencyDto
{
    public Guid Id { get; set; }
    public Guid PredecesorTaskId { get; set; }
    public string PredecesorTitlu { get; set; } = string.Empty;
    public Guid SuccesorTaskId { get; set; }
    public string SuccesorTitlu { get; set; } = string.Empty;
    public TipDependentaTask TipDependenta { get; set; }
    public int IntarziereZile { get; set; }
}
