using Microsoft.EntityFrameworkCore;
using ProiectLicenta.Application.Audit;
using ProiectLicenta.Application.Common.Interfaces;
using ProiectLicenta.Infrastructure.Data;

namespace ProiectLicenta.Infrastructure.Services;

public class AuditLogService : IAuditLogService
{
    private readonly AppDbContext _context;
    private readonly ICurrentUserContext _currentUserContext;

    public AuditLogService(AppDbContext context, ICurrentUserContext currentUserContext)
    {
        _context = context;
        _currentUserContext = currentUserContext;
    }

    public async Task<List<AuditLogDto>> GetIstoricProiectAsync(Guid proiectId)
    {
        await _currentUserContext.AsigureazaInitializareAsync();

        return await _context.JurnaleAudit
            .Where(a => a.ProiectId == proiectId)
            .OrderByDescending(a => a.CreatedAt)
            .Select(a => new AuditLogDto
            {
                Id = a.Id,
                CreatedAt = a.CreatedAt,
                UtilizatorNumeComplet = a.Utilizator != null ? a.Utilizator.Prenume + " " + a.Utilizator.Nume : null,
                EntitateTip = a.EntitateTip,
                EntitateId = a.EntitateId,
                Actiune = a.Actiune
            })
            .ToListAsync();
    }
}
