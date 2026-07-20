namespace ProiectLicenta.Application.Alerte;

/// <summary>Vezi nota din IProiectService: TenantId/UserId curent se citesc intern, nu se pasează.</summary>
public interface IAlertaService
{
    /// <summary>
    /// Scanează taskurile asignate userului curent și generează alerte noi (termen apropiat
    /// sau întârziat) — idempotent, nu duplică o alertă deja existentă pt. același task+tip.
    /// </summary>
    Task GenereazaAlerteAsync();

    Task<List<AlertaDto>> GetAlerteUtilizatorCurentAsync();

    Task<int> GetNumarNecititeAsync();

    Task MarcheazaCititaAsync(Guid alertaId);
}
