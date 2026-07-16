using Microsoft.EntityFrameworkCore;
using ProiectLicenta.Application.Common.Interfaces;
using ProiectLicenta.Application.Proiecte;
using ProiectLicenta.Domain.Entities;
using ProiectLicenta.Domain.Enums;
using ProiectLicenta.Infrastructure.Data;

namespace ProiectLicenta.Infrastructure.Services;

public class ProiectService : IProiectService
{
    private readonly AppDbContext _context;
    private readonly ICurrentUserContext _currentUserContext;

    public ProiectService(AppDbContext context, ICurrentUserContext currentUserContext)
    {
        _context = context;
        _currentUserContext = currentUserContext;
    }

    public async Task<List<ProiectListItemDto>> GetProiecteAccesibileAsync()
    {
        await _currentUserContext.AsigureazaInitializareAsync();
        var userId = _currentUserContext.UserId!.Value;

        // RoluriProiect are deja filtrul global de tenant+soft-delete aplicat — un user
        // nu poate avea niciodată aici un rând dintr-un alt tenant.
        return await _context.RoluriProiect
            .Where(r => r.UtilizatorId == userId)
            .OrderBy(r => r.Proiect.Nume)
            .Select(r => new ProiectListItemDto
            {
                Id = r.Proiect.Id,
                Nume = r.Proiect.Nume,
                Status = r.Proiect.Status,
                Prioritate = r.Proiect.Prioritate,
                DataFinalizarePlanificata = r.Proiect.DataFinalizarePlanificata,
                RolCurent = r.Rol
            })
            .ToListAsync();
    }

    public async Task<ProiectDto?> GetByIdAsync(Guid proiectId)
    {
        await _currentUserContext.AsigureazaInitializareAsync();
        var userId = _currentUserContext.UserId!.Value;

        var rolProiect = await _context.RoluriProiect
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.ProiectId == proiectId && r.UtilizatorId == userId);

        if (rolProiect is null)
        {
            return null;
        }

        var proiect = await _context.Proiecte.AsNoTracking().FirstOrDefaultAsync(p => p.Id == proiectId);
        if (proiect is null)
        {
            return null;
        }

        return new ProiectDto
        {
            Id = proiect.Id,
            Nume = proiect.Nume,
            Descriere = proiect.Descriere,
            DataInceput = proiect.DataInceput,
            DataFinalizarePlanificata = proiect.DataFinalizarePlanificata,
            DataFinalizareReala = proiect.DataFinalizareReala,
            Status = proiect.Status,
            Prioritate = proiect.Prioritate,
            BugetPlanificat = proiect.BugetPlanificat,
            RolCurent = rolProiect.Rol
        };
    }

    public async Task<Guid> CreateAsync(ProiectFormDto dto)
    {
        await _currentUserContext.AsigureazaInitializareAsync();
        var tenantId = _currentUserContext.TenantId!.Value;
        var creatorUserId = _currentUserContext.UserId!.Value;

        var proiect = new Proiect
        {
            TenantId = tenantId,
            Nume = dto.Nume,
            Descriere = dto.Descriere,
            DataInceput = dto.DataInceput,
            DataFinalizarePlanificata = dto.DataFinalizarePlanificata,
            Status = dto.Status,
            Prioritate = dto.Prioritate,
            BugetPlanificat = dto.BugetPlanificat,
            CreatedBy = creatorUserId
        };
        _context.Proiecte.Add(proiect);

        // Creatorul devine automat Owner — altfel proiectul ar fi inaccesibil oricui,
        // inclusiv celui care tocmai l-a creat (RolProiect e singura sursă de acces).
        _context.RoluriProiect.Add(new RolProiect
        {
            TenantId = tenantId,
            ProiectId = proiect.Id,
            UtilizatorId = creatorUserId,
            Rol = RolProiectTip.Owner,
            CreatedBy = creatorUserId
        });

        await _context.SaveChangesAsync();
        return proiect.Id;
    }

    public async Task UpdateAsync(Guid proiectId, ProiectFormDto dto)
    {
        await _currentUserContext.AsigureazaInitializareAsync();
        var modificatDe = _currentUserContext.UserId!.Value;

        var proiect = await _context.Proiecte.FirstOrDefaultAsync(p => p.Id == proiectId);
        if (proiect is null)
        {
            return;
        }

        proiect.Nume = dto.Nume;
        proiect.Descriere = dto.Descriere;
        proiect.DataInceput = dto.DataInceput;
        proiect.DataFinalizarePlanificata = dto.DataFinalizarePlanificata;
        proiect.Status = dto.Status;
        proiect.Prioritate = dto.Prioritate;
        proiect.BugetPlanificat = dto.BugetPlanificat;
        proiect.UpdatedAt = DateTime.UtcNow;
        proiect.ModifiedBy = modificatDe;

        await _context.SaveChangesAsync();
    }

    public async Task SoftDeleteAsync(Guid proiectId)
    {
        await _currentUserContext.AsigureazaInitializareAsync();
        var stersDe = _currentUserContext.UserId!.Value;

        var proiect = await _context.Proiecte.FirstOrDefaultAsync(p => p.Id == proiectId);
        if (proiect is null)
        {
            return;
        }

        proiect.EsteSters = true;
        proiect.UpdatedAt = DateTime.UtcNow;
        proiect.ModifiedBy = stersDe;

        await _context.SaveChangesAsync();
    }
}
