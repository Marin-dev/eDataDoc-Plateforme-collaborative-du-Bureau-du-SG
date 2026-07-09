using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;
using EDataDoc.Api.Adapters;
using EDataDoc.Modules.Knowledge;
using EDataDoc.Modules.Knowledge.Application;
using EDataDoc.Modules.Knowledge.Domain;

namespace EDataDoc.Api.Endpoints;

// ================================================================================================
//  CORRECTIF D'INTÉGRATION G5/F5 — Surface HTTP du Knowledge Centre (BC-06, US-081 parcours / US-082 réemploi).
//
//  POURQUOI : les services BC-06 KnowledgeCentreReader (US-081) et ContentReuseService (US-082) étaient
//  TESTÉS (verts) mais SANS surface HTTP ; le front (KnowledgeCentreBrowser) appelle /api/v1/knowledge-centre*
//  qui n'existaient pas. Ces endpoints EXPOSENT les services déjà testés — ILS N'AJOUTENT AUCUNE LOGIQUE
//  MÉTIER (INVARIANT ADR-001). Chaque endpoint : (1) résout le profil simulé courant (cookie x-sim-profile,
//  NonProduction), (2) délègue au service applicatif BC-06, (3) traduit le KnowledgeResult en statut HTTP.
//  Cloisonnement (R-SRC-02), R-REP-02 et autorisation de réemploi (P03) restent CÔTÉ SERVICE.
//
//  Contrat aligné sur knowledgeCentreApi.ts : camelCase (JsonSerializerDefaults.Web) + enums en chaîne
//  (JsonStringEnumConverter, Program.cs) → category / confidentiality lisibles. La vue Browse est PROJETÉE
//  en une liste ordonnée de catégories (au lieu d'un dictionnaire à clé enum) pour un contrat JSON stable.
// ================================================================================================

/// <summary>Corps de la commande de réemploi (US-082). Miroir de <c>ReusePayload</c> (front). L'EntryId vient de la route.</summary>
internal sealed record ReuseBody(string? TargetMissionId);

/// <summary>Corps de la commande de publication d'une annonce du DataDoc Wall (O4). Miroir de <c>PublishWallPostPayload</c> (front).</summary>
internal sealed record PublishWallBody(
    string? Title, string? Body, WallPostCategory? Category, ConfidentialityLevel? Confidentiality,
    string? DepartmentCode, string? RelatedMissionId);

/// <summary>Corps de la commande de gestion d'une entrée d'annuaire (O4). Miroir de <c>UpsertDirectoryPayload</c> (front).</summary>
internal sealed record UpsertDirectoryBody(
    string? EntryId, DirectoryEntryKind Kind, string? Name, string? Role, string? Organization, string? Email,
    string? Phone, string? City, string? ContactPhone, string? Notes, string? Country,
    ConfidentialityLevel? Confidentiality, string? DepartmentCode, IReadOnlyList<string>? Tags);

/// <summary>Une catégorie du Knowledge Centre et ses entrées habilitées (US-081). Category = valeur EN canonique.</summary>
internal sealed record KnowledgeCentreCategoryDto(KnowledgeCategory Category, IReadOnlyList<KnowledgeCentreEntryView> Entries);

/// <summary>Réponse du parcours (US-081) : catégories ordonnées + total visible + drapeau Vide + pagination bornée.</summary>
internal sealed record KnowledgeCentreResponse(
    IReadOnlyList<KnowledgeCentreCategoryDto> Categories, int TotalVisible, bool IsEmpty,
    int Page, int PageSize, bool HasMore);

/// <summary>Mappe les routes HTTP du Knowledge Centre consommées par le front sur les services applicatifs testés.</summary>
public static class KnowledgeCentreApiEndpoints
{
    // Ordre d'affichage stable des catégories (US-081 : parcours par catégories).
    private static readonly KnowledgeCategory[] CategoryOrder =
    {
        KnowledgeCategory.MissionReport,
        KnowledgeCategory.Reference,
        KnowledgeCategory.Template,
        KnowledgeCategory.Guideline,
        KnowledgeCategory.KeyCorporateDocument,
    };

    public static IEndpointRouteBuilder MapKnowledgeCentreApi(this IEndpointRouteBuilder app)
    {
        var v1 = app.MapGroup("/api/v1");

        // --- US-081 : parcours cloisonné, regroupé par catégorie (sert l'état Vide / la sortie). ------
        //     Paramètres BORNÉS/VALIDÉS côté serveur (SEC l.31 / NFR l.27) : page & pageSize sont clampés
        //     par le service ; category est parsée contre l'ensemble FERMÉ de l'enum (valeur inconnue
        //     ignorée → toutes catégories), jamais une erreur qui fuiterait les valeurs valides.
        v1.MapGet("/knowledge-centre", (
            int? page, int? pageSize, string? category,
            HttpContext ctx, KnowledgeModule mod, IAccessProfileStore profiles) =>
        {
            var profile = HostRequestsProfileResolver.Resolve(ctx, profiles);

            KnowledgeCategory? categoryFilter =
                Enum.TryParse<KnowledgeCategory>(category, ignoreCase: true, out var parsed) ? parsed : null;

            var query = new KnowledgeCentreBrowseQuery
            {
                Page = page ?? 1,
                PageSize = pageSize ?? KnowledgeCentreBrowseQuery.DefaultPageSize,
                Category = categoryFilter,
            };

            var result = mod.KnowledgeCentre.Browse(profile, query);
            if (!result.Success)
                return Problem(result.Failure, result.Field, result.Message);

            var view = result.Value!;
            var categories = CategoryOrder
                .Where(c => view.ByCategory.ContainsKey(c))
                .Select(c => new KnowledgeCentreCategoryDto(c, view.ByCategory[c]))
                .ToList();
            return Results.Ok(new KnowledgeCentreResponse(
                categories, view.TotalVisible, view.IsEmpty, view.Page, view.PageSize, view.HasMore));
        });

        // --- US-081 : consultation d'une entrée précise (journalisée ; refus NEUTRE si non habilitée). --
        v1.MapGet("/knowledge-centre/{entryId}", (string entryId, HttpContext ctx, KnowledgeModule mod, IAccessProfileStore profiles) =>
        {
            var profile = HostRequestsProfileResolver.Resolve(ctx, profiles);
            return ToOk(mod.KnowledgeCentre.Consult(profile, entryId));
        });

        // --- E5 (T-E5-KNOWLEDGE-CONTENT-READ) : CONTENU texte d'une entrée, consommé par le visualiseur E4 (front). ---
        //     RÉUTILISE EXACTEMENT la garde d'accès de la consultation (KnowledgeCentreReader.ConsultContent :
        //     cloisonnement R-SRC-02 + confidentialité + Published R-REP-02) → 404 NEUTRE hors périmètre (aucune
        //     fuite d'existence). AUCUNE logique métier ici (ADR-001) : le host se contente de servir le flux texte
        //     du corps déjà neutralisé au stockage (inerte, ADR-013). Route à segment terminal LITTÉRAL "content"
        //     (le routage ASP.NET la distingue de "/knowledge-centre/{entryId}"). Même patron que documents/requests /content.
        v1.MapGet("/knowledge-centre/{entryId}/content", (string entryId, HttpContext ctx, KnowledgeModule mod, IAccessProfileStore profiles) =>
        {
            var profile = HostRequestsProfileResolver.Resolve(ctx, profiles);
            var result = mod.KnowledgeCentre.ConsultContent(profile, entryId);
            if (!result.Success)
                return Problem(result.Failure, result.Field, result.Message);

            var bytes = System.Text.Encoding.UTF8.GetBytes(result.Value ?? string.Empty);
            return Results.File(bytes, "text/plain; charset=utf-8", $"knowledge-{entryId}.txt");
        });

        // --- F5 / US-082 : missions ÉDITABLES par le profil (alimente le sélecteur de mission cible). ----
        //     Route LITTÉRALE placée AVANT "/knowledge-centre/{entryId}" (le routage ASP.NET privilégie le
        //     segment littéral) : liste filtrée par droits CÔTÉ SERVICE, jamais une saisie d'ID libre.
        v1.MapGet("/knowledge-centre/editable-missions", (HttpContext ctx, KnowledgeModule mod, IAccessProfileStore profiles) =>
        {
            var profile = HostRequestsProfileResolver.Resolve(ctx, profiles);
            return ToOk(mod.Reuse.ListEditableTargets(profile));
        });

        // --- US-082 : réutiliser un contenu autorisé dans une nouvelle mission (P03 ; compteur K8). -----
        v1.MapPost("/knowledge-centre/{entryId}/reuse", (string entryId, ReuseBody body, HttpContext ctx, KnowledgeModule mod, IAccessProfileStore profiles) =>
        {
            var profile = HostRequestsProfileResolver.Resolve(ctx, profiles);
            var command = new ReuseContentCommand
            {
                EntryId = entryId,
                TargetMissionId = body.TargetMissionId ?? string.Empty,
            };
            return ToOk(mod.Reuse.Reuse(profile, command));
        });

        // ── O4 — DataDoc Wall : fil d'annonces cloisonné (lecture pour tous les habilités) + publication ───
        //    Segments LITTÉRAUX ("wall", "directory") : le routage ASP.NET les privilégie sur "{entryId}".
        //    Le cloisonnement (R-ACC-04) et les gardes d'écriture (P03/P07 Wall, P05/P07 annuaires) restent
        //    CÔTÉ SERVICE — le host ne fait que résoudre le profil et déléguer (ADR-001).

        // Fil du Wall : annonces habilitées, ordre anté-chronologique (état Vide → sortie côté UI).
        v1.MapGet("/knowledge-centre/wall", (HttpContext ctx, KnowledgeModule mod, IAccessProfileStore profiles) =>
        {
            var profile = HostRequestsProfileResolver.Resolve(ctx, profiles);
            return ToOk(mod.Wall.ListPosts(profile));
        });

        // Publier une annonce — garde SERVEUR P03/P07 (403 neutre + journalisé sinon).
        v1.MapPost("/knowledge-centre/wall", (PublishWallBody body, HttpContext ctx, KnowledgeModule mod, IAccessProfileStore profiles) =>
        {
            var profile = HostRequestsProfileResolver.Resolve(ctx, profiles);
            var command = new PublishWallPostCommand
            {
                Title = body.Title ?? string.Empty,
                Body = body.Body ?? string.Empty,
                Category = body.Category ?? WallPostCategory.Announcement,
                Confidentiality = body.Confidentiality ?? ConfidentialityLevel.PublicInternal,
                DepartmentCode = body.DepartmentCode,
                RelatedMissionId = body.RelatedMissionId,
            };
            return ToOk(mod.Wall.Publish(profile, command));
        });

        // ── O4 — Annuaires : répertoire filtrable Contacts/Hôtels (lecture cloisonnée) + gestion ────────────

        // Répertoire d'un type donné (kind=contact|hotel) + filtre léger optionnel (non-IA, côté données autorisées).
        v1.MapGet("/knowledge-centre/directory", (
            string? kind, string? filter, HttpContext ctx, KnowledgeModule mod, IAccessProfileStore profiles) =>
        {
            var profile = HostRequestsProfileResolver.Resolve(ctx, profiles);
            // kind parsé contre l'ensemble FERMÉ (défaut Contact si absent/inconnu — jamais une erreur qui fuiterait).
            var entryKind = Enum.TryParse<DirectoryEntryKind>(kind, ignoreCase: true, out var parsed)
                ? parsed : DirectoryEntryKind.Contact;
            var query = new DirectoryQuery { Kind = entryKind, Filter = filter };
            return ToOk(mod.Directory.ListDirectory(profile, query));
        });

        // Ajouter / mettre à jour une entrée d'annuaire — garde SERVEUR P05/P07 (403 neutre + journalisé sinon).
        v1.MapPost("/knowledge-centre/directory", (UpsertDirectoryBody body, HttpContext ctx, KnowledgeModule mod, IAccessProfileStore profiles) =>
        {
            var profile = HostRequestsProfileResolver.Resolve(ctx, profiles);
            var command = new UpsertDirectoryEntryCommand
            {
                EntryId = body.EntryId,
                Kind = body.Kind,
                Name = body.Name ?? string.Empty,
                Role = body.Role,
                Organization = body.Organization,
                Email = body.Email,
                Phone = body.Phone,
                City = body.City,
                ContactPhone = body.ContactPhone,
                Notes = body.Notes,
                Country = body.Country,
                Confidentiality = body.Confidentiality ?? ConfidentialityLevel.PublicInternal,
                DepartmentCode = body.DepartmentCode,
                Tags = body.Tags,
            };
            return ToOk(mod.Directory.Upsert(profile, command));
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
