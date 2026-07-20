namespace ProiectLicenta.Application.Costuri;

/// <summary>Vezi nota din IProiectService: TenantId/UserId curent se citesc intern, nu se pasează.</summary>
public interface ICheltuialaService
{
    Task<List<CheltuialaDto>> GetCheltuieliByProiectAsync(Guid proiectId);

    Task<Guid> CreateAsync(Guid proiectId, CheltuialaFormDto dto);

    Task DeleteAsync(Guid cheltuialaId);

    Task<CosturiSumarDto> GetSumarCosturiAsync(Guid proiectId);
}
