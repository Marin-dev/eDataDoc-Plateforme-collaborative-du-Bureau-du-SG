using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;
using EDataDoc.Modules.Knowledge.Domain;
using EDataDoc.Modules.Knowledge.Infrastructure;

namespace EDataDoc.Modules.Knowledge.Application;

/// <summary>Commande de réutilisation d'un contenu du Knowledge Centre dans une nouvelle mission (US-082).</summary>
public sealed record ReuseContentCommand
{
    public required string EntryId { get; init; }
    public required string TargetMissionId { get; init; }
}

/// <summary>
/// Service applicatif US-082 : réutiliser un contenu antérieur (Mission Report publié, référence, template)
/// depuis le Knowledge Centre dans une nouvelle mission [INTÉGRATION inter-BC : BC-02].
///
/// Chaîne de gardes (toutes CÔTÉ SERVEUR) :
///   1. Autorisation rôle P03 (<see cref="KnowledgeCommandPolicy.CanReuse"/>) ; sinon 403 journalisé.
///   2. Le contenu source doit être VISIBLE pour l'Access Profile courant (cloisonnement R-SRC-02 + report
///      Published R-REP-02) ; sinon refus + journalisation, compteur NON incrémenté (abuse case).
///   3. La mission cible doit exister et être éditable par le profil (port BC-02).
///
/// Effet (traçabilité) : la référence de la <c>KnowledgeCentreEntry</c> source est attachée à la
/// <c>MissionWorkspace</c> cible via le port <see cref="IReuseTargetGateway"/> (BC-02 reste propriétaire de
/// l'agrégat). Le compteur de réutilisation (KPI K8) n'est incrémenté QUE lorsqu'une réutilisation autorisée
/// aboutit. En cas d'indisponibilité, aucune réutilisation partielle n'est enregistrée.
/// </summary>
public sealed class ContentReuseService
{
    private readonly IKnowledgeCentreCatalog _catalog;
    private readonly KnowledgeCentreReader _reader;
    private readonly IReuseTargetGateway _reuse;
    private readonly IKnowledgeAuditSink _audit;
    private readonly IClock _clock;

    public ContentReuseService(
        IKnowledgeCentreCatalog catalog, KnowledgeCentreReader reader, IReuseTargetGateway reuse,
        IKnowledgeAuditSink audit, IClock clock)
    {
        _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
        _reader = reader ?? throw new ArgumentNullException(nameof(reader));
        _reuse = reuse ?? throw new ArgumentNullException(nameof(reuse));
        _audit = audit ?? throw new ArgumentNullException(nameof(audit));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    public KnowledgeResult<ReuseConfirmation> Reuse(AccessProfile actor, ReuseContentCommand command)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentNullException.ThrowIfNull(command);

        EntryId entryId;
        MissionRef target;
        try
        {
            entryId = EntryId.Of(command.EntryId);
            target = MissionRef.Of(command.TargetMissionId);
        }
        catch (KnowledgeValidationException ex) { return KnowledgeResult<ReuseConfirmation>.Invalid(ex.Field, ex.Message); }

        // 1. Autorisation rôle.
        if (!KnowledgeCommandPolicy.CanReuse(actor.Role))
        {
            Deny(actor, entryId.Value, "ContentReuseAttempt", "SecurityEvent:UnauthorizedReuse");
            return KnowledgeResult<ReuseConfirmation>.Forbidden();
        }

        // Résolution de l'entrée source.
        bool found;
        KnowledgeCentreEntry entry;
        try { found = _catalog.TryGet(entryId, out entry); }
        catch (KnowledgeStoreUnavailableException) { return KnowledgeResult<ReuseConfirmation>.Unavailable(); }

        // 2. Le contenu source doit être visible (cloisonnement + report Published). Refus NEUTRE, compteur inchangé.
        if (!found || !_reader.IsVisible(actor, entry))
        {
            Deny(actor, entryId.Value, "ContentReuseAttempt", "SecurityEvent:ReuseAccessDenied");
            return KnowledgeResult<ReuseConfirmation>.Forbidden();
        }

        // 3. La mission cible doit être éditable par le profil (port BC-02).
        bool editable;
        try { editable = _reuse.IsEditableTarget(actor, target); }
        catch (KnowledgeStoreUnavailableException) { return KnowledgeResult<ReuseConfirmation>.Unavailable(); }
        if (!editable)
        {
            Deny(actor, entryId.Value, "ContentReuseAttempt", "SecurityEvent:TargetNotEditable");
            return KnowledgeResult<ReuseConfirmation>.Forbidden();
        }

        // Rattachement à la mission cible (BC-02) AVANT tout compteur : si indisponible, aucune réutilisation partielle.
        bool attached;
        try { attached = _reuse.AttachReusedContent(target, entryId); }
        catch (KnowledgeStoreUnavailableException) { return KnowledgeResult<ReuseConfirmation>.Unavailable(); }
        if (!attached)
            return KnowledgeResult<ReuseConfirmation>.Unavailable();

        // Incrément du compteur de réutilisation (KPI K8) — uniquement sur réutilisation aboutie.
        entry.RegisterReuse();
        try { _catalog.Save(entry); }
        catch (KnowledgeStoreUnavailableException) { return KnowledgeResult<ReuseConfirmation>.Unavailable(); }

        _audit.Record(new KnowledgeAuditEntry(
            _clock.UtcNow, actor.ProfileId, "ContentReused", entry.Id.Value, "Recorded",
            $"target={target.Value};category={entry.Category}"));

        return KnowledgeResult<ReuseConfirmation>.Ok(new ReuseConfirmation(entry.Id.Value, target.Value, entry.ReuseCount));
    }

    /// <summary>
    /// Missions ÉDITABLES par le profil courant (F5 / US-082) — alimente le SÉLECTEUR de mission cible côté UI
    /// (remplace la saisie d'ID libre). Refus par défaut : un rôle non habilité au réemploi (≠ P03) obtient une
    /// liste VIDE (aucune fuite d'existence, aucun 403 à gérer côté écran — le sélecteur est simplement vide).
    /// La liste provient du MÊME port que <see cref="IReuseTargetGateway.IsEditableTarget"/> : toute option
    /// proposée est donc réellement acceptée par la réutilisation (pas de cul-de-sac). Peut être vide (état Vide).
    /// </summary>
    public KnowledgeResult<IReadOnlyList<EditableMissionTarget>> ListEditableTargets(AccessProfile actor)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (!KnowledgeCommandPolicy.CanReuse(actor.Role))
            return KnowledgeResult<IReadOnlyList<EditableMissionTarget>>.Ok(Array.Empty<EditableMissionTarget>());

        IReadOnlyList<EditableMissionTarget> targets;
        try { targets = _reuse.ListEditableTargets(actor); }
        catch (KnowledgeStoreUnavailableException) { return KnowledgeResult<IReadOnlyList<EditableMissionTarget>>.Unavailable(); }

        return KnowledgeResult<IReadOnlyList<EditableMissionTarget>>.Ok(targets);
    }

    private void Deny(AccessProfile actor, string? target, string evt, string detail) =>
        _audit.Record(new KnowledgeAuditEntry(_clock.UtcNow, actor.ProfileId, evt, target, "Denied", detail));
}
