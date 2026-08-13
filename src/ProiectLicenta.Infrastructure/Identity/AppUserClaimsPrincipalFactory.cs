using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using ProiectLicenta.Domain.Constants;
using ProiectLicenta.Domain.Entities;

namespace ProiectLicenta.Infrastructure.Identity;

/// <summary>
/// Extinde principalul standard Identity cu claim-ul "tenant_id", generat la login
/// din ApplicationUser.TenantId. Acest claim e ce citește ICurrentUserContext (prin
/// AuthenticationStateProvider) și RolProiectAuthorizationHandler (direct din ClaimsPrincipal).
/// </summary>
public class AppUserClaimsPrincipalFactory
    : UserClaimsPrincipalFactory<ApplicationUser, IdentityRole<Guid>>
{
    public AppUserClaimsPrincipalFactory(
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole<Guid>> roleManager,
        IOptions<IdentityOptions> options)
        : base(userManager, roleManager, options)
    {
    }

    public override async Task<ClaimsPrincipal> CreateAsync(ApplicationUser user)
    {
        var principal = await base.CreateAsync(user);

        // PlatformOwner (vezi RoluriGlobale.PlatformOwner) are TenantId = null — nu
        // primește deloc claim-ul, deci ICurrentUserContext.TenantId rămâne null (TryParse
        // eșuează pe absența claim-ului, la fel ca pe unul invalid).
        if (user.TenantId.HasValue)
        {
            ((ClaimsIdentity)principal.Identity!).AddClaim(
                new Claim(ClaimTipuri.TenantId, user.TenantId.Value.ToString()));
        }

        var numeComplet = $"{user.Prenume} {user.Nume}".Trim();
        var numeAfisat = string.IsNullOrWhiteSpace(numeComplet) ? user.Email! : numeComplet;
        ((ClaimsIdentity)principal.Identity!).AddClaim(
            new Claim(ClaimTipuri.NumeAfisat, numeAfisat));

        return principal;
    }
}
