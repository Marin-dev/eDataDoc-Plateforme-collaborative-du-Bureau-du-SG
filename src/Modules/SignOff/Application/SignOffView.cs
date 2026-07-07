using EDataDoc.Modules.SignOff.Domain;

namespace EDataDoc.Modules.SignOff.Application;

/// <summary>
/// Projection lecture seule d'un <see cref="SignOff"/> pour l'UI (SignOffPanel). Expose l'état, la
/// progression « Étape k/n » (R-SGN-04) et l'historique **immuable** des décisions (R-SGN-02) — sans
/// contenu documentaire. Les libellés FR/EN sont calculés côté front (DEC-0021).
/// </summary>
public sealed record SignOffView
{
    public required string SignOffId { get; init; }
    public required string TargetId { get; init; }
    public required string TargetKind { get; init; }
    public required string Version { get; init; }
    public required string MissionId { get; init; }

    /// <summary>Code d'état EN (Requested/InReview/Approved/ChangesRequested/Rejected) — libellé calculé côté front.</summary>
    public required string StateCode { get; init; }

    public required int CurrentStep { get; init; }
    public required int Depth { get; init; }
    public required string ConfidentialityCode { get; init; }
    public required IReadOnlyList<ApprovalDecisionView> Decisions { get; init; }

    public static SignOffView From(SignOffProcess s) => new()
    {
        SignOffId = s.SignOffId,
        TargetId = s.Target.TargetId,
        TargetKind = s.Target.Kind.ToString(),
        Version = s.Target.Version,
        MissionId = s.Target.MissionId,
        StateCode = s.State.ToString(),
        CurrentStep = s.CurrentStepIndex,
        Depth = s.Depth,
        ConfidentialityCode = s.Confidentiality.ToString(),
        Decisions = s.Decisions.Select(ApprovalDecisionView.From).ToList(),
    };
}

/// <summary>Ligne d'historique de décision (lecture seule, append-only côté source).</summary>
public sealed record ApprovalDecisionView
{
    public required string ApproverId { get; init; }
    public required string ApproverRole { get; init; }
    public required int StepIndex { get; init; }
    public required string VerdictCode { get; init; }
    public required string TargetVersion { get; init; }
    public required DateTimeOffset DecidedAt { get; init; }
    public string? Comment { get; init; }

    public static ApprovalDecisionView From(ApprovalDecision d) => new()
    {
        ApproverId = d.ApproverId,
        ApproverRole = d.ApproverRole,
        StepIndex = d.StepIndex,
        VerdictCode = d.Verdict.ToString(),
        TargetVersion = d.TargetVersion,
        DecidedAt = d.DecidedAt,
        Comment = d.Comment,
    };
}
