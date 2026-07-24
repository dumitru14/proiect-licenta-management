namespace ProiectLicenta.Application.Alerte;

/// <summary>
/// Pub/sub în memorie (singleton, per proces) pentru notificări live de alerte.
/// Permite job-ului de fundal (AlertaGenerationService) să "împingă" o alertă nouă
/// direct către circuitele Blazor Server active ale userului vizat, în clipa în care
/// e generată — fără alt canal de transport: fiecare circuit Blazor Server rulează
/// deja pe propria conexiune SignalR, deci un callback C# apelat aici ajunge automat
/// la UI-ul acelui circuit prin re-randarea normală a componentei abonate.
/// </summary>
public interface IAlertaNotifier
{
    /// <summary>Abonează un callback pentru alertele unui user; întoarce un id de dezabonare.</summary>
    Guid Aboneaza(Guid utilizatorId, Func<AlertaDto, Task> callback);

    void Dezaboneaza(Guid utilizatorId, Guid abonamentId);

    /// <summary>Apelată după ce o alertă nouă a fost salvată — notifică toate circuitele abonate ale userului.</summary>
    Task NotificaAsync(Guid utilizatorId, AlertaDto alerta);
}
