using Microsoft.EntityFrameworkCore;
using ProiectLicenta.Application.Common.Interfaces;
using ProiectLicenta.Application.Taskuri;
using ProiectLicenta.Domain.Entities;
using ProiectLicenta.Domain.Enums;
using ProiectLicenta.Infrastructure.Data;

namespace ProiectLicenta.Infrastructure.Services;

public class WorkLogService : IWorkLogService
{
    private readonly AppDbContext _context;
    private readonly ICurrentUserContext _currentUserContext;

    public WorkLogService(AppDbContext context, ICurrentUserContext currentUserContext)
    {
        _context = context;
        _currentUserContext = currentUserContext;
    }

    public async Task<List<WorkLogDto>> GetWorkLogsByTaskAsync(Guid taskId)
    {
        await _currentUserContext.AsigureazaInitializareAsync();

        return await _context.WorkLogs
            .Where(w => w.TaskItemId == taskId)
            .OrderByDescending(w => w.Data)
            .Select(w => new WorkLogDto
            {
                Id = w.Id,
                Data = w.Data,
                OreLucrate = w.OreLucrate,
                Descriere = w.Descriere,
                UtilizatorNumeComplet = w.Utilizator.Prenume + " " + w.Utilizator.Nume
            })
            .ToListAsync();
    }

    public async Task<decimal> GetTotalOreAsync(Guid taskId)
    {
        await _currentUserContext.AsigureazaInitializareAsync();

        return await _context.WorkLogs
            .Where(w => w.TaskItemId == taskId)
            .SumAsync(w => (decimal?)w.OreLucrate) ?? 0m;
    }

    public async Task<string?> CreateAsync(Guid taskId, WorkLogFormDto dto)
    {
        await _currentUserContext.AsigureazaInitializareAsync();
        var tenantId = _currentUserContext.TenantId!.Value;
        var userId = _currentUserContext.UserId!.Value;

        var task = await _context.Taskuri.AsNoTracking().FirstOrDefaultAsync(t => t.Id == taskId);
        if (task is null)
        {
            return "Taskul nu a fost găsit.";
        }

        if (!await PoateModificaOreleAsync(taskId, task.ProiectId, userId))
        {
            return "Doar persoanele asignate pe acest task sau Owner-ul proiectului pot loga ore.";
        }

        var workLog = new WorkLog
        {
            TenantId = tenantId,
            TaskItemId = taskId,
            UtilizatorId = userId,
            Data = dto.Data,
            OreLucrate = dto.OreLucrate,
            Descriere = dto.Descriere,
            CreatedBy = userId
        };

        _context.WorkLogs.Add(workLog);
        await _context.SaveChangesAsync();
        return null;
    }

    public async Task<string?> DeleteAsync(Guid workLogId)
    {
        await _currentUserContext.AsigureazaInitializareAsync();
        var userId = _currentUserContext.UserId!.Value;

        var workLog = await _context.WorkLogs.FirstOrDefaultAsync(w => w.Id == workLogId);
        if (workLog is null)
        {
            return null;
        }

        var task = await _context.Taskuri.AsNoTracking().FirstOrDefaultAsync(t => t.Id == workLog.TaskItemId);
        if (task is null || !await PoateModificaOreleAsync(workLog.TaskItemId, task.ProiectId, userId))
        {
            return "Doar persoanele asignate pe acest task sau Owner-ul proiectului pot șterge ore.";
        }

        // Hard delete: WorkLog n-are semnificație istorică separată de rândul în sine
        // (spre deosebire de Proiect/Task, care se soft-șterg ca să păstreze relațiile
        // deja create) — la fel ca TaskResursa/RolProiect.
        _context.WorkLogs.Remove(workLog);
        await _context.SaveChangesAsync();
        return null;
    }

    /// <summary>Aceeași regulă ca TaskItemService.PoateModificaOreSauStatusAsync — apelantul e asignat pe task sau Owner pe proiect.</summary>
    private async Task<bool> PoateModificaOreleAsync(Guid taskId, Guid proiectId, Guid userId)
    {
        var esteAsignat = await _context.AsignatiTaskuri
            .AnyAsync(a => a.TaskItemId == taskId && a.UtilizatorId == userId);
        if (esteAsignat)
        {
            return true;
        }

        return await _context.RoluriProiect.AnyAsync(r =>
            r.ProiectId == proiectId && r.UtilizatorId == userId && r.Rol == RolProiectTip.Owner);
    }
}
