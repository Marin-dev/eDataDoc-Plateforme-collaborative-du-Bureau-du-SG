using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;
using EDataDoc.Api.Adapters;
using EDataDoc.Modules.Mission;
using EDataDoc.Modules.Mission.Application;
using EDataDoc.Modules.Mission.Domain;

namespace EDataDoc.Api.Endpoints;

// ================================================================================================
//  CORRECTIF D'ALIGNEMENT T-006 — Surface HTTP du Bounded Context BC-02 (Mission Orchestration).
//
//  POURQUOI : la lane BC-02 était testée (services applicatifs verts — US-020/021/022/060/062) mais
//  SANS surface HTTP ; le front (missionApi.ts) appelait /api/v1/missions*, /api/v1/sg/missions* qui
//  n'existaient pas (R-G5-07). Ces endpoints EXPOSENT les services DÉJÀ TESTÉS — AUCUNE logique métier
//  (INVARIANT ADR-001) : chaque appel (1) résout le profil simulé, (2) délègue au service BC-02,
//  (3) traduit le MissionResult en statut HTTP. Le provisioning devient E2E grâce à HostEngagement
//  StateProvider (prise réelle BC-01 -> BC-02). Autorisation & cloisonnement = CÔTÉ SERVICE.
// ================================================================================================

/// <summary>Corps de provisioning d'une mission (US-020). Miroir de <c>ProvisionMissionInput</c> (front).</summary>
internal sealed record ProvisionMissionBody(string EngagementId);

/// <summary>Corps de transition de statut (US-021). Miroir de l'appel front transition({ target }).</summary>
internal sealed record TransitionMissionBody(MissionLifecycleStatus Target);

/// <summary>Corps de rattachement logistique (US-022). Miroir de <c>AttachLogisticsInput</c> (front). MissionId vient de la route.</summary>
internal sealed record AttachLogisticsBody(
    LogisticsType Type,
    LogisticsDomain Domain,
    string? Label,
    ConfidentialityLevel? RequestedClassification,
    string? FileName,
    long FileSizeBytes);

/// <summary>Mappe les routes HTTP BC-02 consommées par le front sur les services applicatifs testés.</summary>
public static class MissionApiEndpoints
{
    public static IEndpointRouteBuilder MapMissionApi(this IEndpointRouteBuilder app)
    {
        var v1 = app.MapGroup("/api/v1");

        // --- US-020 : provisionner une mission depuis un engagement approuvé (P03/P05). -----------------
        v1.MapPost("/missions", (ProvisionMissionBody body, HttpContext ctx, MissionModule mod, IAccessProfileStore profiles) =>
        {
            var profile = HostRequestsProfileResolver.Resolve(ctx, profiles);
            var result = mod.Provisioning.Provision(profile, new ProvisionMissionCommand { EngagementId = body.EngagementId });
            return result.Success
                ? Results.Ok(new { missionId = result.Value!.MissionId, status = result.Value!.Status.ToString(), reportRef = result.Value!.ReportRef })
                : Problem(result.Failure, result.Field, result.Message);
        });

        // --- US-021 : consulter l'espace de mission (vue filtrée par habilitation). ----------------------
        v1.MapGet("/missions/{missionId}", (string missionId, HttpContext ctx, MissionModule mod, IAccessProfileStore profiles) =>
        {
            var profile = HostRequestsProfileResolver.Resolve(ctx, profiles);
            var result = mod.Workspace.GetWorkspace(profile, missionId);
            return result.Success ? Results.Ok(result.Value) : Problem(result.Failure, result.Field, result.Message);
        });

        // --- US-021 : piloter le cycle de vie (transition de statut). ------------------------------------
        v1.MapPost("/missions/{missionId}/status", (string missionId, TransitionMissionBody body, HttpContext ctx, MissionModule mod, IAccessProfileStore profiles) =>
        {
            var profile = HostRequestsProfileResolver.Resolve(ctx, profiles);
            var result = mod.Workspace.Transition(profile, missionId, body.Target);
            return result.Success
                ? Results.Ok(new { status = result.Value.ToString() })
                : Problem(result.Failure, result.Field, result.Message);
        });

        // --- US-022 : rattacher un matériau de logistique (cloisonnement RH/Finance/Protocole). ----------
        v1.MapPost("/missions/{missionId}/logistics", (string missionId, AttachLogisticsBody body, HttpContext ctx, MissionModule mod, IAccessProfileStore profiles) =>
        {
            var profile = HostRequestsProfileResolver.Resolve(ctx, profiles);
            var command = new AttachLogisticsCommand
            {
                MissionId = missionId,
                Type = body.Type,
                Domain = body.Domain,
                Label = body.Label,
                RequestedClassification = body.RequestedClassification ?? ConfidentialityLevel.PublicInternal,
                FileName = body.FileName,
                FileSizeBytes = body.FileSizeBytes,
            };
            var result = mod.Logistics.Attach(profile, command);
            return result.Success ? Results.Ok(result.Value) : Problem(result.Failure, result.Field, result.Message);
        });

        // --- US-060 : consultation SG des missions prêtes (package livré + faisant foi). -----------------
        v1.MapGet("/sg/missions", (HttpContext ctx, MissionModule mod, IAccessProfileStore profiles) =>
        {
            var profile = HostRequestsProfileResolver.Resolve(ctx, profiles);
            var result = mod.Consultation.ListReadyMissions(profile);
            return result.Success ? Results.Ok(result.Value) : Problem(result.Failure, result.Field, result.Message);
        });

        // --- US-060 : ouvrir l'aperçu in-app d'un Final Document (aucune donnée hors plateforme). ---------
        v1.MapGet("/sg/missions/{missionId}/documents/{docId}", (string missionId, string docId, HttpContext ctx, MissionModule mod, IAccessProfileStore profiles) =>
        {
            var profile = HostRequestsProfileResolver.Resolve(ctx, profiles);
            var result = mod.Consultation.OpenFinalDocument(profile, missionId, docId);
            return result.Success ? Results.Ok(result.Value) : Problem(result.Failure, result.Field, result.Message);
        });

        // --- US-062 : revérifier l'accès serveur à la reprise (avant réaffichage de contenu). ------------
        v1.MapPost("/sg/missions/{missionId}/revalidate", (string missionId, HttpContext ctx, MissionModule mod, IAccessProfileStore profiles) =>
        {
            var profile = HostRequestsProfileResolver.Resolve(ctx, profiles);
            var result = mod.Consultation.RevalidateAccess(profile, missionId);
            return result.Success ? Results.Ok(new { }) : Problem(result.Failure, result.Field, result.Message);
        });

        return app;
    }

    /// <summary>Mappe la nature d'échec BC-02 sur un statut HTTP. Forbidden/NotFound NEUTRES (non-divulgation).</summary>
    private static IResult Problem(FailureKind failure, string? field, string? message) => failure switch
    {
        FailureKind.Validation => Results.Json(new { field, message }, statusCode: StatusCodes.Status422UnprocessableEntity),
        FailureKind.Forbidden => Results.StatusCode(StatusCodes.Status403Forbidden),
        FailureKind.NotFound => Results.StatusCode(StatusCodes.Status404NotFound),
        FailureKind.Conflict => Results.Json(new { message }, statusCode: StatusCodes.Status409Conflict),
        FailureKind.RateLimited => Results.StatusCode(StatusCodes.Status429TooManyRequests),
        FailureKind.Unavailable => Results.StatusCode(StatusCodes.Status503ServiceUnavailable),
        _ => Results.StatusCode(StatusCodes.Status500InternalServerError),
    };
}
