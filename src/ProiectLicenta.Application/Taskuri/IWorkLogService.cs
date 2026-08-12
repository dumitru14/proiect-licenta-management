namespace ProiectLicenta.Application.Taskuri;

/// <summary>Vezi nota din IProiectService: TenantId/UserId curent se citesc intern, nu se pasează.</summary>
public interface IWorkLogService
{
    Task<List<WorkLogDto>> GetWorkLogsByTaskAsync(Guid taskId);

    Task<decimal> GetTotalOreAsync(Guid taskId);

    /// <summary>
    /// Logează ore pe numele userului curent — nu se pot loga ore în numele altcuiva.
    /// Null = succes; altfel mesaj de eroare (apelant neasignat pe task și neOwner pe proiect).
    /// </summary>
    Task<string?> CreateAsync(Guid taskId, WorkLogFormDto dto);

    /// <summary>Null = succes (idempotent dacă rândul nu mai există); altfel mesaj de eroare.</summary>
    Task<string?> DeleteAsync(Guid workLogId);
}
