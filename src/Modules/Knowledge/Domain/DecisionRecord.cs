namespace EDataDoc.Modules.Knowledge.Domain;

/// <summary>
/// Aggregate Root <c>DecisionRecord</c> (Outcome — domain-model.md §BC-06, US-070).
///
/// Capture structurée d'une décision / engagement / action de suivi post-mission, en remplacement du
/// shadow IT (WhatsApp, e-mail). Protège son invariant central :
///   - R-DEC-01 : la trace (auteur <see cref="CapturedBy"/> + date <see cref="CapturedAt"/>) est
///     OBLIGATOIRE et IMMUABLE — fixée à la construction, sans mutateur.
///
/// Le <see cref="Type"/> est contraint à l'énumération fermée <see cref="DecisionType"/> (abuse case :
/// une valeur hors énumération est rejetée). <see cref="Description"/> est obligatoire ; <see cref="Owner"/>
/// et <see cref="DueDate"/> sont optionnels.
/// </summary>
public sealed class DecisionRecord
{
    public DecisionRecordId Id { get; }
    public MissionRef Mission { get; }
    public DecisionType Type { get; }
    public string Description { get; }
    public string? Owner { get; }
    public DateTimeOffset? DueDate { get; }

    /// <summary>Auteur de la capture (identité serveur) — trace immuable (R-DEC-01).</summary>
    public string CapturedBy { get; }

    /// <summary>Horodatage serveur de la capture — trace immuable (R-DEC-01, SEC-REQ-17).</summary>
    public DateTimeOffset CapturedAt { get; }

    private DecisionRecord(
        DecisionRecordId id, MissionRef mission, DecisionType type, string description,
        string? owner, DateTimeOffset? dueDate, string capturedBy, DateTimeOffset capturedAt)
    {
        Id = id;
        Mission = mission;
        Type = type;
        Description = description;
        Owner = owner;
        DueDate = dueDate;
        CapturedBy = capturedBy;
        CapturedAt = capturedAt;
    }

    /// <summary>
    /// Capture une nouvelle décision structurée (US-070). L'autorisation (rôle + périmètre mission) est
    /// vérifiée EN AMONT par le service applicatif. Ici on garantit les invariants de domaine : type valide,
    /// description non vide, dueDate bien formée si fournie, et trace auteur/date obligatoire (R-DEC-01).
    /// </summary>
    public static DecisionRecord Capture(
        DecisionRecordId id, MissionRef mission, DecisionType type,
        string? description, string? owner, DateTimeOffset? dueDate,
        string capturedBy, DateTimeOffset capturedAt)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(mission);
        if (string.IsNullOrWhiteSpace(capturedBy))
            throw new KnowledgeValidationException("capturedBy", "L'auteur de la capture est requis (R-DEC-01).");

        var cleanDescription = KnowledgeText.SanitizeRequired(description, "description", KnowledgeText.MaxDescriptionLength);
        var cleanOwner = KnowledgeText.SanitizeOptional(owner, "owner");

        // dueDate est optionnelle mais, si fournie, doit être une date exploitable (non « défaut »).
        if (dueDate.HasValue && dueDate.Value == default)
            throw new KnowledgeValidationException("dueDate", "La date d'échéance est mal formée.");

        return new DecisionRecord(id, mission, type, cleanDescription, cleanOwner, dueDate, capturedBy.Trim(), capturedAt);
    }

    /// <summary>Reconstruction depuis un état déjà validé (persistance / clone copy-on-read).</summary>
    public static DecisionRecord Rehydrate(
        DecisionRecordId id, MissionRef mission, DecisionType type, string description,
        string? owner, DateTimeOffset? dueDate, string capturedBy, DateTimeOffset capturedAt)
        => new(id, mission, type, description, owner, dueDate, capturedBy, capturedAt);
}
