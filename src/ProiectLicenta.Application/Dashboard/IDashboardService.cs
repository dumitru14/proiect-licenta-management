namespace ProiectLicenta.Application.Dashboard;

/// <summary>Vezi nota din IProiectService: TenantId/UserId curent se citesc intern, nu se pasează.</summary>
public interface IDashboardService
{
    /// <summary>Agregă date din toate proiectele la care userul curent are acces.</summary>
    Task<DashboardDto> GetDashboardAsync();

    /// <summary>Randează același dashboard ca raport PDF (cifre-cheie, grafice statice, tabele).</summary>
    Task<byte[]> GenereazaRaportPdfAsync();
}
