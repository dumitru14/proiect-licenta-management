using Microsoft.AspNetCore.Components;

namespace ProiectLicenta.Web.Components.Account;

/// <summary>Redirect helper standard pentru paginile Identity (Login), adaptat din template-ul oficial.</summary>
internal sealed class IdentityRedirectManager(NavigationManager navigationManager)
{
    public void RedirectTo(string? uri)
    {
        uri ??= "";

        // Previne open-redirect: acceptăm doar căi relative.
        if (!Uri.IsWellFormedUriString(uri, UriKind.Relative))
        {
            uri = navigationManager.ToBaseRelativePath(uri);
        }

        navigationManager.NavigateTo(uri);
    }
}
