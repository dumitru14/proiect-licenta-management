using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using ProiectLicenta.Application.Authorization;
using ProiectLicenta.Application.Common.Interfaces;
using ProiectLicenta.Domain.Entities;
using ProiectLicenta.Domain.Enums;
using ProiectLicenta.Infrastructure.Authorization;
using ProiectLicenta.Infrastructure.Data;
using Xunit;

namespace ProiectLicenta.Tests.Authorization;

/// <summary>
/// Verifică RolProiectAuthorizationHandler direct, fără ASP.NET Core hosting:
/// construim un AppDbContext (InMemory) "ca admin" pentru seed, apoi unul nou,
/// pe aceeași bază, cu contextul userului care cere accesul (ceea ce simulează
/// exact ce se întâmplă la runtime: fiecare circuit/request are propriul
/// AppDbContext + ICurrentUserContext scoped).
/// </summary>
public class RolProiectAuthorizationHandlerTests
{
    /// <summary>Test double: valorile sunt fixate direct, fără AuthenticationStateProvider.</summary>
    private sealed class FakeCurrentUserContext : ICurrentUserContext
    {
        public Guid? UserId { get; set; }
        public Guid? TenantId { get; set; }
        public bool EsteAutentificat { get; set; }
        public Task AsigureazaInitializareAsync() => Task.CompletedTask;
    }

    private static AppDbContext CreateContext(string dbName, ICurrentUserContext currentUserContext)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;
        return new AppDbContext(options, currentUserContext);
    }

    private static async Task<(Guid tenantId, Guid proiectId, Guid ownerId, Guid contributorId, Guid viewerId, Guid strainId)> SeedAsync(string dbName)
    {
        await using var context = CreateContext(dbName, new FakeCurrentUserContext());

        var tenantId = Guid.NewGuid();
        var proiectId = Guid.NewGuid();
        var ownerId = Guid.NewGuid();
        var contributorId = Guid.NewGuid();
        var viewerId = Guid.NewGuid();
        var strainId = Guid.NewGuid(); // utilizator fără niciun rol pe acest proiect

        context.RoluriProiect.AddRange(
            new RolProiect { TenantId = tenantId, ProiectId = proiectId, UtilizatorId = ownerId, Rol = RolProiectTip.Owner },
            new RolProiect { TenantId = tenantId, ProiectId = proiectId, UtilizatorId = contributorId, Rol = RolProiectTip.Contributor },
            new RolProiect { TenantId = tenantId, ProiectId = proiectId, UtilizatorId = viewerId, Rol = RolProiectTip.Viewer });

        await context.SaveChangesAsync();

        return (tenantId, proiectId, ownerId, contributorId, viewerId, strainId);
    }

    private static async Task<bool> EsteAutorizatAsync(
        string dbName, Guid tenantIdCurent, Guid userId, Guid proiectId, RolProiectTip rolMinimNecesar)
    {
        var currentUserContext = new FakeCurrentUserContext
        {
            UserId = userId,
            TenantId = tenantIdCurent,
            EsteAutentificat = true
        };

        await using var context = CreateContext(dbName, currentUserContext);
        var handler = new RolProiectAuthorizationHandler(context, currentUserContext);

        var identity = new ClaimsIdentity(authenticationType: "Test");
        identity.AddClaim(new Claim(ClaimTypes.NameIdentifier, userId.ToString()));
        var principal = new ClaimsPrincipal(identity);

        var requirement = new RolProiectRequirement(rolMinimNecesar);
        var authContext = new AuthorizationHandlerContext(new[] { requirement }, principal, proiectId);

        await handler.HandleAsync(authContext);
        return authContext.HasSucceeded;
    }

    [Fact]
    public async Task Owner_satisface_orice_rol_minim_necesar()
    {
        var dbName = Guid.NewGuid().ToString();
        var (tenantId, proiectId, ownerId, _, _, _) = await SeedAsync(dbName);

        Assert.True(await EsteAutorizatAsync(dbName, tenantId, ownerId, proiectId, RolProiectTip.Owner));
        Assert.True(await EsteAutorizatAsync(dbName, tenantId, ownerId, proiectId, RolProiectTip.Contributor));
        Assert.True(await EsteAutorizatAsync(dbName, tenantId, ownerId, proiectId, RolProiectTip.Viewer));
    }

    [Fact]
    public async Task Contributor_nu_satisface_cerinta_de_Owner()
    {
        var dbName = Guid.NewGuid().ToString();
        var (tenantId, proiectId, _, contributorId, _, _) = await SeedAsync(dbName);

        Assert.False(await EsteAutorizatAsync(dbName, tenantId, contributorId, proiectId, RolProiectTip.Owner));
        Assert.True(await EsteAutorizatAsync(dbName, tenantId, contributorId, proiectId, RolProiectTip.Contributor));
        Assert.True(await EsteAutorizatAsync(dbName, tenantId, contributorId, proiectId, RolProiectTip.Viewer));
    }

    [Fact]
    public async Task Viewer_satisface_doar_cerinta_de_Viewer()
    {
        var dbName = Guid.NewGuid().ToString();
        var (tenantId, proiectId, _, _, viewerId, _) = await SeedAsync(dbName);

        Assert.False(await EsteAutorizatAsync(dbName, tenantId, viewerId, proiectId, RolProiectTip.Owner));
        Assert.False(await EsteAutorizatAsync(dbName, tenantId, viewerId, proiectId, RolProiectTip.Contributor));
        Assert.True(await EsteAutorizatAsync(dbName, tenantId, viewerId, proiectId, RolProiectTip.Viewer));
    }

    [Fact]
    public async Task Utilizator_fara_RolProiect_e_refuzat()
    {
        var dbName = Guid.NewGuid().ToString();
        var (tenantId, proiectId, _, _, _, strainId) = await SeedAsync(dbName);

        Assert.False(await EsteAutorizatAsync(dbName, tenantId, strainId, proiectId, RolProiectTip.Viewer));
    }

    [Fact]
    public async Task Owner_dintr_un_alt_tenant_e_refuzat_desi_are_rol_pe_alt_tenant()
    {
        // Simulează un utilizator autentificat cu tenant_id greșit (sau un ProiectId
        // "împrumutat" de la alt tenant): filtrul global de TenantId din AppDbContext
        // scoate rândul din RoluriProiect înainte ca handler-ul să apuce să-l vadă.
        var dbName = Guid.NewGuid().ToString();
        var (_, proiectId, ownerId, _, _, _) = await SeedAsync(dbName);

        var altTenantId = Guid.NewGuid();

        Assert.False(await EsteAutorizatAsync(dbName, altTenantId, ownerId, proiectId, RolProiectTip.Viewer));
    }
}
