using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ProiectLicenta.Application.Common.Interfaces;
using ProiectLicenta.Application.Invitatii;
using ProiectLicenta.Application.Proiecte;
using ProiectLicenta.Domain.Common;
using ProiectLicenta.Domain.Constants;
using ProiectLicenta.Domain.Entities;
using ProiectLicenta.Domain.Enums;
using ProiectLicenta.Infrastructure.Data;

namespace ProiectLicenta.Infrastructure.Services;

public class InvitationService : IInvitationService
{
    private const int ZileValabilitate = 7;

    private readonly AppDbContext _context;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly UserManager<ApplicationUser> _userManager;

    public InvitationService(
        AppDbContext context, ICurrentUserContext currentUserContext, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _currentUserContext = currentUserContext;
        _userManager = userManager;
    }

    public async Task<List<InvitationDto>> GetInvitatiiTenantCurentAsync()
    {
        await _currentUserContext.AsigureazaInitializareAsync();
        var tenantId = _currentUserContext.TenantId!.Value;

        // Invitation nu are filtru global de tenant (vezi decizii-arhitecturale.md #2),
        // deci filtrăm explicit aici. Excludem invitațiile de platformă (EsteInvitatiePlatforma):
        // au fost create DE PlatformOwner PENTRU acest tenant (la înființare), nu de cineva
        // DIN tenant — a le arăta aici ar sugera greșit că un membru al organizației a
        // invitat pe altcineva.
        return await _context.Invitatii
            .Where(i => i.TenantId == tenantId && !i.EsteInvitatiePlatforma)
            .OrderByDescending(i => i.CreatedAt)
            .Select(i => new InvitationDto
            {
                Id = i.Id,
                Email = i.Email,
                NumeComplet = i.Prenume + " " + i.Nume,
                RolGlobal = i.RolGlobal,
                Status = i.Status,
                DataExpirare = i.DataExpirare,
                Token = i.Token,
                ProiectNume = i.Proiect != null ? i.Proiect.Nume : null,
                RolProiect = i.RolProiect
            })
            .ToListAsync();
    }

    public async Task<List<ProiectOptiuneDto>> GetProiecteTenantCurentAsync()
    {
        await _currentUserContext.AsigureazaInitializareAsync();

        // Proiect are deja filtrul global de tenant — nu e nevoie de Where suplimentar.
        return await _context.Proiecte
            .OrderBy(p => p.Nume)
            .Select(p => new ProiectOptiuneDto { Id = p.Id, Nume = p.Nume })
            .ToListAsync();
    }

    public async Task<(bool Succes, string? Token, string? Eroare)> CreateAsync(InvitationFormDto dto)
    {
        await _currentUserContext.AsigureazaInitializareAsync();
        var tenantId = _currentUserContext.TenantId!.Value;
        var creatorUserId = _currentUserContext.UserId!.Value;

        return await CreeazaInvitatieInternAsync(tenantId, creatorUserId, dto, estePlatformOwner: false);
    }

    public async Task<(bool Succes, string? Token, string? Eroare)> CreateForTenantAsync(Guid tenantId, InvitationFormDto dto)
    {
        // Fără _currentUserContext.TenantId — apelantul (PlatformOwner) n-are tenant
        // propriu. UserId tot se citește din context: vine din claim-ul NameIdentifier,
        // independent de tenant_id, deci e disponibil chiar și pentru PlatformOwner.
        await _currentUserContext.AsigureazaInitializareAsync();
        var creatorUserId = _currentUserContext.UserId;

        return await CreeazaInvitatieInternAsync(tenantId, creatorUserId, dto, estePlatformOwner: true);
    }

    /// <summary>
    /// Logica comună de creare a unei invitații. Cu <paramref name="estePlatformOwner"/>
    /// true (PlatformOwner, la înființarea unui tenant nou), verificările de unicitate
    /// ignoră TenantId-ul — nici ApplicationUser, nici Invitation nu implementează
    /// ITenantEntity (vezi decizii-arhitecturale.md #2), deci nu există niciun filtru
    /// global de tenant de ocolit aici, doar predicatul explicit "&& TenantId == tenantId"
    /// de mai jos, pe care îl omitem — și invitația rezultată e marcată
    /// EsteInvitatiePlatforma, ca să nu apară pe /invitatii a noului tenant (vezi
    /// GetInvitatiiTenantCurentAsync).
    /// </summary>
    private async Task<(bool Succes, string? Token, string? Eroare)> CreeazaInvitatieInternAsync(
        Guid tenantId, Guid? creatorUserId, InvitationFormDto dto, bool estePlatformOwner)
    {
        var emailNormalizat = dto.Email.Trim().ToUpperInvariant();

        var existaUtilizator = await _context.Users
            .AnyAsync(u => (estePlatformOwner || u.TenantId == tenantId) && u.NormalizedEmail == emailNormalizat);
        if (existaUtilizator)
        {
            return (false, null, estePlatformOwner
                ? "Există deja un cont cu acest email pe platformă."
                : "Există deja un utilizator cu acest email în organizație.");
        }

        var existaInvitatiePendinte = await _context.Invitatii
            .AnyAsync(i => (estePlatformOwner || i.TenantId == tenantId) && i.Status == StatusInvitatie.Pending
                && i.Email.ToUpper() == emailNormalizat);
        if (existaInvitatiePendinte)
        {
            return (false, null, "Există deja o invitație în așteptare pentru acest email.");
        }

        if (dto.ProiectId.HasValue)
        {
            // RoluriProiect.RolProiect fără proiect nu are sens — validăm perechea.
            if (!dto.RolProiect.HasValue)
            {
                return (false, null, "Alege un rol pe proiect, sau lasă proiectul necompletat.");
            }

            var proiectulExista = await _context.Proiecte.AnyAsync(p => p.Id == dto.ProiectId.Value);
            if (!proiectulExista)
            {
                return (false, null, "Proiectul selectat nu a fost găsit.");
            }
        }

        var invitatie = new Invitation
        {
            TenantId = tenantId,
            Email = dto.Email.Trim(),
            Prenume = dto.Prenume.Trim(),
            Nume = dto.Nume.Trim(),
            RolGlobal = dto.RolGlobal,
            DataExpirare = DateTime.UtcNow.AddDays(ZileValabilitate),
            ProiectId = dto.ProiectId,
            RolProiect = dto.ProiectId.HasValue ? dto.RolProiect : null,
            CreatedBy = creatorUserId,
            EsteInvitatiePlatforma = estePlatformOwner
        };
        _context.Invitatii.Add(invitatie);

        await _context.SaveChangesAsync();
        return (true, invitatie.Token, null);
    }

    public async Task<(bool Succes, string? Token, string? Eroare)> CreateForProiectAsync(
        Guid proiectId, InvitationProiectFormDto dto)
    {
        await _currentUserContext.AsigureazaInitializareAsync();
        var apelantUserId = _currentUserContext.UserId!.Value;

        // Verificare server-side a dreptului de Owner pe ACEST proiect — nu ne bazăm pe
        // faptul că pagina ar fi ascuns butonul unui non-Owner. RoluriProiect are deja
        // filtrul global de tenant, deci un Owner pe un proiect din alt tenant tot n-ar
        // trece de-aici (rândul lui n-ar apărea niciodată în rezultat).
        var esteOwnerPeProiect = await _context.RoluriProiect.AnyAsync(r =>
            r.ProiectId == proiectId && r.UtilizatorId == apelantUserId && r.Rol == RolProiectTip.Owner);
        if (!esteOwnerPeProiect)
        {
            return (false, null, "Doar Owner-ul proiectului poate invita membri noi.");
        }

        // Refolosim CreateAsync pt. validările comune (cont/invitație existentă pe email,
        // proiect existent) — rolul global e mereu cel mai puțin privilegiat, Owner-ul de
        // proiect nu poate acorda roluri globale (TenantAdmin/ProjectManager).
        return await CreateAsync(new InvitationFormDto
        {
            Email = dto.Email,
            Prenume = dto.Prenume,
            Nume = dto.Nume,
            RolGlobal = RoluriGlobale.TeamMember,
            ProiectId = proiectId,
            RolProiect = dto.RolProiect
        });
    }

    public async Task RevocaAsync(Guid invitationId)
    {
        await _currentUserContext.AsigureazaInitializareAsync();
        var tenantId = _currentUserContext.TenantId!.Value;

        var invitatie = await _context.Invitatii
            .FirstOrDefaultAsync(i => i.Id == invitationId && i.TenantId == tenantId);
        if (invitatie is null || invitatie.Status != StatusInvitatie.Pending)
        {
            return;
        }

        invitatie.Status = StatusInvitatie.Revocata;
        invitatie.UpdatedAt = DateTime.UtcNow;
        invitatie.ModifiedBy = _currentUserContext.UserId;

        await _context.SaveChangesAsync();
    }

    public async Task<InvitationAcceptDto?> GetByTokenAsync(string token)
    {
        // Fără filtru de tenant (persoana invitată nu e autentificată încă — vezi
        // decizii-arhitecturale.md #2), deci căutăm direct după Token, care e unic.
        var invitatie = await _context.Invitatii
            .Include(i => i.Tenant)
            .Include(i => i.Proiect)
            .FirstOrDefaultAsync(i => i.Token == token);

        if (invitatie is null)
        {
            return null;
        }

        if (invitatie.Status == StatusInvitatie.Pending && invitatie.DataExpirare < DateTime.UtcNow)
        {
            invitatie.Status = StatusInvitatie.Expirata;
            await _context.SaveChangesAsync();
        }

        if (invitatie.Status != StatusInvitatie.Pending)
        {
            return null;
        }

        return new InvitationAcceptDto
        {
            Email = invitatie.Email,
            NumeComplet = $"{invitatie.Prenume} {invitatie.Nume}",
            NumeTenant = invitatie.Tenant.Nume,
            RolGlobalEticheta = invitatie.RolGlobal,
            ProiectNume = invitatie.Proiect?.Nume,
            RolProiectEticheta = invitatie.RolProiect?.LaEticheta()
        };
    }

    public async Task<(bool Succes, string? Eroare)> AcceptAsync(string token, string parola)
    {
        var invitatie = await _context.Invitatii.FirstOrDefaultAsync(i => i.Token == token);
        if (invitatie is null || invitatie.Status != StatusInvitatie.Pending
            || invitatie.DataExpirare < DateTime.UtcNow)
        {
            return (false, "Invitația nu mai este validă.");
        }

        var user = new ApplicationUser
        {
            TenantId = invitatie.TenantId,
            UserName = invitatie.Email,
            Email = invitatie.Email,
            EmailConfirmed = true,
            Prenume = invitatie.Prenume,
            Nume = invitatie.Nume
        };

        var rezultatCreare = await _userManager.CreateAsync(user, parola);
        if (!rezultatCreare.Succeeded)
        {
            return (false, string.Join(" ", rezultatCreare.Errors.Select(e => e.Description)));
        }

        await _userManager.AddToRoleAsync(user, invitatie.RolGlobal);

        if (invitatie.ProiectId.HasValue && invitatie.RolProiect.HasValue)
        {
            _context.RoluriProiect.Add(new RolProiect
            {
                TenantId = invitatie.TenantId,
                ProiectId = invitatie.ProiectId.Value,
                UtilizatorId = user.Id,
                Rol = invitatie.RolProiect.Value
            });
        }

        invitatie.Status = StatusInvitatie.Acceptata;
        invitatie.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        return (true, null);
    }
}
