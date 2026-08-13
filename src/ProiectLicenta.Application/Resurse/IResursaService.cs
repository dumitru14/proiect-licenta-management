namespace ProiectLicenta.Application.Resurse;

/// <summary>Vezi nota din IProiectService: TenantId/UserId curent se citesc intern, nu se pasează.</summary>
public interface IResursaService
{
    Task<List<ResursaDto>> GetResurseTenantCurentAsync();

    Task<ResursaDto?> GetByIdAsync(Guid resursaId);

    Task<Guid> CreateAsync(ResursaFormDto dto);

    Task UpdateAsync(Guid resursaId, ResursaFormDto dto);

    Task SoftDeleteAsync(Guid resursaId);

    Task<List<TaskResursaDto>> GetAlocariAsync(Guid taskId);

    /// <summary>Costul estimat (cantitate * CostPerUnitate al resursei) e calculat aici, nu în UI.</summary>
    Task<string?> AlocaResursaAsync(Guid taskId, Guid resursaId, decimal cantitate);

    /// <summary>Null = succes; altfel mesaj de eroare (apelant fără acces complet pe task).</summary>
    Task<string?> RemoveAlocareAsync(Guid alocareId);
}
