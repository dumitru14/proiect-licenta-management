using Microsoft.EntityFrameworkCore;
using ProiectLicenta.Application.Alerte;
using ProiectLicenta.Application.Common.Interfaces;
using ProiectLicenta.Domain.Entities;
using ProiectLicenta.Domain.Enums;
using ProiectLicenta.Infrastructure.Data;

namespace ProiectLicenta.Infrastructure.Services;

public class AlertaService : IAlertaService
{
    private const int ZilePragTermenApropiat = 3;

    private readonly AppDbContext _context;
    private readonly ICurrentUserContext _currentUserContext;

    public AlertaService(AppDbContext context, ICurrentUserContext currentUserContext)
    {
        _context = context;
        _currentUserContext = currentUserContext;
    }

    public async Task GenereazaAlerteAsync()
    {
        await _currentUserContext.AsigureazaInitializareAsync();
        var tenantId = _currentUserContext.TenantId!.Value;
        var userId = _currentUserContext.UserId!.Value;

        var azi = DateTime.UtcNow.Date;
        var pragTermenApropiat = azi.AddDays(ZilePragTermenApropiat);

        var taskuriRelevante = await _context.Taskuri
            .Where(t => t.AsignatUtilizatorId == userId && t.Status != StatusTask.Finalizat)
            .Select(t => new { t.Id, t.Titlu, t.ProiectId, t.DataScadenta })
            .ToListAsync();

        // Nu generăm duplicate la fiecare vizită: o alertă de un anumit tip pt. un task se
        // creează o singură dată, indiferent dacă a fost deja citită.
        var existenteSet = await _context.Alerte
            .Where(a => a.UtilizatorId == userId && a.TaskItemId != null)
            .Select(a => new { TaskItemId = a.TaskItemId!.Value, a.TipAlerta })
            .ToListAsync();
        var existente = existenteSet.Select(a => (a.TaskItemId, a.TipAlerta)).ToHashSet();

        var alerteNoi = new List<Alerta>();

        foreach (var task in taskuriRelevante)
        {
            TipAlerta? tip = null;
            string? mesaj = null;

            if (task.DataScadenta.Date < azi)
            {
                tip = TipAlerta.TaskIntarziat;
                mesaj = $"Task-ul \"{task.Titlu}\" a depășit termenul ({task.DataScadenta:dd.MM.yyyy}).";
            }
            else if (task.DataScadenta.Date <= pragTermenApropiat)
            {
                tip = TipAlerta.TermenApropiat;
                mesaj = $"Task-ul \"{task.Titlu}\" are termen apropiat ({task.DataScadenta:dd.MM.yyyy}).";
            }

            if (tip is null || existente.Contains((task.Id, tip.Value)))
            {
                continue;
            }

            alerteNoi.Add(new Alerta
            {
                TenantId = tenantId,
                UtilizatorId = userId,
                ProiectId = task.ProiectId,
                TaskItemId = task.Id,
                Mesaj = mesaj!,
                TipAlerta = tip.Value,
                DataDeclansare = DateTime.UtcNow
            });
        }

        if (alerteNoi.Count > 0)
        {
            _context.Alerte.AddRange(alerteNoi);
            await _context.SaveChangesAsync();
        }
    }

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

    public async Task<int> GetNumarNecititeAsync()
    {
        await _currentUserContext.AsigureazaInitializareAsync();
        var userId = _currentUserContext.UserId!.Value;

        return await _context.Alerte.CountAsync(a => a.UtilizatorId == userId && !a.EsteCitita);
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
