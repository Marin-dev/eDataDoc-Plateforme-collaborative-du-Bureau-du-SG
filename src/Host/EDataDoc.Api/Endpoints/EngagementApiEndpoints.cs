using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;
using EDataDoc.Api.Adapters;
using EDataDoc.Modules.Planning;
using EDataDoc.Modules.Planning.Application;
using EDataDoc.Modules.Planning.Domain;
using EDataDoc.Modules.Planning.Infrastructure;

namespace EDataDoc.Api.Endpoints;

// ================================================================================================
//  CORRECTIF D'INTÉGRATION G5/F3 — Surface HTTP du Bounded Context BC-01 (Planning & Calendar).
//
//  POURQUOI : la lane BC-01 était testée (services applicatifs verts — US-011/012/023) mais SANS
//  surface HTTP ; le front (engagementApi.ts) appelait /api/v1/engagements* qui n'existaient pas
//  (R-G5-07). Ces endpoints EXPOSENT les services DÉJÀ TESTÉS au front — ILS N'AJOUTENT AUCUNE LOGIQUE
//  MÉTIER (INVARIANT ADR-001) : chaque écriture (1) résout le profil simulé courant, (2) délègue au
//  service applicatif BC-01, (3) traduit le PlanningResult en statut HTTP. Autorisation (P05 saisit,
//  P02 décide, P03/P05 gèrent les réunions) & cloisonnement = CÔTÉ SERVICE / POLITIQUE, jamais ici.
//
//  Les LECTURES (liste + détail) sont des PROJECTIONS sans logique métier : elles réutilisent la
//  politique de visibilité TESTÉE (CalendarVisibilityPolicy) pour ne jamais matérialiser un engagement
//  hors périmètre (non-divulgation R-ENG-03 : 404 neutre, indistinct d'un identifiant inconnu).
//
//  Contrat aligné sur engagementApi.ts : camelCase (JsonSerializerDefaults.Web) + enums en chaîne
//  (JsonStringEnumConverter, configuré dans Program.cs) → type/status/confidentiality lisibles par le front.
// ================================================================================================

/// <summary>Corps d'enregistrement d'une invitation (US-011). Miroir de <c>RegisterEngagementInput</c> (front).</summary>
internal sealed record RegisterEngagementBody(
    string? Title,
    EngagementType Type,
    string? Country,
    string? Location,
    DateTimeOffset Start,
    DateTimeOffset End,
    ConfidentialityLevel? Confidentiality);

/// <summary>Corps de décision d'engagement (US-012). Miroir de <c>RecordDecisionInput</c> (front). L'id vient de la route.</summary>
internal sealed record DecisionBody(DecisionAction Action, string? Rationale);

/// <summary>Corps d'ajout/mise à jour d'une réunion (US-023). Miroir de <c>MeetingInput</c> (front). L'id d'engagement vient de la route.</summary>
internal sealed record MeetingBody(string? Title, DateTimeOffset Start, DateTimeOffset End);

/// <summary>Vue de liste d'un engagement (sélection / état Vide). Seuls des engagements VISIBLES y figurent.</summary>
internal sealed record EngagementListItem(
    string EngagementId, string Title, string Type, DateTimeOffset Start, DateTimeOffset End,
    string DecisionStatus, string Confidentiality, int MeetingCount);

/// <summary>
/// Item de calendrier exposé au front (calendarApi.ts). Miroir de <c>EngagementCalendarItem</c> côté client.
/// <c>MissionId</c> (nullable) = MissionId canonique quand une mission est provisionnée pour cet engagement ET
/// lisible par le profil (projection BC-02). Le front navigue par ce MissionId (US-021) ; à défaut, la ligne
/// route vers l'espace engagement (US-012), jamais un cul-de-sac (R2).
/// </summary>
internal sealed record CalendarItemView(
    string EngagementId, string Title, string Type, DateTimeOffset Start, DateTimeOffset End,
    string DecisionStatus, string Confidentiality, int MeetingCount, string? MissionId);

/// <summary>Vue de décision courante (null pour Pending : rien à divulguer sur un décideur inexistant).</summary>
internal sealed record EngagementDecisionView(string Status, string? DecidedByProfileId, DateTimeOffset? DecidedAtUtc, string? Rationale);

/// <summary>Vue d'une réunion (US-023).</summary>
internal sealed record MeetingView(string MeetingId, string Title, DateTimeOffset Start, DateTimeOffset End);

/// <summary>
/// Vue détaillée d'un engagement (détail + décision + réunions) pour l'écran de décision.
/// <c>MissionId</c> (nullable) = MissionId canonique quand une mission est DÉJÀ provisionnée pour cet
/// engagement ET lisible par le profil (projection BC-02 cloisonnée — même source que le calendrier). Le
/// front l'utilise (B.3) pour proposer « Ouvrir l'espace mission » AU LIEU de « Créer une mission »
/// (empêche la création d'une 2e mission). Null = aucune mission (ou non lisible) : le CTA de création reste.
/// </summary>
internal sealed record EngagementDetailView(
    string EngagementId, string Title, string Type, string Country, string Location,
    DateTimeOffset Start, DateTimeOffset End, string Confidentiality,
    EngagementDecisionView Decision, IReadOnlyList<MeetingView> Meetings, string? MissionId);

/// <summary>Mappe les routes HTTP BC-01 consommées par le front sur les services applicatifs testés.</summary>
public static class EngagementApiEndpoints
{
    // Fenêtre de lecture de la liste : bornée SOUS la fenêtre max du service calendrier (370 j). On
    // regarde légèrement en arrière (invitations récentes) et loin en avant (missions planifiées).
    private static readonly TimeSpan ListLookback = TimeSpan.FromDays(30);
    private static readonly TimeSpan ListLookahead = TimeSpan.FromDays(335);

    public static IEndpointRouteBuilder MapEngagementApi(this IEndpointRouteBuilder app)
    {
        var v1 = app.MapGroup("/api/v1");

        // --- Liste des engagements visibles (sélection + état Vide « aucune invitation à décider »). ----
        // Réutilise la politique de visibilité TESTÉE (CalendarQueryService) : un engagement hors
        // périmètre n'est jamais matérialisé (R-ENG-03). Fenêtre large centrée sur maintenant.
        v1.MapGet("/engagements", (HttpContext ctx, PlanningModule mod, IAccessProfileStore profiles) =>
        {
            var profile = HostRequestsProfileResolver.Resolve(ctx, profiles);
            var now = DateTimeOffset.UtcNow;
            var result = mod.Calendar.GetCalendar(profile, now - ListLookback, now + ListLookahead);
            if (!result.Success)
                return Problem(result.Failure, result.Field, result.Message);

            var items = result.Value!
                .Select(i => new EngagementListItem(
                    i.EngagementId, i.Title, i.Type.ToString(), i.Start, i.End,
                    i.DecisionStatus.ToString(), i.Confidentiality.ToString(), i.MeetingCount))
                .ToList();
            return Results.Ok(items);
        });

        // --- Détail d'un engagement (détail + décision + réunions). Projection, visibilité appliquée. ---
        v1.MapGet("/engagements/{id}", (string id, HttpContext ctx, PlanningModule mod, EDataDoc.Modules.Mission.MissionModule missions, IAccessProfileStore profiles) =>
        {
            var profile = HostRequestsProfileResolver.Resolve(ctx, profiles);

            EngagementId engagementId;
            try { engagementId = EngagementId.Of(id); }
            catch (PlanningValidationException) { return Results.StatusCode(StatusCodes.Status404NotFound); }

            IReadOnlyList<Engagement> all;
            try { all = mod.Engagements.All(); }
            catch (EngagementStoreUnavailableException) { return Results.StatusCode(StatusCodes.Status503ServiceUnavailable); }

            var engagement = all.FirstOrDefault(e => e.Id == engagementId);
            // Non-divulgation (R-ENG-03) : introuvable OU hors périmètre => 404 neutre, indistinct.
            if (engagement is null || !mod.Visibility.CanSee(profile.Role, engagement.Confidentiality))
                return Results.StatusCode(StatusCodes.Status404NotFound);

            // B.3 : MissionId canonique si une mission est DÉJÀ provisionnée pour cet engagement ET lisible
            // (projection BC-02 cloisonnée, même source que le calendrier). Permet au front de proposer
            // « Ouvrir l'espace mission » au lieu de recréer une mission. Null sinon (le CTA de création reste).
            var missionId = missions.Workspace.ResolveReadableMissionId(profile, engagement.Id.Value);
            return Results.Ok(ToDetail(engagement, missionId));
        });

        // --- US-010 : calendrier des missions (fenêtre from/to). Client: calendarApi.ts:61 (/calendar). ---
        // Correctif d'alignement T-006 : le front appelait /api/v1/calendar (absent) alors que la lane BC-01
        // expose déjà le service TESTÉ CalendarQueryService. Ce endpoint N'AJOUTE AUCUNE logique métier — il
        // délègue à mod.Calendar.GetCalendar (filtrage de visibilité + validation de fenêtre côté service).
        v1.MapGet("/calendar", (string? from, string? to, string? type, string? confidentiality, HttpContext ctx, PlanningModule mod, EDataDoc.Modules.Mission.MissionModule missions, IAccessProfileStore profiles) =>
        {
            var profile = HostRequestsProfileResolver.Resolve(ctx, profiles);
            var now = DateTimeOffset.UtcNow;
            // Bornes par défaut alignées sur la fenêtre de liste : le front envoie toujours from/to ISO,
            // mais on reste fonctionnel si un paramètre manque (jamais une fenêtre hors bornes du service).
            if (!DateTimeOffset.TryParse(from, out var fromDate)) fromDate = now - ListLookback;
            if (!DateTimeOffset.TryParse(to, out var toDate)) toDate = now + ListLookahead;

            // US-010 (R-AUDIT-09) FilterBar : type d'engagement + niveau de confidentialité VALIDÉS côté serveur
            // (ensembles FERMÉS d'enum ; une valeur inconnue est IGNORÉE, jamais une requête arbitraire). Le
            // filtre est un raffinage POST-visibilité (R-ACC-06) : il ne peut jamais exposer un objet hors périmètre.
            EngagementType? typeFilter = Enum.TryParse<EngagementType>(type, ignoreCase: true, out var t) ? t : null;
            ConfidentialityLevel? confFilter = Enum.TryParse<ConfidentialityLevel>(confidentiality, ignoreCase: true, out var c) ? c : null;

            var result = mod.Calendar.GetCalendar(profile, fromDate, toDate, typeFilter, confFilter);
            if (!result.Success)
                return Problem(result.Failure, result.Field, result.Message);

            // Enrichissement BC-02 (projection cloisonnée) : MissionId canonique quand une mission est
            // provisionnée ET lisible (US-021) ; sinon null (la ligne route vers l'espace engagement — R2).
            return Results.Ok(result.Value!
                .Select(i => ToCalendarItem(i, missions.Workspace.ResolveReadableMissionId(profile, i.EngagementId)))
                .ToList());
        });

        // --- US-013 : recherche cloisonnée dans le calendrier. Client: calendarApi.ts:76 (/calendar/search). ---
        // Correctif d'alignement T-006 : délègue au service TESTÉ EngagementSearchService (cloisonnement
        // à la source, terme borné). Le seul paramètre est `term` (aucun « niveau d'accès » — R-ACC-02).
        v1.MapGet("/calendar/search", (string? term, HttpContext ctx, PlanningModule mod, EDataDoc.Modules.Mission.MissionModule missions, IAccessProfileStore profiles) =>
        {
            var profile = HostRequestsProfileResolver.Resolve(ctx, profiles);
            var result = mod.Search.Search(profile, term);
            if (!result.Success)
                return Problem(result.Failure, result.Field, result.Message);

            return Results.Ok(result.Value!
                .Select(i => ToCalendarItem(i, missions.Workspace.ResolveReadableMissionId(profile, i.EngagementId)))
                .ToList());
        });

        // --- US-011 : enregistrer une invitation (Support/Coordinator P05). ------------------------------
        v1.MapPost("/engagements", (RegisterEngagementBody body, HttpContext ctx, PlanningModule mod, IAccessProfileStore profiles) =>
        {
            var profile = HostRequestsProfileResolver.Resolve(ctx, profiles);
            var command = new RegisterEngagementCommand
            {
                Title = body.Title,
                Type = body.Type,
                Country = body.Country,
                Location = body.Location,
                Start = body.Start,
                End = body.End,
                // US-011 (R-AUDIT-08) : défaut FAIL-SAFE = le plus restrictif applicable si le client n'a rien
                // fourni (jamais de retombée silencieuse sur le moins restrictif). Aligné sur le défaut du domaine.
                Confidentiality = body.Confidentiality ?? ConfidentialityLevel.HighlyConfidential,
            };

            var result = mod.Registration.Register(profile, command);
            return result.Success
                ? Results.Ok(new { engagementId = result.Value!.Id.Value })
                : Problem(result.Failure, result.Field, result.Message);
        });

        // --- US-012 : tracer une décision d'engagement (Approve/Decline, décideur habilité P02). ---------
        v1.MapPost("/engagements/{id}/decision", (string id, DecisionBody body, HttpContext ctx, PlanningModule mod, IAccessProfileStore profiles) =>
        {
            var profile = HostRequestsProfileResolver.Resolve(ctx, profiles);
            var command = new RecordEngagementDecisionCommand
            {
                EngagementId = id,
                Action = body.Action,
                Rationale = body.Rationale,
            };

            var result = mod.Decisions.Decide(profile, command);
            return result.Success
                ? Results.Ok(new { status = result.Value!.Status.ToString() })
                : Problem(result.Failure, result.Field, result.Message);
        });

        // --- US-023 : ajouter une réunion à une mission (P03/P05). ---------------------------------------
        v1.MapPost("/engagements/{id}/meetings", (string id, MeetingBody body, HttpContext ctx, PlanningModule mod, IAccessProfileStore profiles) =>
        {
            var profile = HostRequestsProfileResolver.Resolve(ctx, profiles);
            var command = new AddMeetingCommand { EngagementId = id, Title = body.Title, Start = body.Start, End = body.End };
            var result = mod.Meetings.Add(profile, command);
            return result.Success
                ? Results.Ok(new { meetingId = result.Value!.Id.Value })
                : Problem(result.Failure, result.Field, result.Message);
        });

        // --- US-023 : modifier une réunion existante (P03/P05). -----------------------------------------
        v1.MapPut("/engagements/{id}/meetings/{meetingId}", (string id, string meetingId, MeetingBody body, HttpContext ctx, PlanningModule mod, IAccessProfileStore profiles) =>
        {
            var profile = HostRequestsProfileResolver.Resolve(ctx, profiles);
            var command = new UpdateMeetingCommand { EngagementId = id, MeetingId = meetingId, Title = body.Title, Start = body.Start, End = body.End };
            var result = mod.Meetings.Update(profile, command);
            return result.Success
                ? Results.Ok(new { meetingId = result.Value!.Id.Value })
                : Problem(result.Failure, result.Field, result.Message);
        });

        // --- US-023 : supprimer une réunion sans affecter les autres (P03/P05). -------------------------
        v1.MapDelete("/engagements/{id}/meetings/{meetingId}", (string id, string meetingId, HttpContext ctx, PlanningModule mod, IAccessProfileStore profiles) =>
        {
            var profile = HostRequestsProfileResolver.Resolve(ctx, profiles);
            var result = mod.Meetings.Remove(profile, id, meetingId);
            return result.Success ? Results.Ok(new { ok = true }) : Problem(result.Failure, result.Field, result.Message);
        });

        return app;
    }

    // Mappe l'item de calendrier TESTÉ (EngagementCalendarItem) sur la vue front. Enums -> chaîne explicite.
    // missionId = MissionId canonique (projection BC-02 cloisonnée) ou null (route vers l'engagement — R2).
    private static CalendarItemView ToCalendarItem(EngagementCalendarItem i, string? missionId) => new(
        i.EngagementId, i.Title, i.Type.ToString(), i.Start, i.End,
        i.DecisionStatus.ToString(), i.Confidentiality.ToString(), i.MeetingCount, missionId);

    private static EngagementDetailView ToDetail(Engagement e, string? missionId)
    {
        var d = e.Decision;
        var decision = d.IsPending
            ? new EngagementDecisionView("Pending", null, null, null)
            : new EngagementDecisionView(d.Status.ToString(), d.DecidedByProfileId, d.DecidedAtUtc, d.Rationale);

        var meetings = e.Meetings
            .Select(m => new MeetingView(m.Id.Value, m.Title, m.Slot.Start, m.Slot.End))
            .ToList();

        return new EngagementDetailView(
            e.Id.Value, e.Title, e.Type.ToString(), e.Country, e.Location,
            e.Dates.Start, e.Dates.End, e.Confidentiality.ToString(), decision, meetings, missionId);
    }

    /// <summary>
    /// Mappe la nature d'échec applicative BC-01 sur un statut HTTP. Forbidden/NotFound restent NEUTRES
    /// (aucun corps révélateur — non-divulgation R-ENG-03) ; Validation porte un message de champ.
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
