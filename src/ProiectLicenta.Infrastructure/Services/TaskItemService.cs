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
                Titlu = t.Titlu,
                Descriere = t.Descriere,
                DataInceput = t.DataInceput,
                DataScadenta = t.DataScadenta,
                DataFinalizareReala = t.DataFinalizareReala,
                Status = t.Status,
                Prioritate = t.Prioritate,
                ProcentFinalizare = t.ProcentFinalizare,
                OreEstimate = t.OreEstimate,
                Asignati = t.Asignati.Select(a => new AsignatTaskDto
                {
                    UtilizatorId = a.UtilizatorId,
                    NumeComplet = a.Utilizator.Prenume + " " + a.Utilizator.Nume
                }).ToList()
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
            Titlu = dto.Titlu,
            Descriere = dto.Descriere,
            DataInceput = dto.DataInceput,
            DataScadenta = dto.DataScadenta,
            Status = dto.Status,
            Prioritate = dto.Prioritate,
            ProcentFinalizare = dto.ProcentFinalizare,
            OreEstimate = dto.OreEstimate,
            CreatedBy = creatorUserId
        };

        foreach (var utilizatorId in dto.AsignatiIds.Distinct())
        {
            task.Asignati.Add(new TaskAsignat
            {
                TenantId = tenantId,
                TaskItemId = task.Id,
                UtilizatorId = utilizatorId,
                CreatedBy = creatorUserId
            });
        }

        _context.Taskuri.Add(task);
        _context.InregistreazaAudit(tenantId, creatorUserId, proiectId, "TaskItem", task.Id, TipActiuneAudit.Creare);
        await _context.SaveChangesAsync();

        // Un task nou pe un proiect deja finalizat (automat) înseamnă că a mai apărut
        // muncă neterminată — verificăm și eventual redeschidem, vezi metoda pt. detalii.
        await VerificaAutomatizareFinalizareAsync(proiectId);

        return task.Id;
    }

    public async Task<string?> UpdateAsync(Guid taskId, TaskItemFormDto dto)
    {
        await _currentUserContext.AsigureazaInitializareAsync();
        var modificatDe = _currentUserContext.UserId!.Value;

        var task = await _context.Taskuri.Include(t => t.Asignati).FirstOrDefaultAsync(t => t.Id == taskId);
        if (task is null)
        {
            return "Taskul nu a fost găsit.";
        }

        // Un Contributor neasignat pe task (și neOwner pe proiect) nu poate edita NIMIC pe
        // task — nu doar statusul/orele, ca înainte. Verificat ÎNAINTE de orice modificare,
        // ca să nu salvăm parțial când respingem cererea.
        if (!await AreAccesCompletAsync(task.Id, task.ProiectId, modificatDe))
        {
            return "Doar persoanele asignate pe acest task sau Owner-ul proiectului pot edita acest task.";
        }

        task.Titlu = dto.Titlu;
        task.Descriere = dto.Descriere;
        task.DataInceput = dto.DataInceput;
        task.DataScadenta = dto.DataScadenta;
        task.Status = dto.Status;
        task.Prioritate = dto.Prioritate;
        task.ProcentFinalizare = ProcentImplicitPentruStatus(dto.Status) ?? dto.ProcentFinalizare;
        task.OreEstimate = dto.OreEstimate;
        task.UpdatedAt = DateTime.UtcNow;
        task.ModifiedBy = modificatDe;

        SincronizeazaAsignati(task, dto.AsignatiIds, modificatDe);

        if (task.Status == StatusTask.Finalizat)
        {
            task.DataFinalizareReala ??= DateTime.UtcNow;
        }

        _context.InregistreazaAudit(task.TenantId, modificatDe, task.ProiectId, "TaskItem", task.Id, TipActiuneAudit.Modificare);

        await _context.SaveChangesAsync();
        await VerificaAutomatizareFinalizareAsync(task.ProiectId);
        return null;
    }

    /// <summary>Aliniază TaskAsignat la lista nouă de id-uri: adaugă lipsă, șterge cele scoase.</summary>
    private void SincronizeazaAsignati(TaskItem task, List<Guid> asignatiIdsNoi, Guid modificatDe)
    {
        var curenti = task.Asignati.Select(a => a.UtilizatorId).ToHashSet();
        var noi = asignatiIdsNoi.ToHashSet();

        foreach (var asignare in task.Asignati.Where(a => !noi.Contains(a.UtilizatorId)).ToList())
        {
            _context.AsignatiTaskuri.Remove(asignare);
        }

        foreach (var utilizatorId in noi.Except(curenti))
        {
            // _context.AsignatiTaskuri.Add(...), nu task.Asignati.Add(...): task e deja
            // tracked (încărcat mai sus) — adăugarea doar prin colecția de navigare NU e
            // detectată fiabil ca Added de EF Core (apare ca Modified, cu update pe un rând
            // inexistent → DbUpdateConcurrencyException), la fel ca la TaskResursa (vezi
            // ResursaService.AlocaResursaAsync, același model).
            _context.AsignatiTaskuri.Add(new TaskAsignat
            {
                TenantId = task.TenantId,
                TaskItemId = task.Id,
                UtilizatorId = utilizatorId,
                CreatedBy = modificatDe
            });
        }
    }

    /// <summary>
    /// Condiția care deblochează accesul complet la task: apelantul e asignat pe task,
    /// SAU e Owner pe proiectul taskului. Folosită atât pentru editare (orice câmp), cât
    /// și pentru vizualizarea/editarea dependențelor, resurselor, orelor și comentariilor
    /// — vezi ITaskItemService.AreAccesCompletAsync.
    /// </summary>
    private async Task<bool> AreAccesCompletAsync(Guid taskId, Guid proiectId, Guid userId)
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

    public async Task<bool> AreAccesCompletAsync(Guid taskId)
    {
        await _currentUserContext.AsigureazaInitializareAsync();
        var userId = _currentUserContext.UserId!.Value;

        var proiectId = await _context.Taskuri
            .Where(t => t.Id == taskId)
            .Select(t => t.ProiectId)
            .FirstOrDefaultAsync();

        return await AreAccesCompletAsync(taskId, proiectId, userId);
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

        _context.InregistreazaAudit(task.TenantId, modificatDe, task.ProiectId, "TaskItem", task.Id, TipActiuneAudit.Modificare);

        await _context.SaveChangesAsync();
        return null;
    }

    public async Task<string?> ActualizeazaStatusAsync(Guid taskId, StatusTask statusNou)
    {
        await _currentUserContext.AsigureazaInitializareAsync();
        var modificatDe = _currentUserContext.UserId!.Value;

        var task = await _context.Taskuri.FirstOrDefaultAsync(t => t.Id == taskId);
        if (task is null)
        {
            return "Taskul nu a fost găsit.";
        }

        if (task.Status != statusNou && !await AreAccesCompletAsync(taskId, task.ProiectId, modificatDe))
        {
            return "Doar persoanele asignate pe acest task sau Owner-ul proiectului pot schimba statusul.";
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

        _context.InregistreazaAudit(task.TenantId, modificatDe, task.ProiectId, "TaskItem", task.Id, TipActiuneAudit.Modificare);

        await _context.SaveChangesAsync();
        await VerificaAutomatizareFinalizareAsync(task.ProiectId);
        return null;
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

        _context.InregistreazaAudit(task.TenantId, stersDe, task.ProiectId, "TaskItem", task.Id, TipActiuneAudit.Stergere);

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
        var userId = _currentUserContext.UserId!.Value;

        if (predecesorTaskId == succesorTaskId)
        {
            return "Un task nu poate depinde de el însuși.";
        }

        // Dependența se adaugă din pagina taskului succesor ("acest task depinde de...") —
        // accesul complet pe ACEL task guvernează, la fel ca la editarea celorlalte câmpuri.
        var proiectId = await _context.Taskuri
            .Where(t => t.Id == succesorTaskId)
            .Select(t => t.ProiectId)
            .FirstOrDefaultAsync();
        if (!await AreAccesCompletAsync(succesorTaskId, proiectId, userId))
        {
            return "Doar persoanele asignate pe acest task sau Owner-ul proiectului pot adăuga dependențe.";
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

    public async Task<string?> RemoveDependencyAsync(Guid dependencyId)
    {
        await _currentUserContext.AsigureazaInitializareAsync();
        var userId = _currentUserContext.UserId!.Value;

        var dependenta = await _context.DependenteTaskuri
            .Include(d => d.PredecesorTask)
            .Include(d => d.SuccesorTask)
            .FirstOrDefaultAsync(d => d.Id == dependencyId);
        if (dependenta is null)
        {
            return null;
        }

        // Ștergerea poate porni din pagina oricăruia dintre cele două taskuri legate
        // (secțiunea "Acest task depinde de" SAU "Blochează") — accesul complet pe
        // ORICARE dintre ele e suficient.
        var areAcces = await AreAccesCompletAsync(dependenta.PredecesorTaskId, dependenta.PredecesorTask.ProiectId, userId)
            || await AreAccesCompletAsync(dependenta.SuccesorTaskId, dependenta.SuccesorTask.ProiectId, userId);
        if (!areAcces)
        {
            return "Doar persoanele asignate pe unul din cele două taskuri sau Owner-ul proiectului pot șterge dependența.";
        }

        _context.DependenteTaskuri.Remove(dependenta);
        await _context.SaveChangesAsync();
        return null;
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
        var asignati = await _context.AsignatiTaskuri
            .Where(a => a.TaskItemId == task.Id)
            .Select(a => new AsignatTaskDto
            {
                UtilizatorId = a.UtilizatorId,
                NumeComplet = a.Utilizator.Prenume + " " + a.Utilizator.Nume
            })
            .ToListAsync();

        return new TaskItemDto
        {
            Id = task.Id,
            ProiectId = task.ProiectId,
            Titlu = task.Titlu,
            Descriere = task.Descriere,
            DataInceput = task.DataInceput,
            DataScadenta = task.DataScadenta,
            DataFinalizareReala = task.DataFinalizareReala,
            Status = task.Status,
            Prioritate = task.Prioritate,
            ProcentFinalizare = task.ProcentFinalizare,
            OreEstimate = task.OreEstimate,
            Asignati = asignati
        };
    }
}
