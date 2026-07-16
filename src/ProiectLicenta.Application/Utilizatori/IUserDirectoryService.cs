namespace ProiectLicenta.Application.Utilizatori;

/// <summary>
/// Listare simplă a utilizatorilor tenantului curent (ex: pt. dropdown de asignare taskuri).
/// ApplicationUser nu are filtru automat de tenant (vezi decizii-arhitecturale.md #2),
/// deci implementarea filtrează explicit după TenantId-ul curent (citit din
/// ICurrentUserContext, nu pasat de apelant — vezi decizii-arhitecturale.md #5).
/// </summary>
public interface IUserDirectoryService
{
    Task<List<UtilizatorDto>> GetUtilizatoriTenantCurentAsync();
}
