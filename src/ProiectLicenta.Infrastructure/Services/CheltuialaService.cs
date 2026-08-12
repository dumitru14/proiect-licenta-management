using Microsoft.EntityFrameworkCore;
using ProiectLicenta.Application.Common.Interfaces;
using ProiectLicenta.Application.Costuri;
using ProiectLicenta.Domain.Entities;
using ProiectLicenta.Domain.Enums;
using ProiectLicenta.Infrastructure.Data;

namespace ProiectLicenta.Infrastructure.Services;

public class CheltuialaService : ICheltuialaService
{
    private readonly AppDbContext _context;
    private readonly ICurrentUserContext _currentUserContext;

    public CheltuialaService(AppDbContext context, ICurrentUserContext currentUserContext)
    {
        _context = context;
        _currentUserContext = currentUserContext;
    }

    public async Task<List<CheltuialaDto>> GetCheltuieliByProiectAsync(Guid proiectId)
    {
        await _currentUserContext.AsigureazaInitializareAsync();

        return await _context.CheltuieliProiect
            .Where(c => c.ProiectId == proiectId)
            .OrderByDescending(c => c.DataCheltuiala)
            .Select(c => new CheltuialaDto
            {
                Id = c.Id,
                Descriere = c.Descriere,
                Suma = c.Suma,
                DataCheltuiala = c.DataCheltuiala,
                Categorie = c.Categorie,
                TaskItemId = c.TaskItemId,
                TaskItemTitlu = c.TaskItem != null ? c.TaskItem.Titlu : null
            })
            .ToListAsync();
    }

    public async Task<Guid> CreateAsync(Guid proiectId, CheltuialaFormDto dto)
    {
        await _currentUserContext.AsigureazaInitializareAsync();
        var tenantId = _currentUserContext.TenantId!.Value;
        var creatorUserId = _currentUserContext.UserId!.Value;

        var cheltuiala = new CheltuialaProiect
        {
            TenantId = tenantId,
            ProiectId = proiectId,
            TaskItemId = dto.TaskItemId,
            Descriere = dto.Descriere,
            Suma = dto.Suma,
            DataCheltuiala = dto.DataCheltuiala,
            Categorie = dto.Categorie,
            CreatedBy = creatorUserId
        };

        _context.CheltuieliProiect.Add(cheltuiala);
        _context.InregistreazaAudit(tenantId, creatorUserId, proiectId, "CheltuialaProiect", cheltuiala.Id, TipActiuneAudit.Creare);
        await _context.SaveChangesAsync();
        return cheltuiala.Id;
    }

    public async Task DeleteAsync(Guid cheltuialaId)
    {
        await _currentUserContext.AsigureazaInitializareAsync();
        var stersDe = _currentUserContext.UserId!.Value;

        var cheltuiala = await _context.CheltuieliProiect.FirstOrDefaultAsync(c => c.Id == cheltuialaId);
        if (cheltuiala is null)
        {
            return;
        }

        cheltuiala.EsteSters = true;
        cheltuiala.UpdatedAt = DateTime.UtcNow;
        cheltuiala.ModifiedBy = stersDe;

        _context.InregistreazaAudit(cheltuiala.TenantId, stersDe, cheltuiala.ProiectId, "CheltuialaProiect", cheltuiala.Id, TipActiuneAudit.Stergere);

        await _context.SaveChangesAsync();
    }

    public async Task<CosturiSumarDto> GetSumarCosturiAsync(Guid proiectId)
    {
        await _currentUserContext.AsigureazaInitializareAsync();

        var bugetPlanificat = await _context.Proiecte
            .Where(p => p.Id == proiectId)
            .Select(p => p.BugetPlanificat)
            .FirstOrDefaultAsync();

        var totalCheltuit = await _context.CheltuieliProiect
            .Where(c => c.ProiectId == proiectId)
            .SumAsync(c => (decimal?)c.Suma) ?? 0m;

        var totalEstimatResurse = await _context.TaskResurse
            .Where(tr => tr.TaskItem.ProiectId == proiectId)
            .SumAsync(tr => (decimal?)tr.CostEstimat) ?? 0m;

        var totalOreEstimate = await _context.Taskuri
            .Where(t => t.ProiectId == proiectId)
            .SumAsync(t => (decimal?)t.OreEstimate) ?? 0m;

        var totalOreLucrate = await _context.WorkLogs
            .Where(w => w.TaskItem.ProiectId == proiectId)
            .SumAsync(w => (decimal?)w.OreLucrate) ?? 0m;

        return new CosturiSumarDto
        {
            BugetPlanificat = bugetPlanificat,
            TotalCheltuit = totalCheltuit,
            TotalEstimatResurse = totalEstimatResurse,
            TotalOreEstimate = totalOreEstimate,
            TotalOreLucrate = totalOreLucrate
        };
    }
}
