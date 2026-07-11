using Edatadoc.Access.Application;
using EDataDoc.Api.Adapters;
using EDataDoc.Modules.Knowledge;
using EDataDoc.Modules.Knowledge.Application;

namespace EDataDoc.Api.Endpoints;

// ================================================================================================
//  CORRECTIF D'INTÉGRATION G5/F4 — Surface HTTP du Bounded Context BC-06 (Décisions, Report & Archivage).
//
//  POURQUOI : la lane BC-06 était testée (services applicatifs verts — US-070/071/072/073) mais SANS
//  surface HTTP ; le front (knowledgeApi.ts, écran de clôture) appelait /api/v1/* qui n'existaient pas.
//  Ces endpoints EXPOSENT les services déjà testés au front — ILS N'AJOUTENT AUCUNE LOGIQUE MÉTIER
//  (INVARIANT ADR-001). Chaque endpoint : (1) résout le profil simulé courant (cookie x-sim-profile,
//  identité NonProduction), (2) délègue au service applicatif BC-06, (3) traduit le KnowledgeResult en
//  statut HTTP. Autorisation (rôle P03/P05/P07), cloisonnement mission et gardes de machine à états
//  restent CÔTÉ SERVICE.
//
//  Contrat aligné sur knowledgeApi.ts : camelCase (JsonSerializerDefaults.Web) + enums en chaîne
//  (JsonStringEnumConverter, configuré dans Program.cs) → type/lifecycle/publicationStatus lisibles.
// ================================================================================================

/// <summary>Corps de capture d'un Decision Record (US-070). Miroir de <c>CaptureDecisionPayload</c> (front). Le MissionId vient de la route.</summary>
internal sealed record CaptureDecisionBody(string? Type, string? Description, string? Owner, DateTimeOffset? DueDate);

/// <summary>Descripteur non nominatif d'une personne (US-071). Miroir de l'entrée <c>people</c> (front).</summary>
internal sealed record PersonBody(string? Category, string? Title, string? Organisation);

/// <summary>Corps d'enrichissement du Mission Report (US-071). Miroir de <c>EnrichReportPayload</c> (front). Le MissionId vient de la route.</summary>
internal sealed record EnrichReportBody(
    string? EventTitle,
    DateTimeOffset? StartDate,
    DateTimeOffset? EndDate,
    string? Location,
    string? Country,
    IReadOnlyList<PersonBody>? People);

/// <summary>Mappe les routes HTTP BC-06 consommées par le front sur les services applicatifs testés.</summary>
public static class KnowledgeApiEndpoints
{
    public static IEndpointRouteBuilder MapKnowledgeApi(this IEndpointRouteBuilder app)
    {
        var v1 = app.MapGroup("/api/v1");

        // --- US-070 : liste des décisions capturées pour une mission (sert l'état Vide). -------------
        v1.MapGet("/missions/{missionId}/decisions", (string missionId, HttpContext ctx, KnowledgeModule mod, IAccessProfileStore profiles) =>
        {
            var profile = HostRequestsProfileResolver.Resolve(ctx, profiles);
            return ToOk(mod.Decisions.ListForMission(profile, missionId));
        });

        // --- US-070 : capturer une décision structurée (P03/P05 autorisé sur la mission). ------------
        v1.MapPost("/missions/{missionId}/decisions", (string missionId, CaptureDecisionBody body, HttpContext ctx, KnowledgeModule mod, IAccessProfileStore profiles) =>
        {
            var profile = HostRequestsProfileResolver.Resolve(ctx, profiles);
            var command = new CaptureDecisionCommand
            {
                MissionId = missionId,
                Type = body.Type ?? string.Empty,
                Description = body.Description ?? string.Empty,
                Owner = body.Owner,
                DueDate = body.DueDate,
            };
            return ToOk(mod.Decisions.Capture(profile, command));
        });

        // --- US-071 : lecture du Mission Report d'une mission (auto-créé, sert Chargement/Vide). ------
        v1.MapGet("/missions/{missionId}/report", (string missionId, HttpContext ctx, KnowledgeModule mod, IAccessProfileStore profiles) =>
        {
            var profile = HostRequestsProfileResolver.Resolve(ctx, profiles);
            return ToOk(mod.Reports.GetByMission(profile, missionId));
        });

        // --- US-071 : enrichir le Mission Report (Created -> Enriched, reste Unpublished ; P03). ------
        v1.MapPost("/missions/{missionId}/report/enrich", (string missionId, EnrichReportBody body, HttpContext ctx, KnowledgeModule mod, IAccessProfileStore profiles) =>
        {
            var profile = HostRequestsProfileResolver.Resolve(ctx, profiles);
            var command = new EnrichReportCommand
            {
                MissionId = missionId,
                EventTitle = body.EventTitle ?? string.Empty,
                StartDate = body.StartDate ?? default,
                EndDate = body.EndDate ?? default,
                Location = body.Location ?? string.Empty,
                Country = body.Country ?? string.Empty,
                People = (body.People ?? Array.Empty<PersonBody>())
                    .Select(p => new PersonDescriptorInput(p.Category, p.Title, p.Organisation))
                    .ToList(),
            };
            return ToOk(mod.Reports.Enrich(profile, command));
        });

        // --- US-072 : publier le report (org-wide) — RÉSERVÉ P07 (R-REP-03). -------------------------
        v1.MapPost("/reports/{reportId}/publish", (string reportId, HttpContext ctx, KnowledgeModule mod, IAccessProfileStore profiles) =>
        {
            var profile = HostRequestsProfileResolver.Resolve(ctx, profiles);
            return ToOk(mod.Reports.Publish(profile, reportId));
        });

        // --- US-072 : dépublier le report (retrait org-wide, réversible) — RÉSERVÉ P07. --------------
        v1.MapPost("/reports/{reportId}/unpublish", (string reportId, HttpContext ctx, KnowledgeModule mod, IAccessProfileStore profiles) =>
        {
            var profile = HostRequestsProfileResolver.Resolve(ctx, profiles);
            return ToOk(mod.Reports.Unpublish(profile, reportId));
        });

        // --- US-073 : statut d'archivage d'une mission (l'écran affiche « Archivée » ou l'action). ---
        v1.MapGet("/missions/{missionId}/archive", (string missionId, HttpContext ctx, KnowledgeModule mod, IAccessProfileStore profiles) =>
        {
            var profile = HostRequestsProfileResolver.Resolve(ctx, profiles);
            var result = mod.Archiving.IsArchived(profile, missionId);
            return result.Success
                ? Results.Ok(new { archived = result.Value })
                : Problem(result.Failure, result.Field, result.Message);
        });

        // --- US-073 : archiver la mission (archive préservante, source of record) — P03/P07. ----------
        v1.MapPost("/missions/{missionId}/archive", (string missionId, HttpContext ctx, KnowledgeModule mod, IAccessProfileStore profiles) =>
        {
            var profile = HostRequestsProfileResolver.Resolve(ctx, profiles);
            return ToOk(mod.Archiving.Archive(profile, missionId));
        });

        return app;
    }

    /// <summary>Traduit un <see cref="KnowledgeResult{T}"/> porteur de valeur en réponse HTTP (200 ou statut d'échec neutre).</summary>
    private static IResult ToOk<T>(KnowledgeResult<T> result) =>
        result.Success ? Results.Ok(result.Value) : Problem(result.Failure, result.Field, result.Message);

    /// <summary>
    /// Mappe la nature d'échec applicative BC-06 sur un statut HTTP. Forbidden/NotFound restent NEUTRES
    /// (aucun corps révélateur — non-divulgation R-ACC-06) ; Validation/Conflict portent un message de champ.
    /// </summary>
    private static IResult Problem(FailureKind failure, string? field, string? message) => failure switch
    {
        FailureKind.Validation => Results.Json(new { field, message }, statusCode: StatusCodes.Status422UnprocessableEntity),
        FailureKind.Forbidden => Results.StatusCode(StatusCodes.Status403Forbidden),
        FailureKind.NotFound => Results.StatusCode(StatusCodes.Status404NotFound),
        FailureKind.Conflict => Results.Json(new { message }, statusCode: StatusCodes.Status409Conflict),
        FailureKind.Unavailable => Results.StatusCode(StatusCodes.Status503ServiceUnavailable),
        _ => Results.StatusCode(StatusCodes.Status500InternalServerError),
    };
}
