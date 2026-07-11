using Edatadoc.Access.Application;
using EDataDoc.Api.Adapters;
using EDataDoc.Modules.Planning;
using EDataDoc.Modules.Planning.Application;

namespace EDataDoc.Api.Endpoints;

// ================================================================================================
//  US-095 / ADR-036 — Surface HTTP de la Request Calendar (BC-01, surface ENTRANTE Department-facing).
//
//  INVARIANT (ADR-001) : AUCUNE logique métier ici. Chaque endpoint (1) résout le profil simulé courant
//  (x-sim-profile), (2) délègue au service applicatif BC-01 DÉJÀ TESTÉ, (3) traduit le PlanningResult en
//  statut HTTP. Autorisation (P04/P06 soumettent ; P02/P05 décident) & cloisonnement Department
//  (R-PRQ-04) = CÔTÉ SERVICE, jamais ici. Forbidden/NotFound restent NEUTRES (non-divulgation).
//
//  Contrat aligné sur participationApi.ts : camelCase + enums en chaîne (JsonStringEnumConverter, Program.cs).
// ================================================================================================

/// <summary>Corps de soumission d'une demande de participation (US-095). Miroir de <c>SubmitParticipationInput</c> (front).</summary>
internal sealed record SubmitParticipationBody(
    string? Subject, string? Justification, string? TargetReference, string? DepartmentCode, string? RelatedEngagementId);

/// <summary>Corps de décision (US-095). Miroir de <c>DecideParticipationInput</c> (front). L'id vient de la route.</summary>
internal sealed record ParticipationDecisionBody(DecisionAction Action, string? Comment);

/// <summary>Résumé de décision projeté en liste (null tant que Pending — rien à divulguer).</summary>
internal sealed record ParticipationDecisionSummaryView(string Status, DateTimeOffset DecidedAtUtc, string? Comment);

/// <summary>Ligne de liste (« mes demandes » / « à décider »). <c>RequestingDepartment</c> renseigné sur /incoming seulement.</summary>
internal sealed record ParticipationRequestListItemView(
    string ParticipationRequestId, string Subject, string TargetReference, string Status,
    DateTimeOffset SubmittedAtUtc, string? RequestingDepartment, ParticipationDecisionSummaryView? Decision);

/// <summary>Décision détaillée (valeurs nulles tant que Pending).</summary>
internal sealed record ParticipationDecisionDetailView(
    string Status, string? DecidedByProfileId, DateTimeOffset? DecidedAtUtc, string? Comment);

/// <summary>Vue détaillée d'une demande (récap + décision) pour le détail Department / décideur.</summary>
internal sealed record ParticipationRequestDetailDto(
    string ParticipationRequestId, string RequestingDepartment, string Subject, string Justification,
    string TargetReference, string? RelatedEngagementId, string Status, DateTimeOffset SubmittedAtUtc,
    ParticipationDecisionDetailView Decision);

/// <summary>Mappe les 5 routes HTTP de la Request Calendar sur les services applicatifs BC-01 testés (US-095).</summary>
public static class ParticipationRequestApiEndpoints
{
    public static IEndpointRouteBuilder MapParticipationRequestApi(this IEndpointRouteBuilder app)
    {
        var v1 = app.MapGroup("/api/v1");

        // --- Soumettre une demande de participation (P04/P06). ------------------------------------------
        v1.MapPost("/participation-requests", (SubmitParticipationBody body, HttpContext ctx, PlanningModule mod, IAccessProfileStore profiles) =>
        {
            var profile = HostRequestsProfileResolver.Resolve(ctx, profiles);
            var result = mod.ParticipationSubmission.Submit(profile, new SubmitParticipationRequestCommand
            {
                Subject = body.Subject,
                Justification = body.Justification,
                TargetReference = body.TargetReference,
                DepartmentCode = body.DepartmentCode,
                RelatedEngagementId = body.RelatedEngagementId,
            });
            return result.Success
                ? Results.Ok(new { participationRequestId = result.Value!.Id.Value })
                : Problem(result.Failure, result.Field, result.Message);
        });

        // --- « Mes demandes » (P04/P06) — cloisonnées serveur par Direction (R-PRQ-04). -----------------
        v1.MapGet("/participation-requests/mine", (HttpContext ctx, PlanningModule mod, IAccessProfileStore profiles) =>
        {
            var profile = HostRequestsProfileResolver.Resolve(ctx, profiles);
            var result = mod.ParticipationReader.Mine(profile);
            if (!result.Success)
                return Problem(result.Failure, result.Field, result.Message);
            return Results.Ok(result.Value!.Select(ToListView).ToList());
        });

        // --- « Demandes entrantes » (P02/P05) — toutes les demandes à décider. ---------------------------
        v1.MapGet("/participation-requests/incoming", (HttpContext ctx, PlanningModule mod, IAccessProfileStore profiles) =>
        {
            var profile = HostRequestsProfileResolver.Resolve(ctx, profiles);
            var result = mod.ParticipationReader.Incoming(profile);
            if (!result.Success)
                return Problem(result.Failure, result.Field, result.Message);
            return Results.Ok(result.Value!.Select(ToListView).ToList());
        });

        // --- Détail d'une demande (demandeur cloisonné 404 neutre OU décideur). --------------------------
        v1.MapGet("/participation-requests/{id}", (string id, HttpContext ctx, PlanningModule mod, IAccessProfileStore profiles) =>
        {
            var profile = HostRequestsProfileResolver.Resolve(ctx, profiles);
            var result = mod.ParticipationReader.Detail(profile, id);
            return result.Success
                ? Results.Ok(ToDetailView(result.Value!))
                : Problem(result.Failure, result.Field, result.Message);
        });

        // --- Décider (Approve/Decline, décideur habilité P02/P05 ; commentaire obligatoire au refus). ----
        v1.MapPost("/participation-requests/{id}/decision", (string id, ParticipationDecisionBody body, HttpContext ctx, PlanningModule mod, IAccessProfileStore profiles) =>
        {
            var profile = HostRequestsProfileResolver.Resolve(ctx, profiles);
            var result = mod.ParticipationDecisions.Decide(profile, new RecordParticipationDecisionCommand
            {
                ParticipationRequestId = id,
                Action = body.Action,
                Comment = body.Comment,
            });
            return result.Success
                ? Results.Ok(new { status = result.Value!.Status.ToString() })
                : Problem(result.Failure, result.Field, result.Message);
        });

        return app;
    }

    private static ParticipationRequestListItemView ToListView(ParticipationRequestListItem i) => new(
        i.ParticipationRequestId, i.Subject, i.TargetReference, i.Status.ToString(), i.SubmittedAtUtc,
        i.RequestingDepartment,
        i.Decision is null ? null : new ParticipationDecisionSummaryView(i.Decision.Status.ToString(), i.Decision.DecidedAtUtc, i.Decision.Comment));

    private static ParticipationRequestDetailDto ToDetailView(ParticipationRequestDetailView d) => new(
        d.ParticipationRequestId, d.RequestingDepartment, d.Subject, d.Justification, d.TargetReference,
        d.RelatedEngagementId, d.Status.ToString(), d.SubmittedAtUtc,
        new ParticipationDecisionDetailView(d.Decision.Status.ToString(), d.Decision.DecidedByProfileId, d.Decision.DecidedAtUtc, d.Decision.Comment));

    /// <summary>
    /// Mappe la nature d'échec BC-01 sur un statut HTTP. Forbidden/NotFound restent NEUTRES (non-divulgation) ;
    /// Validation porte un message de champ (422).
    /// </summary>
    private static IResult Problem(FailureKind failure, string? field, string? message) => failure switch
    {
        FailureKind.Validation => Results.Json(new { field, message }, statusCode: StatusCodes.Status422UnprocessableEntity),
        FailureKind.Forbidden => Results.StatusCode(StatusCodes.Status403Forbidden),
        FailureKind.NotFound => Results.StatusCode(StatusCodes.Status404NotFound),
        FailureKind.Unavailable => Results.StatusCode(StatusCodes.Status503ServiceUnavailable),
        _ => Results.StatusCode(StatusCodes.Status500InternalServerError),
    };
}
