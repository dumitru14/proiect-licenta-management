using ProiectLicenta.Domain.Enums;

namespace ProiectLicenta.Application.Taskuri;

/// <summary>Vezi nota din IProiectService: TenantId/UserId curent se citesc intern, nu se pasează.</summary>
public interface ITaskItemService
{
    Task<List<TaskItemDto>> GetTaskuriByProiectAsync(Guid proiectId);

    Task<TaskItemDto?> GetByIdAsync(Guid taskId);

    Task<Guid> CreateAsync(Guid proiectId, TaskItemFormDto dto);

    Task UpdateAsync(Guid taskId, TaskItemFormDto dto);

    Task SoftDeleteAsync(Guid taskId);

    /// <summary>Taskurile din același proiect, exceptând taskul curent — pentru dropdown-uri (părinte/dependențe).</summary>
    Task<List<(Guid Id, string Titlu)>> GetTaskuriPentruSelectieAsync(Guid proiectId, Guid excludeTaskId);

    Task<List<TaskDependencyDto>> GetDependenteAsync(Guid proiectId);

    Task<string?> AddDependencyAsync(
        Guid predecesorTaskId, Guid succesorTaskId, TipDependentaTask tip, int intarziereZile);

    Task RemoveDependencyAsync(Guid dependencyId);
}
