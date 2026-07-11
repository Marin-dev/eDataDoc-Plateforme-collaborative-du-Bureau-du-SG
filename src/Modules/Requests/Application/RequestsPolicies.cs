using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;

namespace EDataDoc.Modules.Requests.Application;

/// <summary>
/// Politique d'autorisation des COMMANDES BC-03 (écritures). Refus par défaut, décision SERVEUR
/// (l'auth simulée US-001 ne fournit qu'un rôle revendiqué). Le cloisonnement Department (R-INP-06)
/// est appliqué EN PLUS par <see cref="RequestsCloisonnement"/>.
///
/// INTÉGRATION (BC-08) — DEC-0072 : les commandes DataDoc PROMUES dans l'ensemble fermé
/// <c>AccessAction</c> — <c>CreateInputRequest</c> (US-030), <c>CancelRequest</c> (US-035),
/// <c>ReturnForRevision</c> (US-034) — DÉLÈGUENT désormais leur capacité role × action à la
/// <see cref="AuthorizationMatrix"/> (point de vérité unique), supprimant la dérive avec la matrice
/// partagée. Les prédicats restés LOCAUX (suivi/tableau de bord, contribution P04, « no inputs »,
/// Request Centre) n'ont volontairement PAS d'action dédiée dans le catalogue fermé BC-08 : les
/// promouvoir étendrait le contrat fermé et relève d'une décision @architecte-technique — non requis ici.
///
/// Groupe « DataDoc » au MVP = {P03 DSG/Advisor, P05 Support/Coordinator} (US-030 : « rôle DataDoc
/// (P03/P05) »). L'autorisation « sur la mission » précise (binding profil ↔ mission) relève d'une
/// ACL mission (BC-02) non disponible au MVP simulé → décision remontée.
/// </summary>
public static class RequestsCommandPolicy
{
    private static readonly AuthorizationMatrix Matrix = AuthorizationMatrix.Default();

    /// <summary>Rôles « côté DataDoc » habilités au suivi (US-036/002) — prédicat local (pas d'action dédiée BC-08).</summary>
    public static bool IsDataDoc(Role role) => role is Role.P03_DSG or Role.P05_Support;

    /// <summary>US-030 : seul un rôle DataDoc (P03/P05) crée une InputRequest.</summary>
    public static bool CanCreateRequest(Role role) => Matrix.IsPermitted(role, AccessAction.CreateInputRequest);

    /// <summary>US-035 : seul un rôle DataDoc annule une demande / un Draft.</summary>
    public static bool CanCancelRequest(Role role) => Matrix.IsPermitted(role, AccessAction.CancelRequest);

    /// <summary>
    /// US-034 / US-039 : seul le DataDoc décideur (P03) renvoie une contribution pour révision. La PORTE DE
    /// RÉVISION #1 (US-039) est réservée à P03 : P05 (Support/Coordinator) est en SUIVI/RELANCE seulement et
    /// ne décide pas (ownership validé par l'humain — abuse case US-039). Aligné sur la matrice BC-08, qui
    /// n'accorde plus <see cref="AccessAction.ReturnForRevision"/> qu'à P03.
    /// </summary>
    public static bool CanReturnForRevision(Role role) => Matrix.IsPermitted(role, AccessAction.ReturnForRevision);

    /// <summary>
    /// US-039 (porte de révision #1) : seul le DataDoc décideur (P03) VALIDE une contribution reçue. Prédicat
    /// LOCAL (pas d'action dédiée dans le catalogue fermé BC-08 — le promouvoir relève de @architecte-technique,
    /// ADR-033). P04 (contributeur) et P05 (support) NE peuvent PAS valider (refus serveur + journalisation).
    /// </summary>
    public static bool CanValidateContribution(Role role) => role == Role.P03_DSG;

    /// <summary>
    /// US-039 : seul le DataDoc décideur (P03) consulte la file des contributions EN ATTENTE DE RÉVISION d'une
    /// mission (aperçu + lien + décision). P05 relit l'état via le suivi (US-036) mais ne décide pas.
    /// </summary>
    public static bool CanReviewContributions(Role role) => role == Role.P03_DSG;

    /// <summary>US-036 / US-002 : le suivi et le tableau de bord DataDoc sont réservés aux rôles DataDoc.</summary>
    public static bool CanTrackRequests(Role role) => IsDataDoc(role);

    /// <summary>US-032 : seul un contributeur Department (P04) complète et soumet une contribution.</summary>
    public static bool CanContribute(Role role) => role == Role.P04_DEPT;

    /// <summary>US-033 : seul un contributeur Department (P04) déclare « No Inputs Intended ».</summary>
    public static bool CanDeclareNoInputs(Role role) => role == Role.P04_DEPT;

    /// <summary>US-031 : un contributeur Department (P04) consulte son Request Centre.</summary>
    public static bool CanReadRequestCentre(Role role) => role == Role.P04_DEPT;

    /// <summary>
    /// ADR-039 : rôles habilités à CONSULTER l'APERÇU / le CONTENU d'une contribution (texte intégral +
    /// octets des pièces jointes). Le DataDoc pivot (P03, qui relit avant assemblage) et le contributeur
    /// Direction (P04, qui relit sa propre soumission) ; le cloisonnement Department reste appliqué EN PLUS
    /// (P04 ne voit que sa Direction — <see cref="RequestsCloisonnement"/>). P05 (support) reste en
    /// suivi/relance seulement (métadonnées, US-036) : pas de lecture du contenu C2/C3.
    /// </summary>
    public static bool CanPreviewContribution(Role role) => role is Role.P03_DSG or Role.P04_DEPT;
}

/// <summary>
/// Cloisonnement Department (R-ACC-03 / R-INP-06). SOURCE DE VÉRITÉ côté serveur de « une Department
/// ne voit et n'agit que sur SES drafts/demandes ». S'appuie sur le contrat BC-08 (<c>PermissionScope</c>)
/// SANS le modifier : un profil n'agit sur un Draft que si sa portée couvre la Department destinataire.
/// Aucun paramètre client n'influe sur cette décision.
/// </summary>
public static class RequestsCloisonnement
{
    /// <summary>Le profil est-il rattaché à cette Department (sa portée la couvre-t-elle) ?</summary>
    public static bool CoversDepartment(AccessProfile profile, Department department)
    {
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(department);
        return profile.Scope.Covers(department);
    }
}
