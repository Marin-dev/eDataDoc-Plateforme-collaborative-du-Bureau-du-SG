using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;
using EDataDoc.Api.Adapters;
using EDataDoc.Modules.Requests;
using EDataDoc.Modules.Requests.Application;

namespace EDataDoc.Api.Endpoints;

// ================================================================================================
//  CORRECTIF D'INTÉGRATION G5/F1 — Surface HTTP du Bounded Context BC-03 (Demandes & Contributions).
//
//  POURQUOI : la lane BC-03 était testée (services applicatifs verts) mais SANS surface HTTP ; le front
//  (requestsApi.ts) appelait /api/v1/* qui n'existaient pas. Ces endpoints EXPOSENT les services déjà
//  testés (US-030/032/033/034/035/036 + US-002) au front — ILS N'AJOUTENT AUCUNE LOGIQUE MÉTIER
//  (INVARIANT ADR-001). Chaque endpoint : (1) résout le profil simulé courant, (2) délègue au service
//  applicatif, (3) traduit le RequestResult en statut HTTP. Autorisation & cloisonnement = CÔTÉ SERVICE.
//
//  Contrat aligné sur requestsApi.ts : camelCase (JsonSerializerDefaults.Web) + enums en chaîne
//  (JsonStringEnumConverter, configuré dans Program.cs) → status/classification lisibles par le front.
// ================================================================================================

/// <summary>Corps de création d'une demande d'inputs (US-030). Miroir de <c>CreateInputRequestPayload</c> (front).</summary>
internal sealed record CreateRequestBody(
    string? MissionId,
    string? MeetingRef,
    string? Title,
    string? Deliverables,
    string? Topic,
    string? Audience,
    string? TypeOfSpeech,
    string? Length,
    string? Comments,
    IReadOnlyList<string>? TargetDepartmentCodes,
    DateTimeOffset? SendBy,
    ConfidentialityLevel? Classification);

/// <summary>Pièce jointe entrante (US-032). Miroir de l'entrée <c>attachmentRefs</c> (front).</summary>
/// <remarks>ADR-039 : <c>ContentBase64</c> OPTIONNEL = octets réels du fichier (aperçu in-app du contenu).</remarks>
internal sealed record AttachmentBody(
    string Filename, string ContentType, long SizeBytes, string ContentRef, string? ContentBase64 = null);

/// <summary>Corps de soumission d'une contribution (US-032). Miroir de <c>SubmitContributionPayload</c> (front).</summary>
internal sealed record SubmitBody(
    string? InlineContent,
    IReadOnlyList<string>? ProposedTopics,
    IReadOnlyList<AttachmentBody>? AttachmentRefs,
    // US-046 (DEC-0109) : lien/chemin fichier optionnel. Miroir de SubmitContributionPayload.sourceFileLink.
    string? SourceFileLink);

/// <summary>Corps de sauvegarde de brouillon (US-032, R-AUDIT-05). Miroir de <c>SaveDraftPayload</c> (front).</summary>
internal sealed record SaveDraftBody(string? Content, IReadOnlyList<string>? ProposedTopics);

/// <summary>Corps porteur d'un motif optionnel (US-033 « no inputs », US-035 annulation).</summary>
internal sealed record ReasonBody(string? Reason);

/// <summary>Corps porteur d'un feedback de révision (US-034).</summary>
internal sealed record FeedbackBody(string? Feedback);

/// <summary>Mappe les routes HTTP BC-03 consommées par le front sur les services applicatifs testés.</summary>
public static class RequestsApiEndpoints
{
    public static IEndpointRouteBuilder MapRequestsApi(this IEndpointRouteBuilder app)
    {
        var v1 = app.MapGroup("/api/v1");

        // --- US-031 : Request Centre côté Department (lecture cloisonnée serveur). --------------------
        v1.MapGet("/request-centre", (HttpContext ctx, RequestsModule mod, IAccessProfileStore profiles) =>
        {
            var profile = HostRequestsProfileResolver.Resolve(ctx, profiles);
            return ToOk(mod.RequestCentre.ListMyRequests(profile));
        });

        v1.MapGet("/request-centre/{draftId}", (string draftId, HttpContext ctx, RequestsModule mod, IAccessProfileStore profiles) =>
        {
            var profile = HostRequestsProfileResolver.Resolve(ctx, profiles);
            return ToOk(mod.RequestCentre.GetMyDraft(profile, draftId));
        });

        // --- US-030 : créer une demande d'inputs (DataDoc). ------------------------------------------
        v1.MapPost("/input-requests", (CreateRequestBody body, HttpContext ctx, RequestsModule mod, IAccessProfileStore profiles) =>
        {
            var profile = HostRequestsProfileResolver.Resolve(ctx, profiles);
            var command = new CreateInputRequestCommand
            {
                MissionId = body.MissionId,
                MeetingRef = body.MeetingRef,
                Title = body.Title,
                Deliverables = body.Deliverables,
                Topic = body.Topic,
                Audience = body.Audience,
                TypeOfSpeech = body.TypeOfSpeech,
                Length = body.Length,
                Comments = body.Comments,
                TargetDepartmentCodes = body.TargetDepartmentCodes ?? Array.Empty<string>(),
                SendBy = body.SendBy ?? default,
                Classification = body.Classification ?? ConfidentialityLevel.PublicInternal,
            };

            var result = mod.Creation.Create(profile, command);
            return result.Success
                ? Results.Ok(new { requestId = result.Value!.Id.Value })
                : Problem(result.Failure, result.Field, result.Message);
        });

        // --- US-030 (R-AUDIT-09) : ENREGISTRER COMME BROUILLON — persiste la saisie SANS émettre la demande.
        //     La demande reste au stade brouillon (aucun Draft généré, aucune notification). Garde DataDoc serveur.
        v1.MapPost("/input-requests/draft", (CreateRequestBody body, HttpContext ctx, RequestsModule mod, IAccessProfileStore profiles) =>
        {
            var profile = HostRequestsProfileResolver.Resolve(ctx, profiles);
            var command = new CreateInputRequestCommand
            {
                MissionId = body.MissionId,
                MeetingRef = body.MeetingRef,
                Title = body.Title,
                Deliverables = body.Deliverables,
                Topic = body.Topic,
                Audience = body.Audience,
                TypeOfSpeech = body.TypeOfSpeech,
                Length = body.Length,
                Comments = body.Comments,
                TargetDepartmentCodes = body.TargetDepartmentCodes ?? Array.Empty<string>(),
                SendBy = body.SendBy ?? default,
                Classification = body.Classification ?? ConfidentialityLevel.PublicInternal,
            };

            var result = mod.Creation.SaveDraft(profile, command);
            return result.Success
                ? Results.Ok(new { draftRef = result.Value!.DraftRef })
                : Problem(result.Failure, result.Field, result.Message);
        });

        // --- US-032 : compléter & soumettre une contribution (Contributeur Department). --------------
        v1.MapPost("/drafts/{draftId}/contribution", (string draftId, SubmitBody body, HttpContext ctx, RequestsModule mod, IAccessProfileStore profiles) =>
        {
            var profile = HostRequestsProfileResolver.Resolve(ctx, profiles);
            var command = new SubmitContributionCommand
            {
                DraftId = draftId,
                InlineContent = body.InlineContent,
                ProposedTopics = body.ProposedTopics ?? Array.Empty<string>(),
                Attachments = (body.AttachmentRefs ?? Array.Empty<AttachmentBody>())
                    // ADR-039 : transporte les octets réels (base64) quand le front les fournit (aperçu in-app).
                    .Select(a => new IncomingAttachment(a.Filename, a.ContentType, a.SizeBytes, a.ContentRef, a.ContentBase64))
                    .ToList(),
                SourceFileLink = body.SourceFileLink,
            };
            return ToOk(mod.Contribution.Submit(profile, command));
        });

        // --- ADR-039 : APERÇU d'une contribution (texte intégral + pièces jointes avec indicateur/URI de -----
        //     contenu prévisualisable). Garde SERVEUR (rôle habilité P03/P04 + cloisonnement Department) :
        //     403 hors rôle ; 404 NEUTRE si introuvable OU hors périmètre (aucun oracle). AUCUN ContentRef
        //     exposé. Délégation au read service testé ContributionContentReader (ADR-001).
        v1.MapGet("/contributions/{contributionId}/preview",
            (string contributionId, HttpContext ctx, RequestsModule mod, IAccessProfileStore profiles) =>
        {
            var profile = HostRequestsProfileResolver.Resolve(ctx, profiles);
            return ToOk(mod.Content.GetPreview(profile, contributionId));
        });

        // --- ADR-039 : CONTENU RÉEL (octets) d'une pièce jointe d'une contribution, pour rendu in-app (E4). --
        //     MÊME garde que l'aperçu (rôle + cloisonnement). 403 hors rôle ; 404 NEUTRE si introuvable / hors
        //     périmètre / index invalide / aucun octet stocké (Production fail-closed). Renvoie octets +
        //     Content-Type + Content-Disposition inline. Adressage par identité + INDEX (jamais ContentRef).
        v1.MapGet("/contributions/{contributionId}/attachments/{index:int}/content",
            (string contributionId, int index, HttpContext ctx, RequestsModule mod, IAccessProfileStore profiles) =>
        {
            var profile = HostRequestsProfileResolver.Resolve(ctx, profiles);
            var result = mod.Content.GetAttachmentContent(profile, contributionId, index);
            if (!result.Success)
                return Problem(result.Failure, result.Field, result.Message);
            var content = result.Value!;
            // `inline` : le navigateur/visualiseur affiche le contenu ; nom de fichier réel préservé.
            return Results.File(content.Bytes, content.ContentType, content.Filename, enableRangeProcessing: false);
        });

        // --- US-032 : enregistrer le brouillon serveur SANS soumettre (Contributeur Department). -------
        //     Le Draft reste Pending ; aucune Contribution créée, aucun événement de soumission. 404 neutre
        //     hors périmètre ; 409 si le Draft n'est plus en attente. Délégation au service testé (ADR-001).
        v1.MapPost("/drafts/{draftId}/save", (string draftId, SaveDraftBody? body, HttpContext ctx, RequestsModule mod, IAccessProfileStore profiles) =>
        {
            var profile = HostRequestsProfileResolver.Resolve(ctx, profiles);
            return ToOk(mod.Lifecycle.SaveDraft(profile, draftId, body?.Content, body?.ProposedTopics));
        });

        // --- US-033 : déclarer « No Inputs Intended » (Contributeur Department, depuis Pending). ------
        v1.MapPost("/drafts/{draftId}/no-inputs", (string draftId, ReasonBody? body, HttpContext ctx, RequestsModule mod, IAccessProfileStore profiles) =>
        {
            var profile = HostRequestsProfileResolver.Resolve(ctx, profiles);
            return ToOk(mod.Lifecycle.DeclareNoInputs(profile, draftId, body?.Reason));
        });

        // --- US-034 : renvoyer une contribution en révision (DataDoc, Submitted -> Pending). ---------
        v1.MapPost("/drafts/{draftId}/return", (string draftId, FeedbackBody? body, HttpContext ctx, RequestsModule mod, IAccessProfileStore profiles) =>
        {
            var profile = HostRequestsProfileResolver.Resolve(ctx, profiles);
            return ToOk(mod.Lifecycle.ReturnForRevision(profile, draftId, body?.Feedback));
        });

        // --- US-035 : annuler une demande / un draft sans suppression physique (DataDoc). ------------
        v1.MapPost("/drafts/{draftId}/cancel", (string draftId, ReasonBody? body, HttpContext ctx, RequestsModule mod, IAccessProfileStore profiles) =>
        {
            var profile = HostRequestsProfileResolver.Resolve(ctx, profiles);
            return ToOk(mod.Lifecycle.CancelDraft(profile, draftId, body?.Reason));
        });

        // --- US-039 : PORTE DE RÉVISION #1 — file des contributions reçues à réviser d'une mission (DataDoc P03).
        //     Lecture cloisonnée serveur : 403 neutre hors P03 (P04/P05), liste vide si rien à réviser. Aucune
        //     logique métier ici (ADR-001) : délégation au service testé ContributionReviewService.ListForReview.
        v1.MapGet("/missions/{missionId}/contributions/review", (string missionId, HttpContext ctx, RequestsModule mod, IAccessProfileStore profiles) =>
        {
            var profile = HostRequestsProfileResolver.Resolve(ctx, profiles);
            return ToOk(mod.Review.ListForReview(profile, missionId));
        });

        // --- US-094 (ADR-034) : APERÇU d'une contribution individuelle au contrôle (DataDoc P03). Grain contribution :
        //     texte INTÉGRAL neutralisé + métadonnées de pièces jointes (nom/type/taille, jamais ContentRef) + lien
        //     source US-046. Mêmes gardes que la file de révision : 403 neutre hors P03 ; 404 NEUTRE si introuvable
        //     OU hors périmètre OU autre mission (indistinct — non-divulgation). AUCUNE logique métier ici (ADR-001) :
        //     délégation au service testé ContributionReviewService.GetContributionPreview. Aucun flux binaire.
        v1.MapGet("/missions/{missionId}/contributions/{contributionId}/preview",
            (string missionId, string contributionId, HttpContext ctx, RequestsModule mod, IAccessProfileStore profiles) =>
        {
            var profile = HostRequestsProfileResolver.Resolve(ctx, profiles);
            return ToOk(mod.Review.GetContributionPreview(profile, missionId, contributionId));
        });

        // --- US-039 : VALIDER une contribution reçue (DataDoc P03) → elle devient sélectionnable à l'assemblage.
        //     403 neutre hors P03 ; 404 neutre hors périmètre ; 409 si le Draft n'est plus Submitted / déjà validée.
        //     Aucune logique métier ici (ADR-001) : délégation au service testé ContributionReviewService.
        v1.MapPost("/drafts/{draftId}/validate", (string draftId, HttpContext ctx, RequestsModule mod, IAccessProfileStore profiles) =>
        {
            var profile = HostRequestsProfileResolver.Resolve(ctx, profiles);
            return ToOk(mod.Review.ValidateContribution(profile, draftId));
        });

        // --- US-036 : suivi des demandes (DataDoc/Coordinator, statuts dérivés, tri overdue-first). ---
        //     Filtres FACULTATIFS (status/department/missionId) VALIDÉS et BORNÉS côté serveur (SEC-REQ-06) :
        //     un statut hors énumération est ignoré ; department/missionId sont bornés en longueur (anti-abus).
        //     Le filtrage par droits reste premier : un filtre ne fait jamais apparaître un hors-périmètre.
        v1.MapGet("/requests/tracking", (HttpContext ctx, RequestsModule mod, IAccessProfileStore profiles) =>
        {
            var profile = HostRequestsProfileResolver.Resolve(ctx, profiles);
            var filter = BuildTrackingFilter(ctx.Request.Query);
            return ToOk(mod.Tracking.Track(profile, filter));
        });

        // --- US-036 : « Relancer » un Draft encore Pending (DataDoc/Coordinator). Émet une relance ------
        //     plateforme (échéance approchante, US-037) via le port BC-09 DÉJÀ branché. 200 {ok:true} au
        //     succès ; 404 neutre hors périmètre ; 409 si le Draft n'est plus en attente. AUCUNE logique
        //     métier ici (ADR-001) : délégation au service applicatif testé DraftLifecycleService.SendReminder.
        v1.MapPost("/drafts/{draftId}/remind", (string draftId, HttpContext ctx, RequestsModule mod, IAccessProfileStore profiles) =>
        {
            var profile = HostRequestsProfileResolver.Resolve(ctx, profiles);
            return ToOk(mod.Lifecycle.SendReminder(profile, draftId));
        });

        // --- US-002 : tableau de bord d'accueil « Mes tâches / demandes » (agrégation BC-03 ↔ BC-09). -
        v1.MapGet("/dashboard/my-tasks", (HttpContext ctx, RequestsModule mod, IAccessProfileStore profiles) =>
        {
            var profile = HostRequestsProfileResolver.Resolve(ctx, profiles);
            return ToOk(mod.Dashboard.MyTasks(profile));
        });

        return app;
    }

    /// <summary>Longueur maximale bornée d'un paramètre de filtre libre (anti-abus, SEC-REQ-06).</summary>
    private const int MaxFilterParamLength = 64;

    /// <summary>
    /// Construit un <see cref="TrackingFilter"/> à partir des paramètres de requête, VALIDÉS et BORNÉS
    /// côté serveur (US-036 / SEC-REQ-06). Un statut hors énumération est ignoré (pas d'erreur) ; les
    /// identifiants libres (department/mission) sont bornés en longueur ; les valeurs vides → aucun filtre.
    /// Aucune logique métier (ADR-001) : seule la validation/normalisation d'entrée est faite ici.
    /// </summary>
    private static TrackingFilter? BuildTrackingFilter(IQueryCollection query)
    {
        DerivedDraftStatus? status = null;
        if (query.TryGetValue("status", out var rawStatus)
            && Enum.TryParse<DerivedDraftStatus>(rawStatus.ToString(), ignoreCase: true, out var parsed))
            status = parsed;

        var department = Bound(query.TryGetValue("department", out var d) ? d.ToString() : null);
        var missionId = Bound(query.TryGetValue("missionId", out var m) ? m.ToString() : null);

        if (status is null && department is null && missionId is null)
            return null;

        return new TrackingFilter { Status = status, DepartmentCode = department, MissionId = missionId };

        static string? Bound(string? value)
        {
            if (string.IsNullOrWhiteSpace(value)) return null;
            var trimmed = value.Trim();
            return trimmed.Length > MaxFilterParamLength ? trimmed[..MaxFilterParamLength] : trimmed;
        }
    }

    /// <summary>Traduit un <see cref="RequestResult{T}"/> porteur de valeur en réponse HTTP (200 ou statut d'échec neutre).</summary>
    private static IResult ToOk<T>(RequestResult<T> result) =>
        result.Success ? Results.Ok(result.Value) : Problem(result.Failure, result.Field, result.Message);

    /// <summary>Traduit un <see cref="RequestResult"/> de commande (sans valeur) : succès = 200 {ok:true}.</summary>
    private static IResult ToOk(RequestResult result) =>
        result.Success ? Results.Ok(new { ok = true }) : Problem(result.Failure, result.Field, result.Message);

    /// <summary>
    /// Mappe la nature d'échec applicative sur un statut HTTP. Forbidden/NotFound restent NEUTRES (aucun
    /// corps révélateur — non-divulgation R-INP-06/AB-01) ; Validation/Conflict portent un message de champ.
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
