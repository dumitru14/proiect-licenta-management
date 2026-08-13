using System.Text;
using Microsoft.EntityFrameworkCore;
using ProiectLicenta.Application.AdministrarePlatforma;
using ProiectLicenta.Application.Invitatii;
using ProiectLicenta.Domain.Constants;
using ProiectLicenta.Domain.Entities;
using ProiectLicenta.Infrastructure.Data;

namespace ProiectLicenta.Infrastructure.Services;

public class PlatformAdminService : IPlatformAdminService
{
    private readonly AppDbContext _context;
    private readonly IInvitationService _invitationService;

    public PlatformAdminService(AppDbContext context, IInvitationService invitationService)
    {
        _context = context;
        _invitationService = invitationService;
    }

    public async Task<List<TenantAdminDto>> GetTenantiAsync()
    {
        // Tenant nu implementează ITenantEntity (un tenant nu aparține unui tenant) — doar
        // filtrul de soft-delete se aplică automat, ceea ce e corect și aici.
        //
        // Proiect implementează ITenantEntity: fără IgnoreQueryFilters(), filtrul global
        // ("TenantId == _currentUserContext.TenantId", null pt. PlatformOwner) ar întoarce
        // mereu 0 pentru toți tenanții. ApplicationUser NU implementează ITenantEntity
        // (vezi decizii-arhitecturale.md #2), deci n-are niciun filtru de tenant de ocolit.
        return await _context.Tenanti
            .OrderBy(t => t.Nume)
            .Select(t => new TenantAdminDto
            {
                Id = t.Id,
                Nume = t.Nume,
                DataCreare = t.CreatedAt,
                EsteActiv = t.EsteActiv,
                NumarUtilizatori = _context.Users.Count(u => u.TenantId == t.Id),
                NumarProiecte = _context.Proiecte.IgnoreQueryFilters().Count(p => !p.EsteSters && p.TenantId == t.Id)
            })
            .ToListAsync();
    }

    public async Task<(bool Succes, string? Token, string? Eroare)> CreeazaTenantAsync(TenantNouFormDto dto)
    {
        var tenant = new Tenant
        {
            Nume = dto.NumeOrganizatie.Trim(),
            Slug = await GenereazaSlugUnicAsync(dto.NumeOrganizatie),
            EsteActiv = true
        };
        _context.Tenanti.Add(tenant);
        // Salvăm separat: avem nevoie de tenant.Id înainte să creăm invitația.
        await _context.SaveChangesAsync();

        var (succes, token, eroare) = await _invitationService.CreateForTenantAsync(tenant.Id, new InvitationFormDto
        {
            Email = dto.EmailAdmin,
            Prenume = dto.PrenumeAdmin,
            Nume = dto.NumeAdmin,
            RolGlobal = RoluriGlobale.TenantAdmin
        });

        if (!succes)
        {
            // Tenant fără niciun TenantAdmin nu e utilizabil — îl ștergem, ca formularul
            // respins (ex. email deja folosit) să poată fi reîncercat curat, fără tenant
            // orfan rămas în urmă.
            _context.Tenanti.Remove(tenant);
            await _context.SaveChangesAsync();
            return (false, null, eroare);
        }

        return (true, token, null);
    }

    private async Task<string> GenereazaSlugUnicAsync(string numeOrganizatie)
    {
        var baza = Slugify(numeOrganizatie);
        var slug = baza;
        var sufix = 2;
        while (await _context.Tenanti.AnyAsync(t => t.Slug == slug))
        {
            slug = $"{baza}-{sufix}";
            sufix++;
        }
        return slug;
    }

    private static string Slugify(string text)
    {
        var sb = new StringBuilder();
        var precedatDeLiniuta = true;
        foreach (var c in text.Trim().ToLowerInvariant())
        {
            if (char.IsLetterOrDigit(c))
            {
                sb.Append(c);
                precedatDeLiniuta = false;
            }
            else if (!precedatDeLiniuta)
            {
                sb.Append('-');
                precedatDeLiniuta = true;
            }
        }
        var rezultat = sb.ToString().Trim('-');
        return rezultat.Length > 0 ? rezultat : "tenant";
    }
}
