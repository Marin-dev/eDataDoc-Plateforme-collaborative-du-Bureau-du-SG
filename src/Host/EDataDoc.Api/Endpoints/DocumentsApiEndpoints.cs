using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;
using EDataDoc.Api.Adapters;
using EDataDoc.Modules.Documents;
using EDataDoc.Modules.Documents.Application;
using EDataDoc.Modules.Documents.Domain;
using EDataDoc.Modules.SignOff.Application;
using EDataDoc.Modules.SignOff.Domain;

namespace EDataDoc.Api.Endpoints;

// ================================================================================================
//  CORRECTIF D'INTÉGRATION G5/F2 — Surface HTTP du Bounded Context BC-04 (Production documentaire).
//
//  POURQUOI : la lane BC-04 était testée (services applicatifs verts) mais SANS surface HTTP ; le front
//  (documentsApi.ts) appelait /api/v1/final-documents/* et /api/v1/missions/{id}/contributions/selectable
//  qui n'existaient pas (R-G5-07 pour BC-04). Ces endpoints EXPOSENT les services déjà testés
//  (US-040/041/042/043/044/061) au front — ILS N'AJOUTENT AUCUNE LOGIQUE MÉTIER (INVARIANT ADR-001).
//  Chaque endpoint : (1) résout le profil simulé courant (cookie x-sim-profile), (2) délègue au service
//  applicatif BC-04, (3) traduit le DocumentResult en statut HTTP NEUTRE. Autorisation (P03 pivot),
//  cloisonnement mission (IMissionAuthorization fail-closed) et confidentialité C3 = CÔTÉ SERVICE.
//
//  Contrat aligné sur documentsApi.ts : camelCase (JsonSerializerDefaults.Web) + enums en chaîne
//  (JsonStringEnumConverter, configuré dans Program.cs) → type/grouping/origin/badge/classification lisibles.
// ================================================================================================

/// <summary>Corps d'assemblage (US-041). Miroir de <c>AssembleDocumentPayload</c> (front).</summary>
internal sealed record AssembleBody(
    string? MissionId,
    DocumentType? DocumentType,
    Grouping? Grouping,
    IReadOnlyList<string>? ContributionIds,
    // US-046 (DEC-0109) : lien/chemin fichier optionnel de la version produite.
    string? SourceFileLink);

/// <summary>Descripteur de fichier uploadé (US-042). Miroir de l'entrée <c>file</c> (front).</summary>
internal sealed record UploadFileBody(string? Filename, string? ContentType, long SizeBytes, string? ContentRef);

/// <summary>Corps d'upload manuel (US-042). Miroir de <c>UploadFinalDocumentPayload</c> (front).</summary>
internal sealed record UploadBody(
    string? MissionId,
    DocumentType? DocumentType,
    Grouping? Grouping,
    ConfidentialityLevel? Classification,
    string? OwnerDepartmentCode,
    UploadFileBody? File,
    // US-046 (DEC-0109) : lien/chemin fichier optionnel de la version uploadée.
    string? SourceFileLink);

/// <summary>
/// Réponse d'US-044 (submit-sign-off) : miroir plat de <c>FinalDocumentVersionView</c> (front) ENRICHI de
/// <c>signOffId</c> — l'identité du Sign-off réel créé dans BC-05 (T-006-F1), consommée par le front pour
/// ouvrir l'écran SignOffPanel sur la cible exacte.
/// </summary>
internal sealed record SubmitSignOffResponse(
    string FinalDocId,
    string VersionId,
    int Ordinal,
    string MissionId,
    DocumentType Type,
    Grouping Grouping,
    DocumentOrigin Origin,
    ConfidentialityLevel Classification,
    bool IsCurrentSourceOfTruth,
    bool IsFrozen,
    bool IsSigned,
    SourceOfTruthBadgeState Badge,
    int SourceContributionCount,
    string SignOffId,
    // US-046 : lien/chemin fichier de la version soumise (stocké tel quel) ou null.
    string? SourceFileLink);

/// <summary>Mappe les routes HTTP BC-04 consommées par le front sur les services applicatifs testés.</summary>
public static class DocumentsApiEndpoints
{
    public static IEndpointRouteBuilder MapDocumentsApi(this IEndpointRouteBuilder app)
    {
        var v1 = app.MapGroup("/api/v1");

        // --- US-040 : contributions retenables pour consolidation (lecture cloisonnée serveur, R-CON-03). ----
        v1.MapGet("/missions/{missionId}/contributions/selectable",
            (string missionId, string? documentType, string? departmentCode,
             HttpContext ctx, DocumentsModule mod, IAccessProfileStore profiles) =>
            {
                var actor = HostRequestsProfileResolver.Resolve(ctx, profiles);
                var query = new ConsolidationQuery
                {
                    MissionId = missionId,
                    DocumentType = ParseEnum<DocumentType>(documentType),
                    DepartmentCode = departmentCode,
                };
                return ToResult(mod.Consolidation.ListSelectable(actor, query));
            });

        // --- US-041 : assembler un Final Document (« Generate Document »), pivot DataDoc P03. -----------------
        v1.MapPost("/final-documents/assemble",
            (AssembleBody body, HttpContext ctx, DocumentsModule mod, EDataDoc.Modules.Mission.MissionModule missions, IAccessProfileStore profiles) =>
            {
                var actor = HostRequestsProfileResolver.Resolve(ctx, profiles);
                var command = new AssembleDocumentCommand
                {
                    MissionId = body.MissionId ?? string.Empty,
                    DocumentType = body.DocumentType ?? DocumentType.Other,
                    Grouping = body.Grouping ?? Grouping.ByType,
                    ContributionIds = body.ContributionIds ?? Array.Empty<string>(),
                    SourceFileLink = body.SourceFileLink,
                };
                var result = mod.Assembly.Assemble(actor, command);
                // BC-04 → BC-02 (CÂBLAGE CHEMIN VIF) : dès qu'un document est assemblé, matérialiser le Mission
                // Package du workspace pour que le cycle de vie mission puisse franchir la garde d'artefact R-MIS-06
                // (PackageAssembled → AwaitingSignOff → … → Delivered) et devenir consultable par le SG. Auparavant
                // SEUL le seeder de démo posait ce package (ws.SetPackage) : une mission créée par l'app restait
                // bloquée à « aucun document assemblé ». Best-effort et GARDÉ (ne réécrit jamais un package existant).
                if (result.Success)
                    TryAttachMissionPackage(missions, command.MissionId, result.Value!.FinalDocId);
                return ToResult(result);
            });

        // --- US-042 : upload manuel d'un Final Document (origin = Uploaded), pivot DataDoc P03. ---------------
        v1.MapPost("/final-documents/upload",
            (UploadBody body, HttpContext ctx, DocumentsModule mod, IAccessProfileStore profiles) =>
            {
                var actor = HostRequestsProfileResolver.Resolve(ctx, profiles);
                var file = body.File;
                var command = new UploadFinalDocumentCommand
                {
                    MissionId = body.MissionId ?? string.Empty,
                    DocumentType = body.DocumentType ?? DocumentType.Other,
                    Grouping = body.Grouping ?? Grouping.ByType,
                    Classification = body.Classification ?? ConfidentialityLevel.Confidential,
                    OwnerDepartmentCode = body.OwnerDepartmentCode,
                    File = new IncomingFinalDocument(
                        file?.Filename ?? string.Empty,
                        file?.ContentType ?? string.Empty,
                        file?.SizeBytes ?? 0,
                        file?.ContentRef ?? string.Empty),
                    SourceFileLink = body.SourceFileLink,
                };
                return ToResult(mod.Upload.Upload(actor, command));
            });

        // --- US-043 : marquer une version comme faisant foi (supersession atomique R-FIN-01). -----------------
        v1.MapPost("/final-documents/{finalDocId}/versions/{versionId}/mark-source-of-truth",
            (string finalDocId, string versionId, HttpContext ctx, DocumentsModule mod, IAccessProfileStore profiles) =>
            {
                var actor = HostRequestsProfileResolver.Resolve(ctx, profiles);
                return ToResult(mod.SourceOfTruth.MarkAsSourceOfTruth(actor, finalDocId, versionId));
            });

        // --- US-044 : soumettre au sign-off (figement R-FIN-04 puis création réelle du Sign-off BC-05). --------
        // T-006-F1 : la prise BC-04→BC-05 crée désormais un Sign-off réel ; la réponse EXPOSE son identité
        // (signOffId) pour que le front ouvre l'écran SignOffPanel sur la bonne cible (au lieu du finalDocId).
        v1.MapPost("/final-documents/{finalDocId}/versions/{versionId}/submit-sign-off",
            (string finalDocId, string versionId, HttpContext ctx, DocumentsModule mod, IAccessProfileStore profiles) =>
            {
                var actor = HostRequestsProfileResolver.Resolve(ctx, profiles);
                var result = mod.SignOff.SubmitForSignOff(actor, finalDocId, versionId);
                if (!result.Success)
                    return Problem(result.Failure, result.Field, result.Message);

                var v = result.Value!;
                // Identité canonique du Sign-off dérivée de la cible versionnée exacte (source unique BC-05).
                var target = SignOffTarget.Create(SignOffTargetKind.FinalDocument, v.FinalDocId, v.VersionId, v.MissionId);
                var signOffId = RequestApprovalService.BuildSignOffId(target);
                return Results.Ok(new SubmitSignOffResponse(
                    v.FinalDocId, v.VersionId, v.Ordinal, v.MissionId, v.Type, v.Grouping, v.Origin,
                    v.Classification, v.IsCurrentSourceOfTruth, v.IsFrozen, v.IsSigned, v.Badge,
                    v.SourceContributionCount, signOffId, v.SourceFileLink));
            });

        // --- US-043 (lecture) : version faisant foi courante pour une clé (Mission, Type, Grouping). ----------
        v1.MapGet("/missions/{missionId}/final-documents/current",
            (string missionId, string? documentType, string? grouping,
             HttpContext ctx, DocumentsModule mod, IAccessProfileStore profiles) =>
            {
                var actor = HostRequestsProfileResolver.Resolve(ctx, profiles);
                var type = ParseEnum<DocumentType>(documentType) ?? DocumentType.Other;
                var group = ParseEnum<Grouping>(grouping) ?? Grouping.ByType;
                return ToResult(mod.Consultation.GetCurrentForKey(actor, missionId, type, group));
            });

        // --- US-061 : ouvrir une version précise (version non courante clairement marquée « antérieure »). ----
        v1.MapGet("/final-documents/{finalDocId}/versions/{versionId}",
            (string finalDocId, string versionId, HttpContext ctx, DocumentsModule mod, IAccessProfileStore profiles) =>
            {
                var actor = HostRequestsProfileResolver.Resolve(ctx, profiles);
                return ToResult(mod.Consultation.OpenVersion(actor, finalDocId, versionId));
            });

        // --- US-043 (workspace) : versions faisant foi de tous les Final Documents d'une mission. -------------
        v1.MapGet("/missions/{missionId}/final-documents/current-versions",
            (string missionId, HttpContext ctx, DocumentsModule mod, IAccessProfileStore profiles) =>
            {
                var actor = HostRequestsProfileResolver.Resolve(ctx, profiles);
                return ToResult(mod.Consultation.ListCurrentForMission(actor, missionId));
            });

        // --- US-045 (ADR-030) : APERÇU STRUCTURÉ d'une version consolidée (contenu texte + sources + marqueur).
        //     Réutilisable par P03 (relecture avant soumission), P02 (relecture avant sign-off) et P01
        //     (consultation). Garde de lecture SERVEUR (US-003) + cloisonnement C2/C3 : hors portée → 404 NEUTRE
        //     (non-divulgation). Aucun appel binaire externe (résidence des données G0 q8). État Vide (front) si
        //     la version n'a aucune section consolidée.
        v1.MapGet("/missions/{missionId}/documents/{docId}/versions/{versionId}/preview",
            (string missionId, string docId, string versionId, HttpContext ctx, DocumentsModule mod, IAccessProfileStore profiles) =>
            {
                var actor = HostRequestsProfileResolver.Resolve(ctx, profiles);
                return ToResult(mod.Preview.GetPreview(actor, missionId, docId, versionId));
            });

        // --- ADR-039 : CONTENU RÉEL du document ASSEMBLÉ (flux texte lisible in-app / téléchargeable). --------
        //     RÉUTILISE la garde de lecture existante (Consultation.GetAssembledContent : capacité ReadDocument
        //     + habilitation mission + C3) → 403 hors capacité ; 404 NEUTRE hors portée / autre mission /
        //     inexistant. AUCUNE logique métier ici (ADR-001) : le host se contente de COMPOSER le texte réel
        //     des Contributions sources (lecture BC-03 par identité), APRÈS que la garde BC-04 a autorisé. Le
        //     rendu binaire fidèle (DOCX/PDF) reste POST-MVP (ADR-028) ; ici un rendu texte POC parlant.
        v1.MapGet("/missions/{missionId}/final-documents/{finalDocId}/versions/{versionId}/content",
            (string missionId, string finalDocId, string versionId, HttpContext ctx, DocumentsModule mod,
             EDataDoc.Modules.Requests.RequestsModule requests, IAccessProfileStore profiles) =>
            {
                var actor = HostRequestsProfileResolver.Resolve(ctx, profiles);
                var descriptor = mod.Consultation.GetAssembledContent(actor, missionId, finalDocId, versionId);
                if (!descriptor.Success)
                    return Problem(descriptor.Failure, descriptor.Field, descriptor.Message);

                var d = descriptor.Value!;
                var rendered = ComposeAssembledText(requests, d);
                var bytes = System.Text.Encoding.UTF8.GetBytes(rendered);
                return Results.File(bytes, "text/plain; charset=utf-8", $"document-{d.FinalDocId}-v{d.Ordinal}.txt");
            });

        return app;
    }

    /// <summary>
    /// Compose (host-level, ADR-001 : aucune règle métier) le TEXTE RÉEL d'un document assemblé à partir des
    /// Contributions sources (lecture BC-03 par identité). Le texte inline d'une contribution est déjà
    /// neutralisé au stockage (SEC-REQ-19) ; il est ici transporté INERTE dans un flux texte (aucun HTML actif,
    /// aucun sink d'exécution — cohérent ADR-013). N'est appelé qu'APRÈS que la garde BC-04 a autorisé la lecture.
    /// </summary>
    private static string ComposeAssembledText(EDataDoc.Modules.Requests.RequestsModule requests, AssembledContentDescriptor d)
    {
        // Index des contributions par identité (contenu réel = SubmittedContentRef, le texte inline soumis).
        var byId = requests.Contributions.All().ToDictionary(c => c.Id.Value, c => c, StringComparer.Ordinal);
        var sb = new System.Text.StringBuilder();
        sb.AppendLine($"Document assemblé {d.FinalDocId} — version v{d.Ordinal} (mission {d.MissionId})");
        sb.AppendLine(new string('=', 60));
        var order = 0;
        foreach (var sourceId in d.SourceContributionIds)
        {
            order++;
            sb.AppendLine();
            if (byId.TryGetValue(sourceId, out var contribution))
            {
                sb.AppendLine($"Section {order} — Direction {contribution.Department.Code}");
                sb.AppendLine(contribution.SubmittedContentRef);
            }
            else
            {
                // Source non récupérable (texte non disponible) : listée mais vide — jamais d'appel externe.
                sb.AppendLine($"Section {order} — (contenu source indisponible)");
            }
        }
        if (order == 0)
            sb.AppendLine("(Aucune section consolidée — document sans contenu assemblé.)");
        return sb.ToString();
    }

    private static T? ParseEnum<T>(string? value) where T : struct, Enum =>
        !string.IsNullOrWhiteSpace(value) && Enum.TryParse<T>(value, ignoreCase: true, out var parsed) ? parsed : null;

    /// <summary>
    /// BC-04 → BC-02 : matérialise (best-effort, idempotent) le Mission Package du workspace à partir du Final
    /// Document assemblé, par IDENTITÉ seule (aucune donnée copiée — G0 q8). GARDÉ : n'attache que si le workspace
    /// existe ET n'a pas encore de package — ne réécrit JAMAIS un package déjà livré (MIS-DEMO-01 intact). Un échec
    /// n'invalide pas l'assemblage : BC-04 reste la source de vérité du document. Reflète, sur le chemin vif, ce que
    /// le seeder de démo faisait manuellement (DemoMissionSeeder.SetPackage).
    /// </summary>
    private static void TryAttachMissionPackage(EDataDoc.Modules.Mission.MissionModule missions, string missionId, string finalDocId)
    {
        try
        {
            var id = EDataDoc.Modules.Mission.Domain.MissionId.Of(missionId);
            if (!missions.Workspaces.TryGet(id, out var ws) || ws.Package is not null)
                return;
            ws.SetPackage(EDataDoc.Modules.Mission.Domain.MissionPackage.Create(
                EDataDoc.Modules.Mission.Domain.PackageId.Of($"PKG-{missionId}"),
                new[] { EDataDoc.Modules.Mission.Domain.FinalDocumentRef.Of(finalDocId) }));
            missions.Workspaces.Save(ws);
        }
        catch
        {
            // Projection best-effort : ne casse pas le parcours documentaire (BC-04 = source de vérité).
        }
    }

    /// <summary>Traduit un <see cref="DocumentResult{T}"/> en réponse HTTP (200 + valeur, ou statut d'échec neutre).</summary>
    private static IResult ToResult<T>(DocumentResult<T> result) =>
        result.Success ? Results.Ok(result.Value) : Problem(result.Failure, result.Field, result.Message);

    /// <summary>
    /// Mappe la nature d'échec applicative sur un statut HTTP. Forbidden/NotFound restent NEUTRES (aucun corps
    /// révélateur — non-divulgation) ; Validation/Conflict portent un message actionnable (type/taille, R-CON-03).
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
