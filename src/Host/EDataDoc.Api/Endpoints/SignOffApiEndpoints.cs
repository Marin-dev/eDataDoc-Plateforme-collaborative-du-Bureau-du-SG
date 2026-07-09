using Edatadoc.Access.Application;
using EDataDoc.Api.Adapters;
using EDataDoc.Modules.Documents;
using EDataDoc.Modules.SignOff;
using EDataDoc.Modules.SignOff.Application;
using EDataDoc.Modules.SignOff.Domain;

namespace EDataDoc.Api.Endpoints;

// ================================================================================================
//  CORRECTIF D'ALIGNEMENT T-006 — Surface HTTP du Bounded Context BC-05 (Approval & Sign-off).
//
//  POURQUOI : SignOffModule (RequestApproval/RecordDecision) était testé mais SANS surface HTTP montée ;
//  le front (signoffApi.ts, SignOffPanel) appelait /api/v1/signoffs/{id}[/decisions] en 404 (R-G5-07).
//  Ces endpoints EXPOSENT les services TESTÉS — AUCUNE logique métier (ADR-001) : lecture projetée
//  (SignOffView.From) et décision déléguée (RecordDecision.DecideAsync). Identité résolue CÔTÉ SERVEUR.
//
//  US-054 (R-AUDIT-06) — RELANCE : après ChangesRequested/Rejected, le pivot P03 demande un NOUVEAU
//  Sign-off pour la NOUVELLE version faisant foi (R-SGN-03 : aucune approbation reportée). L'endpoint
//  /new-version COMPOSE BC-04 (version courante faisant foi) + BC-04→BC-05 (submit-sign-off, qui crée le
//  Sign-off réel via ISignOffGateway). La garde SERVEUR de soumission (pivot P03, cloisonnement mission)
//  reste souveraine ; aucune logique métier n'est réécrite ici (ADR-001).
// ================================================================================================

/// <summary>Corps de décision d'approbation (US-051). Miroir de <c>DecisionInput</c> (front). SignOffId vient de la route.</summary>
internal sealed record SignOffDecisionBody(ApprovalVerdict Verdict, string? Comment, string? ExpectedVersion);

/// <summary>Vue Sign-off enrichie des drapeaux d'habilitation (aligné sur signoffApi.ts:SignOffView).</summary>
internal sealed record SignOffPanelView(
    string SignOffId, string TargetId, string TargetKind, string Version, string MissionId,
    string StateCode, int CurrentStep, int Depth, string ConfidentialityCode,
    IReadOnlyList<ApprovalDecisionView> Decisions, bool CanDecideCurrentStep, bool CanRequestNewSignOff);

/// <summary>
/// US-055 — item de l'inbox « Mes approbations » (aligné sur signoffApi.ts:PendingApproval). Ne transporte
/// aucun contenu documentaire : identités + méta non sensibles pour router vers le SignOffPanel de la cible.
/// </summary>
internal sealed record PendingApprovalView(
    string SignOffId, string TargetId, string Version, string MissionId,
    int CurrentStep, int Depth, string ConfidentialityCode);

/// <summary>Mappe les routes HTTP BC-05 consommées par le front sur les services applicatifs testés.</summary>
public static class SignOffApiEndpoints
{
    public static IEndpointRouteBuilder MapSignOffApi(this IEndpointRouteBuilder app)
    {
        var v1 = app.MapGroup("/api/v1");

        // --- Lecture de l'état d'un Sign-off (SignOffPanel). 404 neutre si inconnu (non-divulgation). ----
        v1.MapGet("/signoffs/{signOffId}", async (
            string signOffId, HttpContext ctx, SignOffModule mod, IAccessProfileStore profiles, CancellationToken ct) =>
        {
            var profile = HostRequestsProfileResolver.Resolve(ctx, profiles);
            var process = await mod.Repository.GetAsync(signOffId, ct);
            if (process is null)
                return Results.StatusCode(StatusCodes.Status404NotFound);

            return Results.Ok(ToPanelView(profile, process));
        });

        // --- US-055 : inbox « Mes approbations » — sign-offs OUVERTS attendant la décision du profil courant. -
        //     Liste calculée CÔTÉ SERVEUR par PendingApprovalsReader (réutilise CanDecide — SEC-REQ-05).
        //     Non-divulgation : un rôle non-approbateur (ou une étape/portée d'un autre approbateur) reçoit
        //     [] — JAMAIS un 403 révélateur (US-055 §Sécurité). Chaque item pointe vers le SignOffPanel.
        v1.MapGet("/signoffs/pending", async (
            HttpContext ctx, SignOffModule mod, IAccessProfileStore profiles, CancellationToken ct) =>
        {
            var profile = HostRequestsProfileResolver.Resolve(ctx, profiles);
            var actor = SignOffActorMapping.ToActor(profile);
            var items = await mod.PendingApprovals.ForApproverAsync(actor, ct);
            return Results.Ok(items.Select(i => new PendingApprovalView(
                i.SignOffId, i.TargetId, i.Version, i.MissionId, i.CurrentStep, i.Depth, i.ConfidentialityCode)).ToList());
        });

        // --- US-051 : décision (approve / requestChanges / reject). Motif obligatoire côté service. -------
        v1.MapPost("/signoffs/{signOffId}/decisions", async (
            string signOffId, SignOffDecisionBody body, HttpContext ctx, SignOffModule mod, DocumentsModule docs, IAccessProfileStore profiles, CancellationToken ct) =>
        {
            var profile = HostRequestsProfileResolver.Resolve(ctx, profiles);
            var command = new RecordDecisionCommand
            {
                // Code de rôle CANONIQUE « P0x » attendu par la politique BC-05 (aligné AdministrationApiEndpoints).
                Actor = SignOffActorMapping.ToActor(profile),
                SignOffId = signOffId,
                Verdict = body.Verdict,
                Comment = body.Comment,
                ExpectedVersion = body.ExpectedVersion,
            };

            try
            {
                await mod.RecordDecision.DecideAsync(command, ct);
                var refreshed = await mod.Repository.GetAsync(signOffId, ct);
                if (refreshed is null)
                    return Results.StatusCode(StatusCodes.Status404NotFound);

                // RETOUR BC-05 → BC-04 (R-SGN-02) — contrepartie documentaire de l'approbation, CÂBLÉE SUR LE CHEMIN
                // VIF (auparavant faite UNIQUEMENT par le seeder de démo : l'approbation via l'API laissait la version
                // « en attente d'approbation » côté BC-04, invisible du SG). Quand le sign-off atteint l'état terminal
                // Approved sur une cible Final Document, on marque la version EXACTE « signée » via le service testé
                // (idempotent, acteur système, badge calculé serveur). Best-effort : un échec n'invalide pas la
                // décision BC-05 déjà enregistrée (source de vérité du verdict). Multi-étapes : ne se déclenche qu'à
                // l'approbation FINALE (State == Approved), jamais sur une étape intermédiaire (InReview).
                if (refreshed.State == SignOffState.Approved
                    && refreshed.Target.Kind == SignOffTargetKind.FinalDocument)
                {
                    docs.SourceOfTruth.RecordSignOffApproval(refreshed.Target.TargetId, refreshed.Target.Version);
                }

                return Results.Ok(ToPanelView(profile, refreshed));
            }
            catch (SignOffAuthorizationException)
            {
                // 403 neutre — aucun contenu révélé (non-divulgation).
                return Results.StatusCode(StatusCodes.Status403Forbidden);
            }
            catch (SignOffStateException ex)
            {
                // 409 — version obsolète / état incompatible ; message ciblé sans fuite.
                return Results.Json(new { message = ex.Message }, statusCode: StatusCodes.Status409Conflict);
            }
            catch (SignOffValidationException ex)
            {
                // 409 — motif manquant pour requestChanges/reject (aligné sur le mapping front conflict).
                return Results.Json(new { message = ex.Message }, statusCode: StatusCodes.Status409Conflict);
            }
        });

        // --- US-054 (R-AUDIT-06) : demander un NOUVEAU Sign-off pour la nouvelle version faisant foi. ------
        //     Autorisé seulement depuis un Sign-off CLÔTURÉ défavorablement (ChangesRequested/Rejected).
        //     Compose BC-04 (version courante faisant foi de la cible) → BC-04→BC-05 (submit-sign-off réel).
        //     La garde de soumission (pivot P03 habilité sur la mission) est appliquée par le service BC-04.
        v1.MapPost("/signoffs/{signOffId}/new-version", async (
            string signOffId, HttpContext ctx, SignOffModule signOffMod, DocumentsModule docsMod,
            IAccessProfileStore profiles, CancellationToken ct) =>
        {
            var profile = HostRequestsProfileResolver.Resolve(ctx, profiles);

            var process = await signOffMod.Repository.GetAsync(signOffId, ct);
            if (process is null)
                return Results.StatusCode(StatusCodes.Status404NotFound);

            // Relance possible uniquement après un renvoi/refus (R-SGN-03). Un Sign-off encore en cours ou
            // déjà approuvé n'a pas à être « relancé ».
            if (process.State is not (SignOffState.ChangesRequested or SignOffState.Rejected))
                return Results.Json(
                    new { message = "Le sign-off en cours n'appelle pas de relance." },
                    statusCode: StatusCodes.Status409Conflict);

            // Garde P03 (demandeur habilité) — cohérente avec la garde de soumission BC-04 ; 403 neutre sinon.
            var actor = SignOffActorMapping.ToActor(profile);
            if (!new RoleBasedSignOffAuthorization().CanRequestApproval(actor, process.Target))
                return Results.StatusCode(StatusCodes.Status403Forbidden);

            // Version COURANTE faisant foi de la cible (BC-04). Le sign-off porte VersionId comme « Version ».
            var current = docsMod.Consultation.ListCurrentForMission(profile, process.Target.MissionId);
            if (!current.Success)
                return DocProblem(current.Failure, current.Message);

            var match = current.Value!.FirstOrDefault(v => v.FinalDocId == process.Target.TargetId);

            // Aucune nouvelle version encore soumise : la version courante est TOUJOURS celle qui a été renvoyée
            // → état Vide côté front (« aucune nouvelle version encore soumise »), pas d'oracle d'existence.
            if (match is null || string.Equals(match.VersionId, process.Target.Version, StringComparison.Ordinal))
                return Results.Json(
                    new { message = "Aucune nouvelle version n'a encore été soumise." },
                    statusCode: StatusCodes.Status409Conflict);

            // Soumettre la nouvelle version faisant foi au sign-off (fige + crée un Sign-off réel BC-05).
            var submit = docsMod.SignOff.SubmitForSignOff(profile, match.FinalDocId, match.VersionId);
            if (!submit.Success)
                return DocProblem(submit.Failure, submit.Message);

            var newTarget = SignOffTarget.Create(
                SignOffTargetKind.FinalDocument, submit.Value!.FinalDocId, submit.Value.VersionId, submit.Value.MissionId);
            var newSignOffId = RequestApprovalService.BuildSignOffId(newTarget);
            var created = await signOffMod.Repository.GetAsync(newSignOffId, ct);
            return created is null
                ? Results.StatusCode(StatusCodes.Status500InternalServerError)
                : Results.Ok(ToPanelView(profile, created));
        });

        return app;
    }

    /// <summary>Projette un <see cref="SignOffProcess"/> en vue front enrichie des drapeaux d'habilitation.</summary>
    private static SignOffPanelView ToPanelView(Edatadoc.Access.Domain.AccessProfile profile, SignOffProcess process)
    {
        var view = SignOffView.From(process);
        return new SignOffPanelView(
            view.SignOffId, view.TargetId, view.TargetKind, view.Version, view.MissionId,
            view.StateCode, view.CurrentStep, view.Depth, view.ConfidentialityCode,
            view.Decisions, ComputeCanDecide(profile, process), ComputeCanRequestNewSignOff(profile, process));
    }

    /// <summary>
    /// Drapeau d'affichage : le contexte courant est-il l'approbateur habilité de l'étape courante ?
    /// Réutilise la politique d'autorisation TESTÉE (RoleBasedSignOffAuthorization) — aucune règle réécrite.
    /// </summary>
    private static bool ComputeCanDecide(Edatadoc.Access.Domain.AccessProfile profile, SignOffProcess process)
    {
        if (process.State is not (SignOffState.Requested or SignOffState.InReview))
            return false;
        var actor = SignOffActorMapping.ToActor(profile);
        return new RoleBasedSignOffAuthorization().CanDecide(actor, process.Target, process.CurrentStep);
    }

    /// <summary>
    /// US-054 : le contexte courant peut-il DEMANDER un nouveau Sign-off ? Seulement après un renvoi/refus
    /// (ChangesRequested/Rejected) ET s'il est un demandeur habilité (P03). Même garde que la relance réelle.
    /// </summary>
    private static bool ComputeCanRequestNewSignOff(Edatadoc.Access.Domain.AccessProfile profile, SignOffProcess process)
    {
        if (process.State is not (SignOffState.ChangesRequested or SignOffState.Rejected))
            return false;
        var actor = SignOffActorMapping.ToActor(profile);
        return new RoleBasedSignOffAuthorization().CanRequestApproval(actor, process.Target);
    }

    /// <summary>Mappe un échec BC-04 sur un statut HTTP. Forbidden/NotFound NEUTRES (non-divulgation).</summary>
    private static IResult DocProblem(EDataDoc.Modules.Documents.Application.FailureKind failure, string? message) => failure switch
    {
        EDataDoc.Modules.Documents.Application.FailureKind.Validation => Results.Json(new { message }, statusCode: StatusCodes.Status422UnprocessableEntity),
        EDataDoc.Modules.Documents.Application.FailureKind.Forbidden => Results.StatusCode(StatusCodes.Status403Forbidden),
        EDataDoc.Modules.Documents.Application.FailureKind.NotFound => Results.StatusCode(StatusCodes.Status404NotFound),
        EDataDoc.Modules.Documents.Application.FailureKind.Conflict => Results.Json(new { message }, statusCode: StatusCodes.Status409Conflict),
        EDataDoc.Modules.Documents.Application.FailureKind.Unavailable => Results.StatusCode(StatusCodes.Status503ServiceUnavailable),
        _ => Results.StatusCode(StatusCodes.Status500InternalServerError),
    };
}
