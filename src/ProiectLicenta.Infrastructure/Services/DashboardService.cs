using Microsoft.EntityFrameworkCore;
using ProiectLicenta.Application.Common.Interfaces;
using ProiectLicenta.Application.Dashboard;
using ProiectLicenta.Domain.Enums;
using ProiectLicenta.Infrastructure.Data;

namespace ProiectLicenta.Infrastructure.Services;

public class DashboardService : IDashboardService
{
    private const int ZilePragTermenApropiat = 7;

    private readonly AppDbContext _context;
    private readonly ICurrentUserContext _currentUserContext;

    public DashboardService(AppDbContext context, ICurrentUserContext currentUserContext)
    {
        _context = context;
        _currentUserContext = currentUserContext;
    }

    public async Task<DashboardDto> GetDashboardAsync()
    {
        await _currentUserContext.AsigureazaInitializareAsync();
        var userId = _currentUserContext.UserId!.Value;

        var azi = DateTime.UtcNow.Date;
        var pragTermenApropiat = azi.AddDays(ZilePragTermenApropiat);

        var proiecteIdAccesibile = await _context.RoluriProiect
            .Where(r => r.UtilizatorId == userId)
            .Select(r => r.ProiectId)
            .ToListAsync();

        var proiecte = await _context.Proiecte
            .Where(p => proiecteIdAccesibile.Contains(p.Id))
            .Select(p => new { p.Id, p.Nume, p.Status, p.BugetPlanificat })
            .ToListAsync();

        var taskuri = await _context.Taskuri
            .Where(t => proiecteIdAccesibile.Contains(t.ProiectId))
            .Select(t => new { t.Id, t.ProiectId, t.Titlu, t.Status, t.DataScadenta })
            .ToListAsync();

        var cheltuieliPeProiect = await _context.CheltuieliProiect
            .Where(c => proiecteIdAccesibile.Contains(c.ProiectId))
            .GroupBy(c => c.ProiectId)
            .Select(g => new { ProiectId = g.Key, Total = g.Sum(c => c.Suma) })
            .ToListAsync();

        var alerteNecitite = await _context.Alerte
            .CountAsync(a => a.UtilizatorId == userId && !a.EsteCitita);

        var proiectNumeById = proiecte.ToDictionary(p => p.Id, p => p.Nume);
        var cheltuitById = cheltuieliPeProiect.ToDictionary(c => c.ProiectId, c => c.Total);

        return new DashboardDto
        {
            ProiecteActive = proiecte.Count(p => p.Status != StatusProiect.Finalizat && p.Status != StatusProiect.Anulat),
            TaskuriDeschise = taskuri.Count(t => t.Status != StatusTask.Finalizat),
            TaskuriIntarziate = taskuri.Count(t => t.Status != StatusTask.Finalizat && t.DataScadenta.Date < azi),
            AlerteNecitite = alerteNecitite,

            ProiectePeStatus = Enum.GetValues<StatusProiect>()
                .Select(s => new ProiectStatusCountDto { Status = s, Numar = proiecte.Count(p => p.Status == s) })
                .Where(dto => dto.Numar > 0)
                .ToList(),

            TaskuriPeStatus = Enum.GetValues<StatusTask>()
                .Select(s => new TaskStatusCountDto { Status = s, Numar = taskuri.Count(t => t.Status == s) })
                .Where(dto => dto.Numar > 0)
                .ToList(),

            BugetPeProiect = proiecte
                .Select(p => new BugetProiectDto
                {
                    ProiectId = p.Id,
                    ProiectNume = p.Nume,
                    BugetPlanificat = p.BugetPlanificat,
                    TotalCheltuit = cheltuitById.GetValueOrDefault(p.Id, 0m)
                })
                .OrderByDescending(b => b.BugetPlanificat)
                .ToList(),

            TaskuriTermenApropiat = taskuri
                .Where(t => t.Status != StatusTask.Finalizat && t.DataScadenta.Date <= pragTermenApropiat)
                .OrderBy(t => t.DataScadenta)
                .Take(10)
                .Select(t => new TaskTermenDto
                {
                    TaskId = t.Id,
                    ProiectId = t.ProiectId,
                    ProiectNume = proiectNumeById.GetValueOrDefault(t.ProiectId, ""),
                    Titlu = t.Titlu,
                    DataScadenta = t.DataScadenta,
                    EsteIntarziat = t.DataScadenta.Date < azi
                })
                .ToList()
        };
    }
}
