using Edatadoc.Access.Domain;

namespace Edatadoc.Access.Application;

/// <summary>
/// Matrice role × action à REFUS PAR DÉFAUT (SEC-REQ-05, R-ACC-06).
/// Toute paire (role, action) absente de la table est refusée. La matrice décrit la CAPACITÉ de base ;
/// le cloisonnement Department et la confidentialité C3 sont appliqués en plus par la garde
/// (<see cref="AccessGuard"/>).
/// </summary>
public sealed class AuthorizationMatrix
{
    private readonly IReadOnlyDictionary<Role, IReadOnlySet<AccessAction>> _allowed;

    public AuthorizationMatrix(IReadOnlyDictionary<Role, IReadOnlySet<AccessAction>> allowed)
        => _allowed = allowed ?? throw new ArgumentNullException(nameof(allowed));

    /// <summary>Refus par défaut : vrai seulement si (role, action) est explicitement autorisé.</summary>
    public bool IsPermitted(Role role, AccessAction action)
        => _allowed.TryGetValue(role, out var set) && set.Contains(action);

    /// <summary>Vue lisible de la matrice (onglet « Gestion des accès » — US-090, modèle consultable).</summary>
    public IReadOnlyDictionary<Role, IReadOnlySet<AccessAction>> Snapshot() => _allowed;

    /// <summary>
    /// Matrice par défaut du MVP, alignée sur les règles who-sees R-ACC-01..05.
    /// Le contenu C3 n'est JAMAIS accordé par la matrice seule : il exige une habilitation explicite (US-091).
    ///
    /// DEC-0072 : les actions d'ÉCRITURE des modules (planning, mission, demandes, documents) sont désormais
    /// déclarées ICI (point de vérité unique role × action) au lieu de politiques locales dispersées.
    /// La visibilité calendrier confidentiel (ViewCalendarConfidential) et la lecture mission sont accordées
    /// à {P01, P02, P03} conformément à la réconciliation DEC-0074. L'assemblage du document final
    /// (Assemble/Upload/MarkSourceOfTruth/SubmitForSignOff) est réservé à P03 (DEC-0075).
    /// </summary>
    public static AuthorizationMatrix Default()
    {
        static IReadOnlySet<AccessAction> Set(params AccessAction[] a) => new HashSet<AccessAction>(a);

        var table = new Dictionary<Role, IReadOnlySet<AccessAction>>
        {
            [Role.P01_SGL] = Set(
                AccessAction.ReadDocument, AccessAction.ReadInputRequest,
                AccessAction.ViewCalendarPublic, AccessAction.ViewCalendarConfidential, AccessAction.Search),

            [Role.P02_SGM] = Set(
                AccessAction.ReadDocument, AccessAction.ReadInputRequest, AccessAction.ReadDraft,
                AccessAction.ViewCalendarPublic, AccessAction.ViewCalendarConfidential, AccessAction.Search,
                // écriture BC-01 : décision d'engagement (US-012) + décision de participation (US-095)
                AccessAction.DecideEngagement, AccessAction.DecideParticipationRequest),

            [Role.P03_DSG] = Set(
                AccessAction.ReadDocument, AccessAction.ReadInputRequest, AccessAction.ReadDraft,
                AccessAction.ViewCalendarPublic, AccessAction.ViewCalendarConfidential, AccessAction.Search,
                // pivot DataDoc : orchestration mission + demandes + assemblage du document final
                AccessAction.ManageMeetings, AccessAction.ProvisionMission, AccessAction.TransitionMission,
                AccessAction.CreateInputRequest, AccessAction.CancelRequest, AccessAction.ReturnForRevision,
                AccessAction.ConsolidateContributions, AccessAction.AssembleFinalDocument,
                AccessAction.UploadFinalDocument, AccessAction.MarkSourceOfTruth, AccessAction.SubmitForSignOff),

            // P04 DEPT : contribue sur SES drafts, borné par la portée Department (R-ACC-03 / R-INP-06).
            [Role.P04_DEPT] = Set(
                AccessAction.ReadInputRequest, AccessAction.ReadDraft, AccessAction.ModifyDraft,
                AccessAction.ChangeDraftStatus, AccessAction.SubmitContribution,
                AccessAction.ViewCalendarPublic, AccessAction.Search,
                // US-095 : la Direction soumet une demande de participation du SG (Request Calendar)
                AccessAction.SubmitParticipationRequest),

            [Role.P05_Support] = Set(
                AccessAction.ReadInputRequest, AccessAction.ReadDraft, AccessAction.ReadDocument,
                AccessAction.ViewCalendarPublic, AccessAction.Search,
                // support opérationnel : saisie d'invitation, provisioning/logistique, gestion réunions,
                // pilotage des demandes DataDoc — mais PAS l'assemblage du document final (DEC-0075)
                // US-039 (porte de révision #1, ownership humain) : P05 ne DÉCIDE pas la révision
                // (valider/renvoyer) — il est en suivi/relance seulement. ReturnForRevision n'est plus
                // accordé à P05 ; il reste habilité au suivi via CreateInputRequest/CancelRequest.
                AccessAction.RegisterInvitation, AccessAction.ManageMeetings, AccessAction.ProvisionMission,
                AccessAction.AttachLogistics, AccessAction.CreateInputRequest, AccessAction.CancelRequest,
                // US-095 : P05 (Support/Coordinator délégué) décide une demande de participation
                AccessAction.DecideParticipationRequest),

            // P06 : habilitable au C3 via l'ACL (US-091). La capacité ReadDocument ne suffit pas pour C3.
            [Role.P06_MissionHRFinance] = Set(
                AccessAction.ReadDocument, AccessAction.ReadInputRequest,
                AccessAction.ViewCalendarPublic, AccessAction.Search,
                // logistique de mission (US-022)
                AccessAction.AttachLogistics,
                // US-095 : contributeur Direction habilité à soumettre une demande de participation
                AccessAction.SubmitParticipationRequest),

            // P07 Admin : administre les accès ; N'a PAS de droit de lecture C3 par défaut (moindre privilège).
            [Role.P07_Admin] = Set(
                AccessAction.AdministerAccess, AccessAction.ConfigureConfidentiality,
                AccessAction.PublishReport, AccessAction.UnpublishReport,
                AccessAction.ActivateSimulatedMode, AccessAction.ViewCalendarPublic, AccessAction.Search)
        };

        return new AuthorizationMatrix(table);
    }
}
