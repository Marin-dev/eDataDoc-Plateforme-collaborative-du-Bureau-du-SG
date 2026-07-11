namespace EDataDoc.Modules.SignOff.Domain;

/// <summary>
/// État courant du Sign-off (machine à états, domain-model.md §BC-05).
///
/// <code>
/// Requested --startReview--> InReview
/// InReview  --approve-------> Approved          (dernière étape ; émet PackageReadyForTransmission)
/// InReview  --requestChanges-> ChangesRequested (retour BC-02 InPreparation, R-SGN-03)
/// InReview  --reject---------> Rejected
/// Approved  : terminal, lié à la version figée (R-FIN-04)
/// </code>
///
/// Libellé FR affiché / code EN canonique : mapping bilingue calculé côté front
/// (<c>signoffLabels.ts</c>, DEC-0021) — jamais recomposé ici.
/// </summary>
public enum SignOffState
{
    /// <summary>Approbation demandée, revue pas encore ouverte (Requested).</summary>
    Requested,

    /// <summary>En revue à l'étape courante (InReview).</summary>
    InReview,

    /// <summary>Approuvé — terminal, lié à la version figée (Approved).</summary>
    Approved,

    /// <summary>Renvoyé pour correction — terminal pour cette version, retour BC-02 InPreparation (ChangesRequested).</summary>
    ChangesRequested,

    /// <summary>Rejeté — terminal pour cette version (Rejected).</summary>
    Rejected
}

/// <summary>Verdict d'une décision d'approbation (US-051).</summary>
public enum ApprovalVerdict
{
    /// <summary>Approuve l'étape courante (approve).</summary>
    Approve,

    /// <summary>Demande des changements — motif obligatoire (requestChanges).</summary>
    RequestChanges,

    /// <summary>Rejette — motif obligatoire (reject).</summary>
    Reject
}
