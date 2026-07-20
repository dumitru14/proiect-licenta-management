using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ProiectLicenta.Application.Alerte;
using ProiectLicenta.Application.Common.Interfaces;
using ProiectLicenta.Domain.Entities;
using ProiectLicenta.Domain.Enums;
using ProiectLicenta.Infrastructure.Data;

namespace ProiectLicenta.Infrastructure.Services;

public class AlertaService : IAlertaService
{
    private readonly AppDbContext _context;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly IAlertaGenerationService _alertaGenerationService;
    private readonly IServiceScopeFactory _scopeFactory;

    public AlertaService(
        AppDbContext context,
        ICurrentUserContext currentUserContext,
        IAlertaGenerationService alertaGenerationService,
        IServiceScopeFactory scopeFactory)
    {
        _context = context;
        _currentUserContext = currentUserContext;
        _alertaGenerationService = alertaGenerationService;
        _scopeFactory = scopeFactory;
    }

    /// <summary>
    /// Declanșare manuală (buton "Reverifică" / vizitarea paginii Alerte) a aceluiași
    /// motor de generare folosit de job-ul de fundal — vezi IAlertaGenerationService.
    /// </summary>
    public Task GenereazaAlerteAsync() => _alertaGenerationService.GenereazaAlerteAsync();

    public async Task<List<AlertaDto>> GetAlerteUtilizatorCurentAsync()
    {
        await _currentUserContext.AsigureazaInitializareAsync();
        var userId = _currentUserContext.UserId!.Value;

        return await _context.Alerte
            .Where(a => a.UtilizatorId == userId)
            .OrderBy(a => a.EsteCitita)
            .ThenByDescending(a => a.DataDeclansare)
            .Select(a => new AlertaDto
            {
                Id = a.Id,
                Mesaj = a.Mesaj,
                TipAlerta = a.TipAlerta,
                EsteCitita = a.EsteCitita,
                DataDeclansare = a.DataDeclansare,
                ProiectId = a.ProiectId,
                ProiectNume = a.Proiect != null ? a.Proiect.Nume : null,
                TaskItemId = a.TaskItemId,
                TaskItemTitlu = a.TaskItem != null ? a.TaskItem.Titlu : null
            })
            .ToListAsync();
    }

    /// <summary>
    /// Singura metodă de-aici apelată și din NavMenu (pt. badge), nu doar din pagina
    /// Alerte — deci poate rula concurent cu interogările DbContext-ului "principal"
    /// al circuitului (folosit de pagina curentă). EF Core interzice explicit două
    /// operații simultane pe aceeași instanță de DbContext, așa că aici creăm un scope
    /// DI propriu (exact ca AlertaBackgroundJob) și cerem un AppDbContext separat din
    /// el, în loc de _context. Vezi decizii-arhitecturale.md #8.
    /// </summary>
    public async Task<int> GetNumarNecititeAsync()
    {
        await _currentUserContext.AsigureazaInitializareAsync();
        if (!_currentUserContext.EsteAutentificat)
        {
            return 0;
        }
        var userId = _currentUserContext.UserId!.Value;

        // IgnoreQueryFilters: acest AppDbContext vine dintr-un scope nou, cu propriul
        // ICurrentUserContext neinițializat (TenantId ar fi null) — filtrul global ar
        // întoarce mereu 0 rânduri. Filtrăm explicit pe userId, care e deja cunoscut.
        await using var scope = _scopeFactory.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await context.Alerte
            .IgnoreQueryFilters()
            .CountAsync(a => !a.EsteSters && a.UtilizatorId == userId && !a.EsteCitita);
    }

    public async Task MarcheazaCititaAsync(Guid alertaId)
    {
        await _currentUserContext.AsigureazaInitializareAsync();

        var alerta = await _context.Alerte.FirstOrDefaultAsync(a => a.Id == alertaId);
        if (alerta is null)
        {
            return;
        }

        alerta.EsteCitita = true;
        alerta.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
    }
}
