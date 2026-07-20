using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ProiectLicenta.Application.Alerte;

namespace ProiectLicenta.Infrastructure.BackgroundJobs;

/// <summary>
/// Rulează IAlertaGenerationService la interval fix, cât timp aplicația e pornită —
/// contribuția "sistem proactiv de alerte" cerută de temă (nu doar calcul la cerere).
/// Interval configurabil din appsettings, cheia "AlerteJob:IntervalMinute" (implicit 15).
///
/// Fiecare tick își creează propriul scope DI (IServiceScopeFactory), pt. AppDbContext
/// — un DbContext e scoped, nu poate fi partajat între rulări succesive sau folosit
/// concurent. IAlertaGenerationService NU depinde de ICurrentUserContext (spre deosebire
/// de restul serviciilor din Infrastructure) tocmai pentru că circuitul Blazor autentificat
/// nu există aici — vezi decizii-arhitecturale.md #7.
/// </summary>
public class AlertaBackgroundJob : IHostedService, IAsyncDisposable
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<AlertaBackgroundJob> _logger;
    private readonly TimeSpan _interval;

    private PeriodicTimer? _timer;
    private CancellationTokenSource? _cts;
    private Task? _executareTask;

    public AlertaBackgroundJob(
        IServiceScopeFactory scopeFactory, ILogger<AlertaBackgroundJob> logger, IConfiguration configuration)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;

        var minute = configuration.GetValue("AlerteJob:IntervalMinute", 15);
        _interval = TimeSpan.FromMinutes(minute);
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        _cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        _timer = new PeriodicTimer(_interval);
        _executareTask = RuleazaAsync(_cts.Token);

        _logger.LogInformation("Job alerte: pornit, interval {Interval}.", _interval);
        return Task.CompletedTask;
    }

    private async Task RuleazaAsync(CancellationToken token)
    {
        try
        {
            // Prima rulare imediat la pornire — alertele sunt vizibile din start, fără
            // să aștepți un interval întreg (important pt. demo).
            await GenereazaAsync(token);

            while (await _timer!.WaitForNextTickAsync(token))
            {
                await GenereazaAsync(token);
            }
        }
        catch (OperationCanceledException)
        {
            // Oprire normală, la shutdown-ul aplicației.
        }
    }

    private async Task GenereazaAsync(CancellationToken token)
    {
        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var generator = scope.ServiceProvider.GetRequiredService<IAlertaGenerationService>();
            await generator.GenereazaAlerteAsync(token);

            _logger.LogInformation("Job alerte: rulare finalizată la {Ora:HH:mm:ss}.", DateTime.UtcNow);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            // O rulare eșuată nu trebuie să oprească job-ul — se reîncearcă la
            // următorul tick.
            _logger.LogError(ex, "Job alerte: rularea a eșuat.");
        }
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        _cts?.Cancel();
        _timer?.Dispose();

        if (_executareTask is not null)
        {
            await _executareTask;
        }
    }

    public async ValueTask DisposeAsync()
    {
        _timer?.Dispose();
        _cts?.Dispose();
        await Task.CompletedTask;
    }
}
