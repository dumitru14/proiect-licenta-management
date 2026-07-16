using Microsoft.EntityFrameworkCore;
using ProiectLicenta.Application.Common.Interfaces;
using ProiectLicenta.Application.Utilizatori;
using ProiectLicenta.Infrastructure.Data;

namespace ProiectLicenta.Infrastructure.Services;

public class UserDirectoryService : IUserDirectoryService
{
    private readonly AppDbContext _context;
    private readonly ICurrentUserContext _currentUserContext;

    public UserDirectoryService(AppDbContext context, ICurrentUserContext currentUserContext)
    {
        _context = context;
        _currentUserContext = currentUserContext;
    }

    public async Task<List<UtilizatorDto>> GetUtilizatoriTenantCurentAsync()
    {
        await _currentUserContext.AsigureazaInitializareAsync();
        var tenantId = _currentUserContext.TenantId!.Value;

        // Filtrare explicită pe TenantId: ApplicationUser nu are filtru global de tenant
        // (vezi decizii-arhitecturale.md #2), deci fiecare interogare de acest fel
        // trebuie să-l aplice manual, aici.
        return await _context.Users
            .Where(u => u.TenantId == tenantId && !u.EsteSters)
            .OrderBy(u => u.Nume)
            .Select(u => new UtilizatorDto
            {
                Id = u.Id,
                NumeComplet = u.Prenume + " " + u.Nume,
                Email = u.Email ?? string.Empty
            })
            .ToListAsync();
    }
}
