using EDataDoc.Modules.Requests;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace EDataDoc.Api.Adapters;

/// <summary>
/// Déclencheur IN-PROCESS des échéances approchantes (US-037, R-AUDIT-09). BackgroundService minimal
/// à <see cref="PeriodicTimer"/> : à intervalle régulier, il invoque le service applicatif TESTÉ
/// <see cref="EDataDoc.Modules.Requests.Application.DeadlineScanService.ScanAndNotify"/> (BC-03). AUCUNE
/// logique métier ici (ADR-001) : détection de fenêtre, idempotence et cloisonnement sont portés par le
/// service et par BC-09. Ce service n'est enregistré qu'en NonProduction (déclencheur borné A-SIM ; la
/// production réelle utilisera l'ordonnanceur d'infrastructure — voir note d'impl / @devops).
///
/// Robustesse : chaque tour est isolé (une exception d'un tour ne tue pas la boucle) ; l'arrêt propre
/// est piloté par le <see cref="CancellationToken"/> du host (jamais de kill par nom de process).
/// </summary>
public sealed class DeadlineReminderBackgroundService : BackgroundService
{
    // Intervalle de balayage : compromis simplicité/fraîcheur au MVP (la fenêtre d'approche est en jours).
    private static readonly TimeSpan ScanInterval = TimeSpan.FromMinutes(15);

    private readonly IServiceProvider _services;
    private readonly ILogger<DeadlineReminderBackgroundService> _logger;

    public DeadlineReminderBackgroundService(
        IServiceProvider services, ILogger<DeadlineReminderBackgroundService> logger)
    {
        _services = services;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Un premier balayage au démarrage (les demandes de démo peuvent déjà être « approchantes »),
        // puis à intervalle régulier.
        RunScanSafely();

        using var timer = new PeriodicTimer(ScanInterval);
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
                RunScanSafely();
        }
        catch (OperationCanceledException)
        {
            // Arrêt normal du host.
        }
    }

    private void RunScanSafely()
    {
        try
        {
            // Résolution paresseuse du module (singleton) à chaque tour : le déclencheur ne capture aucun
            // état, il délègue au service testé.
            var requests = _services.GetRequiredService<RequestsModule>();
            var emitted = requests.Deadlines.ScanAndNotify();
            if (emitted > 0)
                _logger.LogInformation("US-037 : {Count} notification(s) d'échéance approchante émise(s).", emitted);
        }
        catch (Exception ex)
        {
            // Best-effort : un incident de balayage ne doit pas interrompre la boucle ni le host.
            _logger.LogWarning(ex, "US-037 : échec d'un balayage d'échéances approchantes (réessai au prochain tour).");
        }
    }
}
