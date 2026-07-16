namespace ProiectLicenta.Application.Authorization;

/// <summary>Nume de policy înregistrate în AddAuthorizationBuilder (Program.cs), pt. RolProiect.</summary>
public static class PoliticiAutorizare
{
    /// <summary>Cel puțin Viewer — acces de citire pe proiect.</summary>
    public const string ProiectViewer = "ProiectViewer";

    /// <summary>Cel puțin Contributor — poate edita taskuri/resurse pe proiect.</summary>
    public const string ProiectContributor = "ProiectContributor";

    /// <summary>Doar Owner — administrare completă a proiectului.</summary>
    public const string ProiectOwner = "ProiectOwner";
}
