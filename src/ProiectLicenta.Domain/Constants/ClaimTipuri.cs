namespace ProiectLicenta.Domain.Constants;

/// <summary>Nume de claim-uri custom, folosite atât la generarea principalului (login), cât și la citirea lui.</summary>
public static class ClaimTipuri
{
    /// <summary>Tenantul căruia îi aparține utilizatorul autentificat.</summary>
    public const string TenantId = "tenant_id";

    /// <summary>Numele afișat al utilizatorului (Prenume + Nume), cu fallback pe email dacă lipsesc.</summary>
    public const string NumeAfisat = "nume_afisat";
}
