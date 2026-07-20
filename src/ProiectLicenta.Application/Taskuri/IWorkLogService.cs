namespace ProiectLicenta.Application.Taskuri;

/// <summary>Vezi nota din IProiectService: TenantId/UserId curent se citesc intern, nu se pasează.</summary>
public interface IWorkLogService
{
    Task<List<WorkLogDto>> GetWorkLogsByTaskAsync(Guid taskId);

    Task<decimal> GetTotalOreAsync(Guid taskId);

    /// <summary>Logează ore pe numele userului curent — nu se pot loga ore în numele altcuiva.</summary>
    Task<Guid> CreateAsync(Guid taskId, WorkLogFormDto dto);

    Task DeleteAsync(Guid workLogId);
}
