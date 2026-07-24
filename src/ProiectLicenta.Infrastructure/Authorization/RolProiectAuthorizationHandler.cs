using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using ProiectLicenta.Application.Authorization;
using ProiectLicenta.Application.Common.Interfaces;
using ProiectLicenta.Infrastructure.Data;

namespace ProiectLicenta.Infrastructure.Authorization;

/// <summary>
/// Handler custom care decide dacă utilizatorul curent poate acționa asupra unui proiect,
/// pe baza tabelei RolProiect. Resursa (TResource) e Guid-ul ProiectId-ului.
///
/// Important: interogarea de mai jos trece prin AppDbContext, care are deja filtrul
/// global de TenantId aplicat. Dacă cineva încearcă să verifice un ProiectId dintr-un
/// alt tenant, filtrul îl scoate automat din rezultat — handler-ul nu mai trebuie să
/// verifice tenantul explicit, izolarea multitenant e deja garantată la nivel de query.
/// </summary>
public class RolProiectAuthorizationHandler : AuthorizationHandler<RolProiectRequirement, Guid>
{
    private readonly AppDbContext _context;
    private readonly ICurrentUserContext _currentUserContext;

    public RolProiectAuthorizationHandler(AppDbContext context, ICurrentUserContext currentUserContext)
    {
        _context = context;
        _currentUserContext = currentUserContext;
    }

    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context, RolProiectRequirement requirement, Guid proiectId)
    {
        if (context.User.Identity?.IsAuthenticated != true)
        {
            return;
        }

        var userIdText = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userIdText, out var userId))
        {
            return;
        }

        // Fără asta, filtrul global de tenant (TenantId == _currentUserContext.TenantId)
        // ar compara cu null pe un circuit proaspăt (navigare directă/reload pe o pagină
        // care cere autorizare înaintea oricărui alt apel de serviciu) — query-ul de mai
        // jos ar întoarce mereu 0 rânduri, deci userul ar părea mereu fără rol pe proiect.
        await _currentUserContext.AsigureazaInitializareAsync();

        var rolProiect = await _context.RoluriProiect
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.ProiectId == proiectId && r.UtilizatorId == userId);

        // RolProiectTip: Owner=0, Contributor=1, Viewer=2 — valoare mai mică = privilegiu mai mare.
        // "Rol <= RolMinimNecesar" înseamnă "cel puțin la fel de privilegiat pe cât s-a cerut".
        if (rolProiect is not null && rolProiect.Rol <= requirement.RolMinimNecesar)
        {
            context.Succeed(requirement);
        }
    }
}
