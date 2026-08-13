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

        // forceLoad: true — obligatoriu. Toate paginile care folosesc acest helper
        // (Login, LoginWith2fa, Invitatii/Accepta) tocmai au schimbat cookie-ul de
        // autentificare (SignIn/SignOut). NavMenu are @rendermode InteractiveServer fix
        // și trăiește într-un circuit SignalR persistent, separat de request-ul HTTP
        // curent — navigarea "enhanced" din Blazor Web App (implicită) ar urma
        // redirect-ul prin fetch și ar PĂSTRA circuitul vechi, deci NavMenu ar continua
        // să arate userul dinainte, deși cookie-ul nou e corect (userul e schimbat
        // efectiv, doar afișajul din meniu rămâne stale). forceLoad forțează un reload
        // real de browser, care rupe circuitul vechi și reconectează unul nou, cu
        // cookie-ul curent. Același motiv ca la NavMenu.ToggleTemaAsync.
        navigationManager.NavigateTo(uri, forceLoad: true);
    }
}
