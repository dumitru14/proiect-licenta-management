using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using ProiectLicenta.Application.Alerte;

namespace ProiectLicenta.Infrastructure.Services;

/// <summary>
/// Implementare singleton (o singură instanță pe tot procesul, nu per-circuit ca
/// restul serviciilor din Infrastructure) — trebuie să fie una singură ca toate
/// circuitele active să se abone la același registru.
/// </summary>
public class AlertaNotifier : IAlertaNotifier
{
    private readonly ConcurrentDictionary<Guid, ConcurrentDictionary<Guid, Func<AlertaDto, Task>>> _abonati = new();
    private readonly ILogger<AlertaNotifier> _logger;

    public AlertaNotifier(ILogger<AlertaNotifier> logger)
    {
        _logger = logger;
    }

    public Guid Aboneaza(Guid utilizatorId, Func<AlertaDto, Task> callback)
    {
        var abonamentId = Guid.NewGuid();
        var listaUser = _abonati.GetOrAdd(utilizatorId, _ => new ConcurrentDictionary<Guid, Func<AlertaDto, Task>>());
        listaUser[abonamentId] = callback;
        _logger.LogInformation(
            "AlertaNotifier: abonament {AbonamentId} adăugat pt. userul {UtilizatorId} (total abonamente user: {Total}).",
            abonamentId, utilizatorId, listaUser.Count);
        return abonamentId;
    }

    public void Dezaboneaza(Guid utilizatorId, Guid abonamentId)
    {
        if (_abonati.TryGetValue(utilizatorId, out var listaUser))
        {
            var eliminat = listaUser.TryRemove(abonamentId, out _);
            _logger.LogInformation(
                "AlertaNotifier: dezabonare {AbonamentId} pt. userul {UtilizatorId} — eliminat={Eliminat}, rămase={Ramase}.",
                abonamentId, utilizatorId, eliminat, listaUser.Count);
        }
    }

    public async Task NotificaAsync(Guid utilizatorId, AlertaDto alerta)
    {
        if (!_abonati.TryGetValue(utilizatorId, out var listaUser) || listaUser.IsEmpty)
        {
            _logger.LogInformation(
                "AlertaNotifier: nicio subscripție activă pt. userul {UtilizatorId} — alerta {AlertaId} nu are cui să fie împinsă live.",
                utilizatorId, alerta.Id);
            return;
        }

        _logger.LogInformation(
            "AlertaNotifier: notific {NumarAbonati} abonament(e) ale userului {UtilizatorId} pt. alerta {AlertaId}.",
            listaUser.Count, utilizatorId, alerta.Id);

        // Copie (.ToArray()) înainte de iterare — un callback se poate dezabona chiar
        // în timpul notificării (ex. circuitul se închide), ceea ce ar modifica
        // colecția în timp ce o parcurgem.
        foreach (var callback in listaUser.Values.ToArray())
        {
            try
            {
                await callback(alerta);
            }
            catch (Exception ex)
            {
                // Un circuit poate fi deconectat exact în acest moment — eșecul unui
                // singur abonat nu trebuie să oprească notificarea celorlalți, dar
                // logăm ca să nu rămână complet invizibil.
                _logger.LogWarning(ex, "AlertaNotifier: un abonat a aruncat o excepție la notificare.");
            }
        }
    }
}
