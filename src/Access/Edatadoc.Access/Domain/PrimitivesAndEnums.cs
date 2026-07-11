namespace Edatadoc.Access.Domain;

/// <summary>
/// Rôles simulés du MVP (BC-08). Mapping domaine : domain-model.md §BC-08 (VO `Role`).
/// Au MVP l'authentification est simulée (US-001) mais l'autorisation reste RÉELLE : le rôle
/// n'est qu'une identité revendiquée, la garde serveur (US-003) est seule source de vérité.
/// </summary>
public enum Role
{
    /// <summary>P01 — Secrétaire Général (SGL) : consultation des briefings.</summary>
    P01_SGL,

    /// <summary>P02 — Bureau du SG (SGM) : vue large, contenus confidentiels.</summary>
    P02_SGM,

    /// <summary>P03 — Deputy SG (DSG).</summary>
    P03_DSG,

    /// <summary>P04 — Contributeur Department (DEPT) : cloisonné à sa (ses) Direction(s).</summary>
    P04_DEPT,

    /// <summary>P05 — Support / Coordinator.</summary>
    P05_Support,

    /// <summary>P06 — Mission / Protocol / HR / Finance : habilitable au contenu C3.</summary>
    P06_MissionHRFinance,

    /// <summary>P07 — Admin DataDoc : administration des accès (aucun accès C3 par défaut, R-ACC-06).</summary>
    P07_Admin
}

/// <summary>
/// Niveau de confidentialité (domain-model.md §BC-08 VO `ConfidentialityLevel`).
/// <see cref="HighlyConfidential"/> = C3 (RH / Finance / protocole), restreint dès le MVP (R-ACC-04, SEC-REQ-07).
/// L'ordinal permet des comparaisons « au moins aussi sensible que ».
/// </summary>
public enum ConfidentialityLevel
{
    /// <summary>C0 / C1 — Public ou Interne large.</summary>
    PublicInternal = 0,

    /// <summary>C2 — Confidentiel.</summary>
    Confidential = 1,

    /// <summary>C3 — Fortement confidentiel (RH / Finance / protocole).</summary>
    HighlyConfidential = 2
}

/// <summary>
/// Actions soumises à la garde d'accès (matrice role × action, refus par défaut — SEC-REQ-05).
/// Certaines actions sont « globales » (sans ressource cloisonnée) : voir <see cref="AccessActions.IsGlobal"/>.
/// </summary>
public enum AccessAction
{
    ViewCalendarPublic,
    ViewCalendarConfidential,
    ReadInputRequest,
    ReadDraft,
    ModifyDraft,
    ChangeDraftStatus,
    SubmitContribution,
    ReadDocument,
    Search,
    AdministerAccess,
    ConfigureConfidentiality,
    PublishReport,
    UnpublishReport,
    ActivateSimulatedMode,

    // ---- Actions d'ÉCRITURE promues depuis les modules vers le point de vérité unique (DEC-0072) ----
    // Ces capacités étaient auparavant portées par des politiques d'écriture locales (BC-01..04).
    // La matrice BC-08 en devient la source de vérité ; le cloisonnement Department / l'habilitation
    // « sur la mission » restent appliqués EN PLUS par la garde et les ACL de ressource.

    // BC-01 Planning (agenda / engagements / réunions)
    RegisterInvitation,   // US-011  -> P05
    DecideEngagement,     // US-012  -> P02
    ManageMeetings,       // US-023  -> P03, P05

    // BC-01 Planning — surface ENTRANTE Request Calendar (US-095 / ADR-036)
    SubmitParticipationRequest,  // US-095  -> P04, P06 (Direction soumet)
    DecideParticipationRequest,  // US-095  -> P02, P05 (Bureau du SG décide)

    // BC-02 Mission (workspace / cycle de vie / logistique)
    ProvisionMission,     // US-020  -> P03, P05
    TransitionMission,    // US-021  -> P03
    AttachLogistics,      // US-022  -> P06, P05

    // BC-03 Requests (demandes DataDoc)
    CreateInputRequest,   // US-030  -> P03, P05
    CancelRequest,        // US-035  -> P03, P05
    ReturnForRevision,    // US-034 / US-039 (porte de révision #1) -> P03 seul (P05 en suivi/relance, ownership humain)

    // BC-04 Documents (assemblage du document final — piloté par le pivot DataDoc)
    ConsolidateContributions, // US-040 -> P03
    AssembleFinalDocument,    // US-041 -> P03 (DEC-0075 : P03 seul pilote l'assemblage)
    UploadFinalDocument,      // US-042 -> P03
    MarkSourceOfTruth,        // US-043 -> P03
    SubmitForSignOff          // US-044 -> P03
}

/// <summary>Voie d'accès empruntée par une tentative — journalisée pour l'audit (US-038).</summary>
public enum AccessPath
{
    Direct,
    Search,
    Notification,
    Api
}

/// <summary>Métadonnées statiques sur les actions.</summary>
public static class AccessActions
{
    // Actions « globales » : elles ne portent pas sur une ressource cloisonnée par Department.
    private static readonly HashSet<AccessAction> Global = new()
    {
        AccessAction.AdministerAccess,
        AccessAction.ConfigureConfidentiality,
        AccessAction.ActivateSimulatedMode,
        AccessAction.ViewCalendarPublic,
        AccessAction.Search
    };

    /// <summary>Vrai si l'action ne cible pas une ressource cloisonnée (pas de <see cref="ResourceDescriptor"/> requis).</summary>
    public static bool IsGlobal(AccessAction action) => Global.Contains(action);
}

/// <summary>
/// Direction / Department (domain-model.md — cloisonnement R-ACC-03/04). Value Object immuable.
/// </summary>
public sealed record Department
{
    public string Code { get; }

    private Department(string code) => Code = code;

    public static Department Of(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new ArgumentException("Le code Department est requis (R-INP-06 : identifiant validé).", nameof(code));
        return new Department(code.Trim());
    }

    public override string ToString() => Code;
}
