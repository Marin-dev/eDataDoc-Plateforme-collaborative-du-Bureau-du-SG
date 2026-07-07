using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;
using EDataDoc.Modules.Planning.Domain;
using EDataDoc.Modules.Planning.Infrastructure;

namespace EDataDoc.Modules.Planning.Application;

/// <summary>
/// Service applicatif US-010 : consulter le calendrier des missions selon l'habilitation.
///
/// Le filtrage de visibilité (<see cref="CalendarVisibilityPolicy"/>) est appliqué À LA SOURCE, côté
/// serveur : un engagement hors périmètre n'est JAMAIS matérialisé dans la réponse (non-rendu, pas de
/// grisage — R-ENG-03 / SEC-REQ-08). Les paramètres de période sont validés (type + bornes). Les accès
/// au périmètre interne/confidentiel sont journalisés (qui, quand, périmètre).
/// </summary>
public sealed class CalendarQueryService
{
    /// <summary>Fenêtre maximale interrogeable (borne anti-abus sur les paramètres de période).</summary>
    public static readonly TimeSpan MaxWindow = TimeSpan.FromDays(370);

    private readonly IEngagementStore _store;
    private readonly CalendarVisibilityPolicy _visibility;
    private readonly IPlanningAuditSink _audit;
    private readonly IClock _clock;

    public CalendarQueryService(
        IEngagementStore store, CalendarVisibilityPolicy visibility, IPlanningAuditSink audit, IClock clock)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _visibility = visibility ?? throw new ArgumentNullException(nameof(visibility));
        _audit = audit ?? throw new ArgumentNullException(nameof(audit));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    public PlanningResult<IReadOnlyList<EngagementCalendarItem>> GetCalendar(
        AccessProfile actor, DateTimeOffset from, DateTimeOffset to,
        EngagementType? typeFilter = null, ConfidentialityLevel? confidentialityFilter = null)
    {
        ArgumentNullException.ThrowIfNull(actor);

        // 1. Validation des paramètres de période (type + bornes) — côté serveur.
        if (to < from)
            return PlanningResult<IReadOnlyList<EngagementCalendarItem>>.Invalid(
                "period", "La fin de période doit être postérieure au début.");
        if (to - from > MaxWindow)
            return PlanningResult<IReadOnlyList<EngagementCalendarItem>>.Invalid(
                "period", "La période demandée dépasse la fenêtre maximale autorisée.");

        // 2. Lecture (état Erreur si le service de lecture est indisponible).
        IReadOnlyList<Engagement> all;
        try { all = _store.All(); }
        catch (EngagementStoreUnavailableException)
        {
            return PlanningResult<IReadOnlyList<EngagementCalendarItem>>.Unavailable();
        }

        // 3. Filtrage : fenêtre temporelle + VISIBILITÉ serveur (public → staff ; interne → groupe restreint).
        //    US-010 (R-AUDIT-09) : FilterBar type d'engagement + niveau de confidentialité APPLIQUÉS APRÈS la
        //    visibilité — un filtre est un RAFFINAGE de ce que le profil peut déjà voir, jamais un
        //    contournement (R-ACC-06) : filtrer sur « Confidential » n'expose pas un objet hors périmètre.
        var visible = all
            .Where(e => e.Dates.OverlapsWindow(from, to))
            .Where(e => _visibility.CanSee(actor.Role, e.Confidentiality))
            .Where(e => typeFilter is null || e.Type == typeFilter)
            .Where(e => confidentialityFilter is null || e.Confidentiality == confidentialityFilter)
            .OrderBy(e => e.Dates.Start)
            .Select(Map)
            .ToList();

        // 4. Audit de l'accès au périmètre interne/confidentiel (une entrée, pas de bruit par item).
        if (_visibility.IsInRestrictedGroup(actor.Role) && visible.Any(i => i.Confidentiality >= ConfidentialityLevel.Confidential))
        {
            _audit.Record(new PlanningAuditEntry(
                _clock.UtcNow, actor.ProfileId, "ConfidentialCalendarAccessed", EngagementId: null, "Permitted",
                Detail: $"window={from:o}/{to:o}"));
        }

        return PlanningResult<IReadOnlyList<EngagementCalendarItem>>.Ok(visible);
    }

    internal static EngagementCalendarItem Map(Engagement e) => new(
        e.Id.Value, e.Title, e.Type, e.Dates.Start, e.Dates.End,
        e.Decision.Status, e.Confidentiality, e.Meetings.Count);
}
