using Microsoft.EntityFrameworkCore;
using ProiectLicenta.Application.Common.Interfaces;
using ProiectLicenta.Application.Proiecte;
using ProiectLicenta.Application.Utilizatori;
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

    public async Task<List<ProiectListItemDto>> GetProiecteAccesibileAsync(bool doarArhivate = false)
    {
        await _currentUserContext.AsigureazaInitializareAsync();
        var userId = _currentUserContext.UserId!.Value;

        // RoluriProiect are deja filtrul global de tenant+soft-delete aplicat — un user
        // nu poate avea niciodată aici un rând dintr-un alt tenant.
        return await _context.RoluriProiect
            .Where(r => r.UtilizatorId == userId && r.Proiect.EsteArhivat == doarArhivate)
            .OrderBy(r => r.Proiect.Nume)
            .Select(r => new ProiectListItemDto
            {
                Id = r.Proiect.Id,
                Nume = r.Proiect.Nume,
                Status = r.Proiect.Status,
                Prioritate = r.Proiect.Prioritate,
                DataFinalizarePlanificata = r.Proiect.DataFinalizarePlanificata,
                EsteArhivat = r.Proiect.EsteArhivat,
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
            FinalizatAutomat = proiect.FinalizatAutomat,
            Prioritate = proiect.Prioritate,
            BugetPlanificat = proiect.BugetPlanificat,
            EsteArhivat = proiect.EsteArhivat,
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

        // Orice salvare manuală a proiectului (inclusiv Status) e o decizie explicită a
        // Owner-ului — de-acum înainte automatizarea din TaskItemService nu mai poate
        // "redeschide" singură acest proiect dacă apare un task neterminat.
        proiect.FinalizatAutomat = false;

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

    public async Task<(bool Succes, string? Eroare)> ArhiveazaAsync(Guid proiectId)
        => await SeteazaArhivareAsync(proiectId, arhivat: true);

    public async Task<(bool Succes, string? Eroare)> DezarhiveazaAsync(Guid proiectId)
        => await SeteazaArhivareAsync(proiectId, arhivat: false);

    private async Task<(bool Succes, string? Eroare)> SeteazaArhivareAsync(Guid proiectId, bool arhivat)
    {
        await _currentUserContext.AsigureazaInitializareAsync();
        var userId = _currentUserContext.UserId!.Value;

        // Verificare server-side, nu doar ascunderea butonului în UI — doar Owner-ul
        // acestui proiect poate (dez)arhiva.
        var esteOwner = await _context.RoluriProiect.AnyAsync(r =>
            r.ProiectId == proiectId && r.UtilizatorId == userId && r.Rol == RolProiectTip.Owner);
        if (!esteOwner)
        {
            return (false, "Doar Owner-ul proiectului poate schimba starea de arhivare.");
        }

        var proiect = await _context.Proiecte.FirstOrDefaultAsync(p => p.Id == proiectId);
        if (proiect is null)
        {
            return (false, "Proiectul nu a fost găsit.");
        }

        proiect.EsteArhivat = arhivat;
        proiect.UpdatedAt = DateTime.UtcNow;
        proiect.ModifiedBy = userId;

        await _context.SaveChangesAsync();
        return (true, null);
    }

    public async Task<List<MembruEchipaDto>> GetMembriEchipaAsync(Guid proiectId)
    {
        await _currentUserContext.AsigureazaInitializareAsync();

        return await _context.RoluriProiect
            .Where(r => r.ProiectId == proiectId)
            .OrderBy(r => r.Rol).ThenBy(r => r.Utilizator.Nume)
            .Select(r => new MembruEchipaDto
            {
                RolProiectId = r.Id,
                UtilizatorId = r.UtilizatorId,
                NumeComplet = r.Utilizator.Prenume + " " + r.Utilizator.Nume,
                Email = r.Utilizator.Email ?? string.Empty,
                Rol = r.Rol
            })
            .ToListAsync();
    }

    public async Task<List<UtilizatorDto>> GetUtilizatoriDisponibiliAsync(Guid proiectId)
    {
        await _currentUserContext.AsigureazaInitializareAsync();
        var tenantId = _currentUserContext.TenantId!.Value;

        // ApplicationUser nu are filtru global de tenant (vezi decizii-arhitecturale.md
        // #2), deci filtrăm explicit după TenantId, la fel ca UserDirectoryService.
        var utilizatoriCuRol = await _context.RoluriProiect
            .Where(r => r.ProiectId == proiectId)
            .Select(r => r.UtilizatorId)
            .ToListAsync();

        return await _context.Users
            .Where(u => u.TenantId == tenantId && !u.EsteSters && !utilizatoriCuRol.Contains(u.Id))
            .OrderBy(u => u.Nume)
            .Select(u => new UtilizatorDto
            {
                Id = u.Id,
                NumeComplet = u.Prenume + " " + u.Nume,
                Email = u.Email ?? string.Empty
            })
            .ToListAsync();
    }

    public async Task<(bool Succes, string? Eroare)> AdaugaMembruAsync(Guid proiectId, Guid utilizatorId, RolProiectTip rol)
    {
        await _currentUserContext.AsigureazaInitializareAsync();
        var tenantId = _currentUserContext.TenantId!.Value;
        var adaugatDe = _currentUserContext.UserId!.Value;

        var existaDeja = await _context.RoluriProiect
            .AnyAsync(r => r.ProiectId == proiectId && r.UtilizatorId == utilizatorId);
        if (existaDeja)
        {
            return (false, "Utilizatorul are deja un rol pe acest proiect.");
        }

        var utilizatorulExista = await _context.Users
            .AnyAsync(u => u.Id == utilizatorId && u.TenantId == tenantId && !u.EsteSters);
        if (!utilizatorulExista)
        {
            return (false, "Utilizatorul nu a fost găsit în organizație.");
        }

        var rolProiectNou = new RolProiect
        {
            TenantId = tenantId,
            ProiectId = proiectId,
            UtilizatorId = utilizatorId,
            Rol = rol,
            CreatedBy = adaugatDe
        };
        _context.RoluriProiect.Add(rolProiectNou);
        _context.InregistreazaAudit(tenantId, adaugatDe, proiectId, "RolProiect", rolProiectNou.Id, TipActiuneAudit.Creare);

        await _context.SaveChangesAsync();
        return (true, null);
    }

    public async Task<(bool Succes, string? Eroare)> SchimbaRolMembruAsync(Guid rolProiectId, RolProiectTip rolNou)
    {
        await _currentUserContext.AsigureazaInitializareAsync();
        var modificatDe = _currentUserContext.UserId!.Value;

        var rolProiect = await _context.RoluriProiect.FirstOrDefaultAsync(r => r.Id == rolProiectId);
        if (rolProiect is null)
        {
            return (false, "Rolul nu a fost găsit.");
        }

        if (rolNou != RolProiectTip.Owner && await ArRamaneFaraOwnerAsync(rolProiect))
        {
            return (false, "Nu poți schimba rolul singurului Owner al proiectului.");
        }

        rolProiect.Rol = rolNou;
        rolProiect.UpdatedAt = DateTime.UtcNow;
        rolProiect.ModifiedBy = modificatDe;

        _context.InregistreazaAudit(rolProiect.TenantId, modificatDe, rolProiect.ProiectId, "RolProiect", rolProiect.Id, TipActiuneAudit.Modificare);

        await _context.SaveChangesAsync();
        return (true, null);
    }

    public async Task<(bool Succes, string? Eroare)> RevocaMembruAsync(Guid rolProiectId)
    {
        await _currentUserContext.AsigureazaInitializareAsync();
        var revocatDe = _currentUserContext.UserId!.Value;

        var rolProiect = await _context.RoluriProiect.FirstOrDefaultAsync(r => r.Id == rolProiectId);
        if (rolProiect is null)
        {
            return (false, "Rolul nu a fost găsit.");
        }

        if (await ArRamaneFaraOwnerAsync(rolProiect))
        {
            return (false, "Nu poți elimina singurul Owner al proiectului.");
        }

        _context.InregistreazaAudit(rolProiect.TenantId, revocatDe, rolProiect.ProiectId, "RolProiect", rolProiect.Id, TipActiuneAudit.Stergere);

        // Hard delete, nu soft-delete: RolProiect e o relație (user-proiect), la fel ca
        // TaskResursa — vezi ResursaService.RemoveAlocareAsync, același model.
        _context.RoluriProiect.Remove(rolProiect);
        await _context.SaveChangesAsync();
        return (true, null);
    }

    /// <summary>True dacă, după schimbarea/eliminarea acestui rând, proiectul ar rămâne fără niciun Owner.</summary>
    private async Task<bool> ArRamaneFaraOwnerAsync(RolProiect rolProiect)
    {
        if (rolProiect.Rol != RolProiectTip.Owner)
        {
            return false;
        }

        var alteRoluriOwner = await _context.RoluriProiect.CountAsync(r =>
            r.ProiectId == rolProiect.ProiectId && r.Id != rolProiect.Id && r.Rol == RolProiectTip.Owner);

        return alteRoluriOwner == 0;
    }
}
