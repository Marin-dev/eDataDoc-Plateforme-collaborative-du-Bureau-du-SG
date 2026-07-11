namespace EDataDoc.Modules.SignOff.Domain;

/// <summary>
/// Événement de domaine émis par l'aggregate <see cref="SignOff"/> (domain-model.md §BC-05,
/// catalogue d'événements). Consommé par les gestionnaires applicatifs qui, à l'intégration
/// transverse, alimentent la trace d'audit (BC-10), les notifications (BC-09) et la répercussion
/// vers la mission (BC-02) — via des PORTS, sans réécrire ces contrats.
/// </summary>
public interface ISignOffDomainEvent
{
    /// <summary>Cible exacte et versionnée concernée.</summary>
    SignOffTarget Target { get; }
}

/// <summary>Approbation demandée sur une version figée (état Requested → InReview). Consommateurs : BC-09, BC-10.</summary>
public sealed record ApprovalRequested(SignOffTarget Target, string RequestedByProfileId) : ISignOffDomainEvent;

/// <summary>Décision d'approbation accordée sur l'étape courante. Consommateurs : BC-09, BC-10.</summary>
public sealed record ApprovalGranted(SignOffTarget Target, ApprovalDecision Decision) : ISignOffDomainEvent;

/// <summary>
/// Toutes les étapes approuvées : le package/document est prêt à être transmis au SG (R-SGN-01).
/// Émis uniquement à l'approbation de la **dernière** étape. Consommateurs : BC-02 (déblocage
/// transmission), BC-09, BC-10.
/// </summary>
public sealed record PackageReadyForTransmission(SignOffTarget Target, ApprovalDecision FinalDecision) : ISignOffDomainEvent;

/// <summary>
/// Changements demandés : retour de la mission en InPreparation (R-SGN-03, R-MIS-02).
/// Consommateurs : BC-02 (retour InPreparation), BC-09 (notifie le demandeur avec motif), BC-10.
/// </summary>
public sealed record ChangesRequested(SignOffTarget Target, ApprovalDecision Decision) : ISignOffDomainEvent;

/// <summary>Approbation rejetée. Consommateurs : BC-09, BC-10.</summary>
public sealed record ApprovalRejected(SignOffTarget Target, ApprovalDecision Decision) : ISignOffDomainEvent;
