namespace EDataDoc.Modules.SignOff.Domain;

/// <summary>
/// Décision d'approbation — Value Object **immuable** (domain-model.md §BC-05, R-SGN-02).
///
/// Enregistre de façon non répudiable : **qui** (<see cref="ApproverId"/> / <see cref="ApproverRole"/>),
/// **quand** (<see cref="DecidedAt"/>, horodatage **serveur**), **quelle version exacte**
/// (<see cref="TargetVersion"/>), le **verdict** et le **motif** éventuel. Cette valeur ne porte
/// aucune méthode de mutation : une fois créée, elle ne change jamais (append-only côté aggregate
/// et côté journal BC-10, R-AUD-01 / SEC-REQ-15).
///
/// Garde-fous de non-répudiation :
/// <list type="bullet">
///   <item>SEC-REQ-17 / AB-09 : <see cref="DecidedAt"/> provient de l'horloge serveur, jamais du client.</item>
///   <item>R-SGN-02 : <see cref="TargetVersion"/> est la version figée exacte décidée — une décision
///     ne vaut jamais pour une autre version (support de R-SGN-03).</item>
///   <item>Motif **obligatoire** pour <see cref="ApprovalVerdict.RequestChanges"/> et
///     <see cref="ApprovalVerdict.Reject"/> (handoff UI : renvoi/rejet sans motif interdit).</item>
/// </list>
/// </summary>
public sealed record ApprovalDecision
{
    /// <summary>Longueur maximale du motif — garde-fou anti-fuite (métadonnées, pas de contenu documentaire).</summary>
    public const int MaxCommentLength = 2000;

    /// <summary>Identité serveur de l'approbateur (ProfileId), non vide.</summary>
    public string ApproverId { get; }

    /// <summary>Rôle de l'approbateur au moment de la décision (traçabilité qui-a-fait-quoi).</summary>
    public string ApproverRole { get; }

    /// <summary>Étape (1-based) sur laquelle porte la décision.</summary>
    public int StepIndex { get; }

    /// <summary>Verdict rendu.</summary>
    public ApprovalVerdict Verdict { get; }

    /// <summary>Version figée exacte concernée (R-SGN-02).</summary>
    public string TargetVersion { get; }

    /// <summary>Horodatage **serveur** de la décision (SEC-REQ-17).</summary>
    public DateTimeOffset DecidedAt { get; }

    /// <summary>Motif ; obligatoire pour requestChanges/reject, sinon optionnel.</summary>
    public string? Comment { get; }

    private ApprovalDecision(
        string approverId,
        string approverRole,
        int stepIndex,
        ApprovalVerdict verdict,
        string targetVersion,
        DateTimeOffset decidedAt,
        string? comment)
    {
        ApproverId = approverId;
        ApproverRole = approverRole;
        StepIndex = stepIndex;
        Verdict = verdict;
        TargetVersion = targetVersion;
        DecidedAt = decidedAt;
        Comment = comment;
    }

    /// <summary>
    /// Crée une décision immuable. <paramref name="decidedAt"/> DOIT provenir de l'horloge serveur
    /// (le service applicatif l'impose ; aucune valeur client n'est acceptée — AB-09).
    /// </summary>
    public static ApprovalDecision Create(
        string approverId,
        string approverRole,
        int stepIndex,
        ApprovalVerdict verdict,
        string targetVersion,
        DateTimeOffset decidedAt,
        string? comment)
    {
        if (string.IsNullOrWhiteSpace(approverId))
            throw new SignOffValidationException("L'identité de l'approbateur (serveur) est obligatoire.");
        if (string.IsNullOrWhiteSpace(approverRole))
            throw new SignOffValidationException("Le rôle de l'approbateur est obligatoire.");
        if (stepIndex < 1)
            throw new SignOffValidationException("L'étape de la décision est 1-based (>= 1).");
        if (string.IsNullOrWhiteSpace(targetVersion))
            throw new SignOffValidationException("La version cible de la décision est obligatoire (R-SGN-02).");

        var trimmed = comment?.Trim();
        var requiresComment = verdict is ApprovalVerdict.RequestChanges or ApprovalVerdict.Reject;
        if (requiresComment && string.IsNullOrWhiteSpace(trimmed))
            throw new SignOffValidationException("Un motif est obligatoire pour une demande de changements ou un rejet.");
        if (trimmed is { Length: > MaxCommentLength })
            throw new SignOffValidationException($"Le motif dépasse {MaxCommentLength} caractères.");

        return new ApprovalDecision(
            approverId.Trim(), approverRole.Trim(), stepIndex, verdict, targetVersion.Trim(), decidedAt,
            string.IsNullOrWhiteSpace(trimmed) ? null : trimmed);
    }
}
