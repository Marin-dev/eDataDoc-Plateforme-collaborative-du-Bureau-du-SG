using Edatadoc.Access.Application;
using Edatadoc.Access.Domain;

namespace EDataDoc.Modules.Knowledge.Application;

/// <summary>
/// Politique d'autorisation des COMMANDES BC-06 (écritures : capturer une décision, enrichir le report,
/// publier/dépublier, archiver, réutiliser). Refus par défaut, décision SERVEUR (l'auth simulée US-001 ne
/// fournit qu'un rôle revendiqué).
///
/// INTÉGRATION (BC-08) : les actions <c>PublishReport</c> / <c>UnpublishReport</c> figurent dans l'ensemble
/// fermé <c>AccessAction</c> possédé par BC-08 ; <c>CanPublishOrUnpublish</c> DÉLÈGUE donc à la
/// <see cref="AuthorizationMatrix"/> (point de vérité unique) au lieu de dupliquer le rôle en dur. Les autres
/// commandes BC-06 (capture de décision, enrichissement, archivage, réutilisation) n'ont volontairement PAS
/// d'action dédiée dans le catalogue fermé : les promouvoir étendrait le contrat BC-08 (décision
/// @architecte-technique) — non requis ici. L'autorisation fine par ressource (périmètre mission,
/// cloisonnement) reste déléguée aux ports <see cref="IMissionAccessPolicy"/> / <see cref="IKnowledgeAccessPolicy"/>.
/// </summary>
public static class KnowledgeCommandPolicy
{
    private static readonly AuthorizationMatrix Matrix = AuthorizationMatrix.Default();

    /// <summary>US-070 : P03 (DSG/Advisor) et P05 (Support) capturent des décisions.</summary>
    public static bool CanCaptureDecision(Role role) => role is Role.P03_DSG or Role.P05_Support;

    /// <summary>US-071 : seul P03 (DSG/Advisor) enrichit le Mission Report.</summary>
    public static bool CanEnrichReport(Role role) => role == Role.P03_DSG;

    /// <summary>US-072 : seuls les admins DataDoc (P07) publient/dépublient (R-REP-03, SEC-REQ-09).</summary>
    public static bool CanPublishOrUnpublish(Role role) =>
        Matrix.IsPermitted(role, AccessAction.PublishReport) && Matrix.IsPermitted(role, AccessAction.UnpublishReport);

    /// <summary>US-073 : P03 (autorisé sur la mission) et P07 (Admin DataDoc) archivent une mission.</summary>
    public static bool CanArchive(Role role) => role is Role.P03_DSG or Role.P07_Admin;

    /// <summary>US-082 : P03 (DSG/Advisor) réutilise un contenu du Knowledge Centre dans une nouvelle mission.</summary>
    public static bool CanReuse(Role role) => role == Role.P03_DSG;

    /// <summary>O4 : publication d'une annonce du DataDoc Wall réservée P03 (DSG/Advisor) et P07 (Admin DataDoc).</summary>
    public static bool CanPublishWallPost(Role role) => role is Role.P03_DSG or Role.P07_Admin;

    /// <summary>O4 : gestion des annuaires (Contacts / Hôtels) réservée P05 (Support/Coordinator) et P07 (Admin DataDoc).</summary>
    public static bool CanManageDirectory(Role role) => role is Role.P05_Support or Role.P07_Admin;
}
