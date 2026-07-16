using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using ProiectLicenta.Application.Common.Interfaces;
using ProiectLicenta.Domain.Constants;

namespace ProiectLicenta.Web.Services;

/// <summary>
/// Implementare legată de AuthenticationStateProvider — de-asta stă în Web (Blazor),
/// nu în Infrastructure. Vezi ICurrentUserContext pentru motivul din spate.
/// </summary>
public class CurrentUserContext : ICurrentUserContext
{
    private readonly AuthenticationStateProvider _authenticationStateProvider;
    private bool _initializat;

    public Guid? UserId { get; private set; }

    public Guid? TenantId { get; private set; }

    public bool EsteAutentificat { get; private set; }

    public CurrentUserContext(AuthenticationStateProvider authenticationStateProvider)
    {
        _authenticationStateProvider = authenticationStateProvider;
    }

    public async Task AsigureazaInitializareAsync()
    {
        if (_initializat)
        {
            return;
        }

        var authState = await _authenticationStateProvider.GetAuthenticationStateAsync();
        var principal = authState.User;

        EsteAutentificat = principal.Identity?.IsAuthenticated ?? false;

        UserId = Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)
            ? userId
            : null;

        TenantId = Guid.TryParse(principal.FindFirstValue(ClaimTipuri.TenantId), out var tenantId)
            ? tenantId
            : null;

        _initializat = true;
    }
}
