namespace ProiectLicenta.Application.Alerte;

/// <summary>
/// Motorul efectiv de generare a alertelor — scanează TOȚI tenanții, nu doar tenantul
/// curent (spre deosebire de restul serviciilor din aplicație). Folosit atât de
/// job-ul de fundal (AlertaBackgroundJob), cât și de declanșarea manuală din UI
/// (butonul "Reverifică" / vizitarea paginii Alerte) — o singură sursă de adevăr
/// pentru regulile de alertare, nu logică duplicată în două locuri.
/// </summary>
public interface IAlertaGenerationService
{
    Task GenereazaAlerteAsync(CancellationToken cancellationToken = default);
}
