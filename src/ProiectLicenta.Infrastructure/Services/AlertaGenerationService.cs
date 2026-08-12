using Microsoft.EntityFrameworkCore;
using ProiectLicenta.Application.Alerte;
using ProiectLicenta.Domain.Entities;
using ProiectLicenta.Domain.Enums;
using ProiectLicenta.Infrastructure.Data;

namespace ProiectLicenta.Infrastructure.Services;

/// <summary>
/// Implementarea IAlertaGenerationService. Spre deosebire de restul serviciilor din
/// Infrastructure, NU folosește ICurrentUserContext — scanează explicit toate
/// tenanții, cu .IgnoreQueryFilters() pe fiecare interogare (vezi decizii-arhitecturale.md
/// #7 pentru motivul exact: filtrul global de tenant depinde de un circuit Blazor
/// autentificat, care nu există când rulează din job-ul de fundal).
/// </summary>
public class AlertaGenerationService : IAlertaGenerationService
{
    private const int ZilePragTermenApropiat = 7;

    private readonly AppDbContext _context;
    private readonly IAlertaNotifier _alertaNotifier;

    public AlertaGenerationService(AppDbContext context, IAlertaNotifier alertaNotifier)
    {
        _context = context;
        _alertaNotifier = alertaNotifier;
    }

    public async Task GenereazaAlerteAsync(CancellationToken cancellationToken = default)
    {
        var alerteNoi = new List<Alerta>();

        await AdaugaAlerteTermeneAsync(alerteNoi, cancellationToken);
        await AdaugaAlerteBugetAsync(alerteNoi, cancellationToken);

        if (alerteNoi.Count > 0)
        {
            _context.Alerte.AddRange(alerteNoi);
            await _context.SaveChangesAsync(cancellationToken);

            // Notificare live: dacă userul vizat are un circuit Blazor activ chiar acum,
            // primește alerta instant (toast + badge), fără să aștepte reîncărcarea
            // paginii /alerte sau următoarea rulare a job-ului.
            foreach (var alerta in alerteNoi)
            {
                await _alertaNotifier.NotificaAsync(alerta.UtilizatorId, new AlertaDto
                {
                    Id = alerta.Id,
                    Mesaj = alerta.Mesaj,
                    TipAlerta = alerta.TipAlerta,
                    EsteCitita = false,
                    DataDeclansare = alerta.DataDeclansare,
                    ProiectId = alerta.ProiectId,
                    TaskItemId = alerta.TaskItemId
                });
            }
        }
    }

    /// <summary>Task-uri neterminate, asignate cuiva, cu termen depășit sau apropiat (toți tenanții).</summary>
    private async Task AdaugaAlerteTermeneAsync(List<Alerta> alerteNoi, CancellationToken cancellationToken)
    {
        var azi = DateTime.UtcNow.Date;
        var pragTermenApropiat = azi.AddDays(ZilePragTermenApropiat);

        // Un task cu mai mulți asignați (TaskAsignat) generează câte o alertă candidată
        // pt. fiecare asignat — SelectMany produce un rând per (task, asignat).
        var taskuri = await _context.Taskuri
            .IgnoreQueryFilters()
            .Where(t => !t.EsteSters && t.Status != StatusTask.Finalizat)
            .SelectMany(t => t.Asignati, (t, a) => new
            {
                t.Id,
                t.TenantId,
                t.ProiectId,
                t.Titlu,
                t.DataScadenta,
                AsignatUtilizatorId = a.UtilizatorId
            })
            .ToListAsync(cancellationToken);

        // Nu generăm duplicate: o alertă de un anumit tip pt. un (user, task) se
        // creează o singură dată, indiferent dacă a fost deja citită.
        var existente = (await _context.Alerte
                .IgnoreQueryFilters()
                .Where(a => !a.EsteSters && a.TaskItemId != null)
                .Select(a => new { a.UtilizatorId, TaskItemId = a.TaskItemId!.Value, a.TipAlerta })
                .ToListAsync(cancellationToken))
            .Select(a => (a.UtilizatorId, a.TaskItemId, a.TipAlerta))
            .ToHashSet();

        foreach (var task in taskuri)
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

            if (tip is null || existente.Contains((task.AsignatUtilizatorId, task.Id, tip.Value)))
            {
                continue;
            }

            alerteNoi.Add(new Alerta
            {
                TenantId = task.TenantId,
                UtilizatorId = task.AsignatUtilizatorId,
                ProiectId = task.ProiectId,
                TaskItemId = task.Id,
                Mesaj = mesaj!,
                TipAlerta = tip.Value,
                DataDeclansare = DateTime.UtcNow
            });
        }
    }

    /// <summary>Proiecte cu cheltuieli peste bugetul planificat — alertă pt. fiecare Owner al proiectului.</summary>
    private async Task AdaugaAlerteBugetAsync(List<Alerta> alerteNoi, CancellationToken cancellationToken)
    {
        var proiecte = await _context.Proiecte
            .IgnoreQueryFilters()
            .Where(p => !p.EsteSters)
            .Select(p => new { p.Id, p.TenantId, p.Nume, p.BugetPlanificat })
            .ToListAsync(cancellationToken);

        var cheltuitPeProiect = (await _context.CheltuieliProiect
                .IgnoreQueryFilters()
                .Where(c => !c.EsteSters)
                .GroupBy(c => c.ProiectId)
                .Select(g => new { ProiectId = g.Key, Total = g.Sum(c => c.Suma) })
                .ToListAsync(cancellationToken))
            .ToDictionary(x => x.ProiectId, x => x.Total);

        var proprietariPeProiect = (await _context.RoluriProiect
                .IgnoreQueryFilters()
                .Where(r => !r.EsteSters && r.Rol == RolProiectTip.Owner)
                .Select(r => new { r.ProiectId, r.UtilizatorId })
                .ToListAsync(cancellationToken))
            .ToLookup(r => r.ProiectId, r => r.UtilizatorId);

        // Nu re-alertăm de fiecare rulare: o singură alertă de buget depășit per
        // (proiect, proprietar), indiferent cât de mult crește ulterior depășirea.
        var existenteBuget = (await _context.Alerte
                .IgnoreQueryFilters()
                .Where(a => !a.EsteSters && a.TipAlerta == TipAlerta.BugetDepasit && a.ProiectId != null)
                .Select(a => new { a.UtilizatorId, ProiectId = a.ProiectId!.Value })
                .ToListAsync(cancellationToken))
            .Select(a => (a.UtilizatorId, a.ProiectId))
            .ToHashSet();

        foreach (var proiect in proiecte)
        {
            var cheltuit = cheltuitPeProiect.GetValueOrDefault(proiect.Id, 0m);
            if (cheltuit <= proiect.BugetPlanificat)
            {
                continue;
            }

            foreach (var proprietarId in proprietariPeProiect[proiect.Id])
            {
                if (existenteBuget.Contains((proprietarId, proiect.Id)))
                {
                    continue;
                }

                alerteNoi.Add(new Alerta
                {
                    TenantId = proiect.TenantId,
                    UtilizatorId = proprietarId,
                    ProiectId = proiect.Id,
                    Mesaj = $"Bugetul proiectului \"{proiect.Nume}\" a fost depășit ({cheltuit:N2} / {proiect.BugetPlanificat:N2} RON).",
                    TipAlerta = TipAlerta.BugetDepasit,
                    DataDeclansare = DateTime.UtcNow
                });
            }
        }
    }
}
