using Microsoft.EntityFrameworkCore;
using ProiectLicenta.Application.Common.Interfaces;
using ProiectLicenta.Application.Taskuri;
using ProiectLicenta.Domain.Entities;
using ProiectLicenta.Domain.Enums;
using ProiectLicenta.Infrastructure.Data;

namespace ProiectLicenta.Infrastructure.Services;

public class TaskItemService : ITaskItemService
{
    private readonly AppDbContext _context;
    private readonly ICurrentUserContext _currentUserContext;

    public TaskItemService(AppDbContext context, ICurrentUserContext currentUserContext)
    {
        _context = context;
        _currentUserContext = currentUserContext;
    }

    /// <summary>
    /// Procentul implicit asociat unui status — % Finalizare urmărește automat statusul,
    /// nu mai e un câmp liber. Blocat nu are un procent implicit (un task se poate bloca
    /// la orice stadiu de progres), deci păstrează valoarea anterioară.
    /// </summary>
    private static int? ProcentImplicitPentruStatus(StatusTask status) => status switch
    {
        StatusTask.DeFacut => 0,
        StatusTask.InLucru => 50,
        StatusTask.InRevizuire => 80,
        StatusTask.Finalizat => 100,
        _ => null
    };

    public async Task<List<TaskItemDto>> GetTaskuriByProiectAsync(Guid proiectId)
    {
        await _currentUserContext.AsigureazaInitializareAsync();

        // Proiecția e scrisă direct în Select (nu printr-o metodă helper) ca EF Core
        // s-o poată traduce în SQL — un apel de metodă obișnuită în interiorul unui
        // Select pe IQueryable nu se traduce, ar pica la runtime.
        return await _context.Taskuri
            .Where(t => t.ProiectId == proiectId)
            .OrderBy(t => t.DataInceput)
            .Select(t => new TaskItemDto
            {
                Id = t.Id,
                ProiectId = t.ProiectId,
                ParentTaskId = t.ParentTaskId,
                ParentTaskTitlu = t.ParentTask != null ? t.ParentTask.Titlu : null,
                Titlu = t.Titlu,
                Descriere = t.Descriere,
                DataInceput = t.DataInceput,
                DataScadenta = t.DataScadenta,
                DataFinalizareReala = t.DataFinalizareReala,
                Status = t.Status,
                Prioritate = t.Prioritate,
                ProcentFinalizare = t.ProcentFinalizare,
                EsteMilestone = t.EsteMilestone,
                OreEstimate = t.OreEstimate,
                AsignatUtilizatorId = t.AsignatUtilizatorId,
                AsignatNumeComplet = t.AsignatUtilizator != null
                    ? t.AsignatUtilizator.Prenume + " " + t.AsignatUtilizator.Nume
                    : null
            })
            .ToListAsync();
    }

    public async Task<TaskItemDto?> GetByIdAsync(Guid taskId)
    {
        await _currentUserContext.AsigureazaInitializareAsync();

        var task = await _context.Taskuri.AsNoTracking().FirstOrDefaultAsync(t => t.Id == taskId);
        return task is null ? null : await IncarcaDtoAsync(task);
    }

    public async Task<Guid> CreateAsync(Guid proiectId, TaskItemFormDto dto)
    {
        await _currentUserContext.AsigureazaInitializareAsync();
        var tenantId = _currentUserContext.TenantId!.Value;
        var creatorUserId = _currentUserContext.UserId!.Value;

        var task = new TaskItem
        {
            TenantId = tenantId,
            ProiectId = proiectId,
            ParentTaskId = dto.ParentTaskId,
            Titlu = dto.Titlu,
            Descriere = dto.Descriere,
            DataInceput = dto.DataInceput,
            DataScadenta = dto.DataScadenta,
            Status = dto.Status,
            Prioritate = dto.Prioritate,
            ProcentFinalizare = dto.ProcentFinalizare,
            EsteMilestone = dto.EsteMilestone,
            OreEstimate = dto.OreEstimate,
            AsignatUtilizatorId = dto.AsignatUtilizatorId,
            CreatedBy = creatorUserId
        };

        _context.Taskuri.Add(task);
        await _context.SaveChangesAsync();

        // Un task nou pe un proiect deja finalizat (automat) înseamnă că a mai apărut
        // muncă neterminată — verificăm și eventual redeschidem, vezi metoda pt. detalii.
        await VerificaAutomatizareFinalizareAsync(proiectId);

        return task.Id;
    }

    public async Task UpdateAsync(Guid taskId, TaskItemFormDto dto)
    {
        await _currentUserContext.AsigureazaInitializareAsync();
        var modificatDe = _currentUserContext.UserId!.Value;

        var task = await _context.Taskuri.FirstOrDefaultAsync(t => t.Id == taskId);
        if (task is null)
        {
            return;
        }

        task.ParentTaskId = dto.ParentTaskId;
        task.Titlu = dto.Titlu;
        task.Descriere = dto.Descriere;
        task.DataInceput = dto.DataInceput;
        task.DataScadenta = dto.DataScadenta;
        task.Status = dto.Status;
        task.Prioritate = dto.Prioritate;
        task.ProcentFinalizare = ProcentImplicitPentruStatus(dto.Status) ?? dto.ProcentFinalizare;
        task.EsteMilestone = dto.EsteMilestone;
        task.OreEstimate = dto.OreEstimate;
        task.AsignatUtilizatorId = dto.AsignatUtilizatorId;
        task.UpdatedAt = DateTime.UtcNow;
        task.ModifiedBy = modificatDe;

        if (task.Status == StatusTask.Finalizat)
        {
            task.DataFinalizareReala ??= DateTime.UtcNow;
        }

        await _context.SaveChangesAsync();
        await VerificaAutomatizareFinalizareAsync(task.ProiectId);
    }

    public async Task<string?> ActualizeazaProgramareAsync(Guid taskId, DateTime dataInceput, DateTime dataScadenta)
    {
        await _currentUserContext.AsigureazaInitializareAsync();
        var modificatDe = _currentUserContext.UserId!.Value;

        if (dataScadenta.Date < dataInceput.Date)
        {
            return "Data de scadență nu poate fi înainte de data de început.";
        }

        var task = await _context.Taskuri.FirstOrDefaultAsync(t => t.Id == taskId);
        if (task is null)
        {
            return "Taskul nu a fost găsit.";
        }

        task.DataInceput = dataInceput.Date;
        task.DataScadenta = dataScadenta.Date;
        task.UpdatedAt = DateTime.UtcNow;
        task.ModifiedBy = modificatDe;

        await _context.SaveChangesAsync();
        return null;
    }

    public async Task ActualizeazaStatusAsync(Guid taskId, StatusTask statusNou)
    {
        await _currentUserContext.AsigureazaInitializareAsync();
        var modificatDe = _currentUserContext.UserId!.Value;

        var task = await _context.Taskuri.FirstOrDefaultAsync(t => t.Id == taskId);
        if (task is null)
        {
            return;
        }

        task.Status = statusNou;
        task.UpdatedAt = DateTime.UtcNow;
        task.ModifiedBy = modificatDe;

        var procentImplicit = ProcentImplicitPentruStatus(statusNou);
        if (procentImplicit is not null)
        {
            task.ProcentFinalizare = procentImplicit.Value;
        }

        if (task.Status == StatusTask.Finalizat)
        {
            task.DataFinalizareReala ??= DateTime.UtcNow;
        }

        await _context.SaveChangesAsync();
        await VerificaAutomatizareFinalizareAsync(task.ProiectId);
    }

    public async Task SoftDeleteAsync(Guid taskId)
    {
        await _currentUserContext.AsigureazaInitializareAsync();
        var stersDe = _currentUserContext.UserId!.Value;

        var task = await _context.Taskuri.FirstOrDefaultAsync(t => t.Id == taskId);
        if (task is null)
        {
            return;
        }

        task.EsteSters = true;
        task.UpdatedAt = DateTime.UtcNow;
        task.ModifiedBy = stersDe;

        await _context.SaveChangesAsync();
    }

    public async Task<List<(Guid Id, string Titlu)>> GetTaskuriPentruSelectieAsync(Guid proiectId, Guid excludeTaskId)
    {
        await _currentUserContext.AsigureazaInitializareAsync();

        return await _context.Taskuri
            .Where(t => t.ProiectId == proiectId && t.Id != excludeTaskId)
            .OrderBy(t => t.Titlu)
            .Select(t => new ValueTuple<Guid, string>(t.Id, t.Titlu))
            .ToListAsync();
    }

    public async Task<List<TaskDependencyDto>> GetDependenteAsync(Guid proiectId)
    {
        await _currentUserContext.AsigureazaInitializareAsync();

        return await _context.DependenteTaskuri
            .Where(d => d.PredecesorTask.ProiectId == proiectId)
            .OrderBy(d => d.PredecesorTask.Titlu)
            .Select(d => new TaskDependencyDto
            {
                Id = d.Id,
                PredecesorTaskId = d.PredecesorTaskId,
                PredecesorTitlu = d.PredecesorTask.Titlu,
                SuccesorTaskId = d.SuccesorTaskId,
                SuccesorTitlu = d.SuccesorTask.Titlu,
                TipDependenta = d.TipDependenta,
                IntarziereZile = d.IntarziereZile
            })
            .ToListAsync();
    }

    public async Task<string?> AddDependencyAsync(
        Guid predecesorTaskId, Guid succesorTaskId, TipDependentaTask tip, int intarziereZile)
    {
        await _currentUserContext.AsigureazaInitializareAsync();
        var tenantId = _currentUserContext.TenantId!.Value;

        if (predecesorTaskId == succesorTaskId)
        {
            return "Un task nu poate depinde de el însuși.";
        }

        var existaDeja = await _context.DependenteTaskuri.AnyAsync(d =>
            d.PredecesorTaskId == predecesorTaskId && d.SuccesorTaskId == succesorTaskId);
        if (existaDeja)
        {
            return "Această dependență există deja.";
        }

        _context.DependenteTaskuri.Add(new TaskDependency
        {
            TenantId = tenantId,
            PredecesorTaskId = predecesorTaskId,
            SuccesorTaskId = succesorTaskId,
            TipDependenta = tip,
            IntarziereZile = intarziereZile
        });

        await _context.SaveChangesAsync();
        return null;
    }

    public async Task RemoveDependencyAsync(Guid dependencyId)
    {
        await _currentUserContext.AsigureazaInitializareAsync();

        var dependenta = await _context.DependenteTaskuri.FirstOrDefaultAsync(d => d.Id == dependencyId);
        if (dependenta is null)
        {
            return;
        }

        _context.DependenteTaskuri.Remove(dependenta);
        await _context.SaveChangesAsync();
    }

    /// <summary>
    /// Automatizare hardcodată (contribuția "automatizare" a temei): dacă toate taskurile
    /// unui proiect sunt Finalizate, proiectul trece automat la StatusProiect.Finalizat.
    /// Declanșată după orice creare/schimbare de status de task, din CreateAsync/
    /// UpdateAsync/ActualizeazaStatusAsync mai sus.
    ///
    /// Simetric: dacă un proiect finalizat *automat* (Proiect.FinalizatAutomat) ajunge să
    /// aibă un task neterminat (ex: se adaugă un task nou, sau un task e redeschis), se
    /// întoarce automat la StatusProiect.InDesfasurare — altfel ar rămâne blocat pe
    /// "Finalizat" cu muncă neterminată în el. O finalizare MANUALĂ (din formularul de
    /// proiect, vezi ProiectService.UpdateAsync) nu are FinalizatAutomat, deci nu e
    /// niciodată redeschisă automat — respectăm decizia explicită a Owner-ului.
    /// </summary>
    private async Task VerificaAutomatizareFinalizareAsync(Guid proiectId)
    {
        var proiect = await _context.Proiecte.FirstOrDefaultAsync(p => p.Id == proiectId);
        if (proiect is null)
        {
            return;
        }

        var statusuriTaskuri = await _context.Taskuri
            .Where(t => t.ProiectId == proiectId)
            .Select(t => t.Status)
            .ToListAsync();

        // Un proiect fără taskuri nu poate fi "complet" automat — n-are nicio muncă
        // înregistrată de finalizat.
        var toateFinalizate = statusuriTaskuri.Count > 0 && statusuriTaskuri.All(s => s == StatusTask.Finalizat);

        if (toateFinalizate && proiect.Status != StatusProiect.Finalizat)
        {
            proiect.Status = StatusProiect.Finalizat;
            proiect.FinalizatAutomat = true;
            proiect.DataFinalizareReala ??= DateTime.UtcNow;
            proiect.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
        }
        else if (!toateFinalizate && proiect.Status == StatusProiect.Finalizat && proiect.FinalizatAutomat)
        {
            proiect.Status = StatusProiect.InDesfasurare;
            proiect.FinalizatAutomat = false;
            proiect.DataFinalizareReala = null;
            proiect.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
        }
    }

    private async Task<TaskItemDto> IncarcaDtoAsync(TaskItem task)
    {
        string? parentTitlu = null;
        if (task.ParentTaskId is not null)
        {
            parentTitlu = await _context.Taskuri
                .Where(t => t.Id == task.ParentTaskId)
                .Select(t => t.Titlu)
                .FirstOrDefaultAsync();
        }

        string? asignatNume = null;
        if (task.AsignatUtilizatorId is not null)
        {
            asignatNume = await _context.Users
                .Where(u => u.Id == task.AsignatUtilizatorId)
                .Select(u => u.Prenume + " " + u.Nume)
                .FirstOrDefaultAsync();
        }

        return new TaskItemDto
        {
            Id = task.Id,
            ProiectId = task.ProiectId,
            ParentTaskId = task.ParentTaskId,
            ParentTaskTitlu = parentTitlu,
            Titlu = task.Titlu,
            Descriere = task.Descriere,
            DataInceput = task.DataInceput,
            DataScadenta = task.DataScadenta,
            DataFinalizareReala = task.DataFinalizareReala,
            Status = task.Status,
            Prioritate = task.Prioritate,
            ProcentFinalizare = task.ProcentFinalizare,
            EsteMilestone = task.EsteMilestone,
            OreEstimate = task.OreEstimate,
            AsignatUtilizatorId = task.AsignatUtilizatorId,
            AsignatNumeComplet = asignatNume
        };
    }
}
