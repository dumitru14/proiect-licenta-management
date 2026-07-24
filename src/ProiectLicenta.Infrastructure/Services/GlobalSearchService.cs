using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ProiectLicenta.Application.Cautare;
using ProiectLicenta.Application.Common.Interfaces;
using ProiectLicenta.Infrastructure.Data;

namespace ProiectLicenta.Infrastructure.Services;

/// <summary>
/// Apelat dintr-o componentă de layout persistentă pe circuit (bara de căutare globală),
/// deci poate rula concurent cu AppDbContext-ul paginii curente — folosește propriul
/// scope DI la fiecare apel, exact ca AlertaService.GetNumarNecititeAsync. Vezi
/// decizii-arhitecturale.md #8.
/// </summary>
public class GlobalSearchService : IGlobalSearchService
{
    private const int LungimeMinimaTermen = 2;
    private const int LimitaProiecte = 5;
    private const int LimitaTaskuri = 8;

    private readonly ICurrentUserContext _currentUserContext;
    private readonly IServiceScopeFactory _scopeFactory;

    public GlobalSearchService(ICurrentUserContext currentUserContext, IServiceScopeFactory scopeFactory)
    {
        _currentUserContext = currentUserContext;
        _scopeFactory = scopeFactory;
    }

    public async Task<List<RezultatCautareDto>> CautaAsync(string termen)
    {
        await _currentUserContext.AsigureazaInitializareAsync();

        var termenCurat = termen?.Trim() ?? string.Empty;
        if (!_currentUserContext.EsteAutentificat
            || _currentUserContext.UserId is null
            || _currentUserContext.TenantId is null
            || termenCurat.Length < LungimeMinimaTermen)
        {
            return new List<RezultatCautareDto>();
        }

        var userId = _currentUserContext.UserId.Value;
        var tenantId = _currentUserContext.TenantId.Value;

        // Scope nou, cu propriul AppDbContext — cel al circuitului rămâne al paginii
        // curente, nu se atinge de-aici. ICurrentUserContext-ul acestui scope e
        // neinițializat (TenantId ar fi null), deci IgnoreQueryFilters() + filtrare
        // manuală explicită pe tenantId/userId deja cunoscuți, la fel ca AlertaService.
        await using var scope = _scopeFactory.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var proiecteIdAccesibile = context.RoluriProiect
            .IgnoreQueryFilters()
            .Where(r => !r.EsteSters && r.TenantId == tenantId && r.UtilizatorId == userId)
            .Select(r => r.ProiectId);

        var proiecte = await context.Proiecte
            .IgnoreQueryFilters()
            .Where(p => !p.EsteSters && p.TenantId == tenantId
                && proiecteIdAccesibile.Contains(p.Id)
                && EF.Functions.Like(p.Nume, $"%{termenCurat}%"))
            .OrderBy(p => p.Nume)
            .Take(LimitaProiecte)
            .Select(p => new RezultatCautareDto
            {
                Tip = "proiect",
                Id = p.Id,
                Titlu = p.Nume
            })
            .ToListAsync();

        var taskuri = await context.Taskuri
            .IgnoreQueryFilters()
            .Where(t => !t.EsteSters && t.TenantId == tenantId
                && proiecteIdAccesibile.Contains(t.ProiectId)
                && EF.Functions.Like(t.Titlu, $"%{termenCurat}%"))
            .OrderBy(t => t.Titlu)
            .Take(LimitaTaskuri)
            .Select(t => new RezultatCautareDto
            {
                Tip = "task",
                Id = t.Id,
                Titlu = t.Titlu,
                ProiectId = t.ProiectId,
                ProiectNume = t.Proiect.Nume
            })
            .ToListAsync();

        return proiecte.Concat(taskuri).ToList();
    }
}
