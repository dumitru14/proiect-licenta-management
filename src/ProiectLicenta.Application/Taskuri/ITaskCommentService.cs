namespace ProiectLicenta.Application.Taskuri;

/// <summary>Vezi nota din IProiectService: TenantId/UserId curent se citesc intern, nu se pasează.</summary>
public interface ITaskCommentService
{
    Task<List<TaskCommentDto>> GetByTaskAsync(Guid taskId);

    /// <summary>Comentariul e creat pe numele userului curent — nu se poate posta în numele altcuiva.</summary>
    Task<string?> CreateAsync(Guid taskId, string continut);

    /// <summary>
    /// Un user poate șterge doar propriile comentarii; Owner-ul proiectului poate șterge
    /// orice comentariu (moderare). Null = succes.
    /// </summary>
    Task<string?> DeleteAsync(Guid comentariuId);
}
