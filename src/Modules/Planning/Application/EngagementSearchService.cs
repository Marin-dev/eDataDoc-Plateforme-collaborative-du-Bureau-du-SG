using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;
using EDataDoc.Modules.Planning.Domain;
using EDataDoc.Modules.Planning.Infrastructure;

namespace EDataDoc.Modules.Planning.Application;

/// <summary>
/// Service applicatif US-013 : recherche d'engagements dans le calendrier, cloisonnée côté serveur.
///
/// Non-divulgation stricte (SEC-REQ-10, AB-06) : le filtrage de visibilité est appliqué à la SOURCE ;
/// un engagement C2/C3 hors périmètre n'apparaît NI dans les résultats, NI via un compteur, NI via une
/// suggestion. L'état « aucun résultat » est IDENTIQUE à une absence réelle (même liste vide, aucun
/// indice). La décision d'accès dépend de l'<see cref="AccessProfile"/> serveur, jamais d'un paramètre
/// client (R-ACC-02) : la commande de recherche ne porte AUCUN champ « niveau d'accès ».
///
/// AUDIT (US-013 / SEC-REQ-10) : la recherche est un VECTEUR d'accès au périmètre confidentiel — elle est
/// donc journalisée sur le même modèle que <see cref="CalendarQueryService"/> :
/// <list type="bullet">
///   <item>ACCÈS confidentiel : un profil habilité qui obtient des résultats ≥ C2 → trace « Permitted » ;</item>
///   <item>TENTATIVE hors périmètre : un terme qui a matché ≥1 engagement confidentiel NON visible du profil
///     (reconnaissance potentielle) → trace « Denied ». Aucun indice n'est renvoyé au client (résultats
///     inchangés) ; la trace reste côté serveur, sans terme brut (R-NOT-01 : longueur seule).</item>
/// </list>
/// </summary>
public sealed class EngagementSearchService
{
    public const int MaxTermLength = 120;

    private readonly IEngagementStore _store;
    private readonly CalendarVisibilityPolicy _visibility;
    private readonly IPlanningAuditSink _audit;
    private readonly IClock _clock;

    public EngagementSearchService(
        IEngagementStore store, CalendarVisibilityPolicy visibility, IPlanningAuditSink audit, IClock clock)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _visibility = visibility ?? throw new ArgumentNullException(nameof(visibility));
        _audit = audit ?? throw new ArgumentNullException(nameof(audit));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    /// <summary>
    /// Recherche par terme (titre). Le terme est borné (anti-abus) ; aucune interpolation de requête
    /// (comparaison en mémoire, pas d'injection possible dans un filtre). Retourne UNIQUEMENT les
    /// engagements visibles par <paramref name="actor"/> ; journalise l'accès/la tentative confidentiels.
    /// </summary>
    public PlanningResult<IReadOnlyList<EngagementCalendarItem>> Search(AccessProfile actor, string? term)
    {
        ArgumentNullException.ThrowIfNull(actor);

        var trimmed = (term ?? string.Empty).Trim();
        if (trimmed.Length == 0)
            return PlanningResult<IReadOnlyList<EngagementCalendarItem>>.Ok(Array.Empty<EngagementCalendarItem>());
        if (trimmed.Length > MaxTermLength)
            return PlanningResult<IReadOnlyList<EngagementCalendarItem>>.Invalid("term", "Terme de recherche trop long.");

        IReadOnlyList<Engagement> all;
        try { all = _store.All(); }
        catch (EngagementStoreUnavailableException)
        {
            return PlanningResult<IReadOnlyList<EngagementCalendarItem>>.Unavailable();
        }

        // Ensemble des engagements dont le titre matche le terme (AVANT filtrage de visibilité).
        var termMatches = all
            .Where(e => e.Title.Contains(trimmed, StringComparison.OrdinalIgnoreCase))
            .ToList();

        // Filtrage visibilité : on ne « voit » jamais un item hors périmètre (non-divulgation).
        var results = termMatches
            .Where(e => _visibility.CanSee(actor.Role, e.Confidentiality))
            .OrderBy(e => e.Dates.Start)
            .Select(CalendarQueryService.Map)
            .ToList();

        AuditSearch(actor, trimmed.Length, termMatches, results);

        return PlanningResult<IReadOnlyList<EngagementCalendarItem>>.Ok(results);
    }

    /// <summary>Journalise le vecteur recherche (modèle CalendarQueryService). Sans terme brut (R-NOT-01).</summary>
    private void AuditSearch(
        AccessProfile actor, int termLength, IReadOnlyList<Engagement> termMatches,
        IReadOnlyList<EngagementCalendarItem> visibleResults)
    {
        // ACCÈS confidentiel : profil habilité obtenant des résultats ≥ C2 (une entrée, pas de bruit par item).
        if (_visibility.IsInRestrictedGroup(actor.Role)
            && visibleResults.Any(i => i.Confidentiality >= ConfidentialityLevel.Confidential))
        {
            _audit.Record(new PlanningAuditEntry(
                _clock.UtcNow, actor.ProfileId, "ConfidentialSearchAccessed", EngagementId: null, "Permitted",
                Detail: $"termLen={termLength}"));
        }

        // TENTATIVE hors périmètre : le terme a matché ≥1 engagement confidentiel NON visible du profil.
        if (termMatches.Any(e => !_visibility.CanSee(actor.Role, e.Confidentiality)))
        {
            _audit.Record(new PlanningAuditEntry(
                _clock.UtcNow, actor.ProfileId, "ConfidentialSearchAttemptDenied", EngagementId: null, "Denied",
                Detail: $"SecurityEvent:OutOfScopeSearch;termLen={termLength}"));
        }
    }
}
