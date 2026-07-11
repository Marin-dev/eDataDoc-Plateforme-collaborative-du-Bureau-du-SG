using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;

namespace EDataDoc.Api.Adapters;

/// <summary>
/// Garde HTTP du chemin vif pour l'identité simulée (US-001 AC3 négatif — R-AUDIT-08).
///
/// PROBLÈME CORRIGÉ : avant, un code de profil EXPLICITEMENT fourni dans le cookie <c>x-sim-profile</c>
/// mais inconnu/malformé retombait SILENCIEUSEMENT sur le profil par défaut P03 (dans
/// <see cref="HostRequestsProfileResolver.Resolve"/>) — sans refus ni journalisation. Un attaquant pouvait
/// donc forger un cookie invalide et se voir attribuer une identité bornée par défaut sans trace.
///
/// COMPORTEMENT SÛR : ce middleware s'exécute AVANT tout endpoint <c>/api/…</c>. Si un code est fourni mais
/// invalide (<see cref="HostRequestsProfileResolver.IsExplicitlyInvalid"/>), la requête est REFUSÉE (403
/// neutre, aucun corps révélateur — non-divulgation) et la tentative est JOURNALISÉE (événement de refus,
/// flux security-access). Le comportement LÉGITIME est intact : cookie absent (session initiale) → défaut
/// P03 ; codes valides P01..P07 (et l'alias P04 → P04-FIN) → résolus normalement par l'endpoint.
///
/// N'est enregistré qu'en NonProduction (barrière A-SIM) : en production l'identité simulée n'existe pas.
/// </summary>
internal sealed class SimulatedProfileValidationMiddleware
{
    private readonly RequestDelegate _next;

    public SimulatedProfileValidationMiddleware(RequestDelegate next) =>
        _next = next ?? throw new ArgumentNullException(nameof(next));

    public async Task InvokeAsync(HttpContext context, IAccessProfileStore profiles, IAccessAuditSink audit, IClock clock)
    {
        ArgumentNullException.ThrowIfNull(context);

        // Ne garde que la surface API simulée : /health, / et les assets ne portent pas d'identité métier.
        if (context.Request.Path.StartsWithSegments("/api")
            && HostRequestsProfileResolver.IsExplicitlyInvalid(context, profiles, out var claimedCode))
        {
            // Refus de perimètre journalisé (flux security-access). Voie = Api, verdict = Denied. On ne
            // divulgue pas le motif au client (403 nu) ; le code revendiqué reste côté journal.
            audit.Record(new AccessAuditEntry(
                clock.UtcNow,
                ProfileId: claimedCode,
                ActionOrEvent: "SimulatedProfileRejected",
                ResourceId: claimedCode,
                BoundedContext: "BC-08",
                Path: AccessPath.Api,
                Outcome: "Denied",
                ReasonCode: "SecurityEvent:UnknownSimulatedProfile"));

            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return;
        }

        await _next(context);
    }
}
