using Microsoft.EntityFrameworkCore;
using ProiectLicenta.Application.Common.Interfaces;
using ProiectLicenta.Application.Resurse;
using ProiectLicenta.Application.Taskuri;
using ProiectLicenta.Domain.Entities;
using ProiectLicenta.Infrastructure.Data;

namespace ProiectLicenta.Infrastructure.Services;

public class ResursaService : IResursaService
{
    private readonly AppDbContext _context;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly ITaskItemService _taskItemService;

    public ResursaService(AppDbContext context, ICurrentUserContext currentUserContext, ITaskItemService taskItemService)
    {
        _context = context;
        _currentUserContext = currentUserContext;
        _taskItemService = taskItemService;
    }

    public async Task<List<ResursaDto>> GetResurseTenantCurentAsync()
    {
        await _currentUserContext.AsigureazaInitializareAsync();

        // Proiecția e scrisă direct în Select (nu printr-o metodă helper) ca EF Core
        // s-o poată traduce în SQL — un apel de metodă obișnuită în interiorul unui
        // Select pe IQueryable nu se traduce, ar pica la runtime.
        return await _context.Resurse
            .OrderBy(r => r.Nume)
            .Select(r => new ResursaDto
            {
                Id = r.Id,
                Nume = r.Nume,
                Tip = r.Tip,
                CostPerUnitate = r.CostPerUnitate,
                UnitateMasura = r.UnitateMasura,
                UtilizatorId = r.UtilizatorId,
                UtilizatorNumeComplet = r.Utilizator != null ? r.Utilizator.Prenume + " " + r.Utilizator.Nume : null,
                EsteActiva = r.EsteActiva
            })
            .ToListAsync();
    }

    public async Task<ResursaDto?> GetByIdAsync(Guid resursaId)
    {
        await _currentUserContext.AsigureazaInitializareAsync();

        return await _context.Resurse
            .Where(r => r.Id == resursaId)
            .Select(r => new ResursaDto
            {
                Id = r.Id,
                Nume = r.Nume,
                Tip = r.Tip,
                CostPerUnitate = r.CostPerUnitate,
                UnitateMasura = r.UnitateMasura,
                UtilizatorId = r.UtilizatorId,
                UtilizatorNumeComplet = r.Utilizator != null ? r.Utilizator.Prenume + " " + r.Utilizator.Nume : null,
                EsteActiva = r.EsteActiva
            })
            .FirstOrDefaultAsync();
    }

    public async Task<Guid> CreateAsync(ResursaFormDto dto)
    {
        await _currentUserContext.AsigureazaInitializareAsync();
        var tenantId = _currentUserContext.TenantId!.Value;
        var creatorUserId = _currentUserContext.UserId!.Value;

        var resursa = new Resursa
        {
            TenantId = tenantId,
            Nume = dto.Nume,
            Tip = dto.Tip,
            CostPerUnitate = dto.CostPerUnitate,
            UnitateMasura = dto.UnitateMasura,
            UtilizatorId = dto.UtilizatorId,
            EsteActiva = dto.EsteActiva,
            CreatedBy = creatorUserId
        };

        _context.Resurse.Add(resursa);
        await _context.SaveChangesAsync();
        return resursa.Id;
    }

    public async Task UpdateAsync(Guid resursaId, ResursaFormDto dto)
    {
        await _currentUserContext.AsigureazaInitializareAsync();
        var modificatDe = _currentUserContext.UserId!.Value;

        var resursa = await _context.Resurse.FirstOrDefaultAsync(r => r.Id == resursaId);
        if (resursa is null)
        {
            return;
        }

        resursa.Nume = dto.Nume;
        resursa.Tip = dto.Tip;
        resursa.CostPerUnitate = dto.CostPerUnitate;
        resursa.UnitateMasura = dto.UnitateMasura;
        resursa.UtilizatorId = dto.UtilizatorId;
        resursa.EsteActiva = dto.EsteActiva;
        resursa.UpdatedAt = DateTime.UtcNow;
        resursa.ModifiedBy = modificatDe;

        await _context.SaveChangesAsync();
    }

    public async Task SoftDeleteAsync(Guid resursaId)
    {
        await _currentUserContext.AsigureazaInitializareAsync();
        var stersDe = _currentUserContext.UserId!.Value;

        var resursa = await _context.Resurse.FirstOrDefaultAsync(r => r.Id == resursaId);
        if (resursa is null)
        {
            return;
        }

        resursa.EsteSters = true;
        resursa.UpdatedAt = DateTime.UtcNow;
        resursa.ModifiedBy = stersDe;

        await _context.SaveChangesAsync();
    }

    public async Task<List<TaskResursaDto>> GetAlocariAsync(Guid taskId)
    {
        await _currentUserContext.AsigureazaInitializareAsync();

        return await _context.TaskResurse
            .Where(tr => tr.TaskItemId == taskId)
            .OrderBy(tr => tr.Resursa.Nume)
            .Select(tr => new TaskResursaDto
            {
                Id = tr.Id,
                ResursaId = tr.ResursaId,
                ResursaNume = tr.Resursa.Nume,
                UnitateMasura = tr.Resursa.UnitateMasura,
                CantitateAlocata = tr.CantitateAlocata,
                CostEstimat = tr.CostEstimat
            })
            .ToListAsync();
    }

    public async Task<string?> AlocaResursaAsync(Guid taskId, Guid resursaId, decimal cantitate)
    {
        await _currentUserContext.AsigureazaInitializareAsync();
        var tenantId = _currentUserContext.TenantId!.Value;

        if (!await _taskItemService.AreAccesCompletAsync(taskId))
        {
            return "Doar persoanele asignate pe acest task sau Owner-ul proiectului pot aloca resurse.";
        }

        if (cantitate <= 0)
        {
            return "Cantitatea alocată trebuie să fie pozitivă.";
        }

        var existaDeja = await _context.TaskResurse.AnyAsync(tr =>
            tr.TaskItemId == taskId && tr.ResursaId == resursaId);
        if (existaDeja)
        {
            return "Această resursă este deja alocată pe task.";
        }

        var resursa = await _context.Resurse.AsNoTracking().FirstOrDefaultAsync(r => r.Id == resursaId);
        if (resursa is null)
        {
            return "Resursa nu a fost găsită.";
        }

        _context.TaskResurse.Add(new TaskResursa
        {
            TenantId = tenantId,
            TaskItemId = taskId,
            ResursaId = resursaId,
            CantitateAlocata = cantitate,
            CostEstimat = cantitate * resursa.CostPerUnitate
        });

        await _context.SaveChangesAsync();
        return null;
    }

    public async Task<string?> RemoveAlocareAsync(Guid alocareId)
    {
        await _currentUserContext.AsigureazaInitializareAsync();

        var alocare = await _context.TaskResurse.FirstOrDefaultAsync(tr => tr.Id == alocareId);
        if (alocare is null)
        {
            return null;
        }

        if (!await _taskItemService.AreAccesCompletAsync(alocare.TaskItemId))
        {
            return "Doar persoanele asignate pe acest task sau Owner-ul proiectului pot șterge alocări.";
        }

        _context.TaskResurse.Remove(alocare);
        await _context.SaveChangesAsync();
        return null;
    }
}
