using Edatadoc.Access.Domain;
using EDataDoc.Modules.Mission.Domain;

namespace EDataDoc.Modules.Mission.Application;

/// <summary>
/// Persistance des <see cref="MissionWorkspace"/> (référentiel BC-02). Adaptateur MVP = en mémoire ;
/// l'adaptateur EF Core (schéma <c>mission</c>) le remplacera sans toucher au domaine (port inchangé).
/// </summary>
public interface IMissionWorkspaceStore
{
    void Save(MissionWorkspace workspace);
    bool TryGet(MissionId id, out MissionWorkspace workspace);

    /// <summary>Existe-t-il déjà un workspace pour cet Engagement ? (association 1:1, anti-doublon US-020).</summary>
    bool ExistsForEngagement(EngagementRef engagement);

    /// <summary>
    /// Résout le workspace provisionné pour un Engagement (association 1:1), s'il existe. Sert la
    /// PROJECTION calendrier (US-010 → US-021) : le calendrier navigue par <c>MissionId</c> canonique
    /// quand une mission est provisionnée. La garde de cloisonnement reste appliquée par l'appelant.
    /// </summary>
    bool TryGetByEngagement(EngagementRef engagement, out MissionWorkspace workspace);

    /// <summary>Tous les workspaces (source non filtrée). Le filtrage d'accès est appliqué EN AMONT du client.</summary>
    IReadOnlyList<MissionWorkspace> All();
}

/// <summary>Fournisseur d'identités déterministe (mission, package, report) — évite Guid direct dans le domaine.</summary>
public interface IMissionIdFactory
{
    string NewMissionId();
    string NewPackageId();
    string NewReportId();
    string NewLogisticsId();
}

/// <summary>
/// Contexte de provisioning fourni par BC-01 pour un Engagement donné (US-020, R-ENG-04).
/// Ne divulgue que ce dont BC-02 a besoin : l'autorisation de provisioning (Approved), la classification
/// héritée, et les identités des réunions à référencer. BC-02 ne référence l'agrégat que par identité.
/// </summary>
public sealed record EngagementProvisioningContext(
    bool ProvisioningAllowed,
    ConfidentialityLevel Confidentiality,
    IReadOnlyList<string> MeetingRefs);

/// <summary>
/// PORT vers BC-01 (Planning) : état de provisioning d'un Engagement (R-ENG-04). BC-02 DÉPEND de ce port
/// (l'appelle) mais NE l'implémente PAS : l'adaptateur réel est fourni par la lane BC-01 à l'intégration.
/// Ici, un double de test le fournit. Respecte le contrat DDD « référencer un agrégat par son identité ».
/// </summary>
public interface IEngagementStateProvider
{
    /// <summary>Retourne le contexte de provisioning, ou <c>null</c> si l'Engagement est inconnu (non-divulgation).</summary>
    EngagementProvisioningContext? GetProvisioningContext(string engagementId);
}

/// <summary>
/// PORT vers BC-01 (Planning) : PROPAGATION des réunions de l'engagement à la mission au provisioning
/// (ADR-037, R-MTG-03). BC-02 APPELLE cette prise DANS l'opération de provisioning (US-020) pour que TOUTES
/// les réunions de l'engagement source héritent du <c>MissionId</c> (ajout de lien, pas de déplacement). BC-02
/// DÉPEND de ce port mais NE l'implémente PAS : l'adaptateur réel (délégant à <c>MissionMeetingService</c>)
/// est fourni par le host à l'intégration. Double de test / no-op par défaut : le provisioning reste possible
/// même sans prise réelle (les <c>MeetingRefs</c> initiaux viennent déjà du contexte d'engagement).
/// </summary>
public interface IMissionMeetingPropagation
{
    /// <summary>Rattache toutes les réunions de l'engagement à la mission (idempotent). N'échoue jamais le provisioning.</summary>
    void PropagateEngagementMeetings(string engagementId, string missionId);
}

/// <summary>Adaptateur NO-OP par défaut de <see cref="IMissionMeetingPropagation"/> : ne propage rien (tests isolés BC-02).</summary>
public sealed class NoOpMissionMeetingPropagation : IMissionMeetingPropagation
{
    public static readonly NoOpMissionMeetingPropagation Instance = new();
    public void PropagateEngagementMeetings(string engagementId, string missionId) { }
}

/// <summary>
/// PORT vers BC-08 (Access &amp; Confidentiality) : habilitation d'un rôle au contenu C3 d'un domaine
/// (R-ACC-04, US-022). BC-02 DÉPEND de ce port mais NE le possède PAS : l'ACL réelle (source de vérité
/// SEC-REQ-32) est possédée par BC-08. Ici, un double de test l'implémente.
/// </summary>
public interface IDomainConfidentialityPolicy
{
    /// <summary>Le rôle est-il habilité à voir/agir sur un matériau du domaine donné au niveau demandé ?</summary>
    bool IsEntitled(Role role, LogisticsDomain domain, ConfidentialityLevel level);
}

/// <summary>
/// PORT vers BC-08 : autorisation d'un profil sur une mission (R-ACC-02, cloisonnement mission, US-060/062).
/// Vérification SERVEUR RÉELLE, indépendante de la connexion simulée MVP (SEC-REQ pour US-060). BC-02
/// DÉPEND de ce port ; l'adaptateur réel est possédé par BC-08. Ici, un double de test l'implémente.
/// </summary>
public interface IMissionAccessPolicy
{
    /// <summary>Le profil est-il autorisé à consulter cette mission (aucune fuite d'existence si non) ?</summary>
    bool IsAuthorizedOnMission(AccessProfile profile, MissionId missionId);
}

/// <summary>Aperçu in-app d'un Final Document (US-060). Aucune donnée ne sort de la plateforme (G0 q8, SEC-REQ-13).</summary>
public sealed record FinalDocumentPreview(string FinalDocId, string Title, string InAppPreviewUri, bool IsCurrentSourceOfTruth);

/// <summary>
/// PORT vers BC-04 (Document Production) : fourniture de l'aperçu in-app d'un Final Document (US-060).
/// BC-02 orchestre la consultation mais ne possède pas le document ; l'aperçu est rendu DANS la plateforme
/// (M365/SharePoint embarqué), jamais via un service externe. Double de test à l'implémentation.
/// </summary>
public interface IFinalDocumentPreviewProvider
{
    /// <summary>Aperçu du document, ou <c>null</c> si absent/non faisant foi (non-divulgation).</summary>
    FinalDocumentPreview? GetPreview(MissionId missionId, string finalDocId);
}

/// <summary>
/// Limiteur de débit de provisioning par utilisateur (SEC-REQ-27, anti-création massive). Adaptateur MVP
/// en mémoire ; l'adaptateur réel (cache distribué) le remplacera sans changer le service.
/// </summary>
public interface IProvisioningThrottle
{
    /// <summary>Consomme un jeton pour le profil ; retourne <c>false</c> si le seuil de la fenêtre est dépassé.</summary>
    bool TryConsume(string profileId);
}

/// <summary>
/// Entrée du journal d'audit BC-02 (US-020/021/022/060). Contenu minimal (R-NOT-01) : pas de donnée
/// sensible superflue, seulement l'identité concernée et le fait journalisé.
/// </summary>
/// <param name="TimestampUtc">Horodatage serveur (SEC-REQ-17).</param>
/// <param name="ProfileId">Profil serveur ayant déclenché l'action.</param>
/// <param name="Event">Fait journalisé (ex. "MissionWorkspaceProvisioned", "MissionStatusChanged").</param>
/// <param name="MissionId">Mission concernée (identité seulement), si applicable.</param>
/// <param name="Outcome">"Recorded" | "Permitted" | "Denied".</param>
/// <param name="Detail">Métadonnée courte non sensible (ex. "InPreparation->PackageAssembled", "SecurityEvent:...").</param>
public sealed record MissionAuditEntry(
    DateTimeOffset TimestampUtc,
    string ProfileId,
    string Event,
    string? MissionId,
    string Outcome,
    string? Detail);

/// <summary>
/// PORT vers le journal d'audit append-only (BC-10, contrat TRANSVERSE possédé par une autre lane).
/// BC-02 DÉPEND de ce port (l'appelle) mais NE l'implémente PAS : l'adaptateur append-only est fourni par
/// la lane BC-10 au moment de l'intégration. Ici, un double de test enregistre les entrées.
/// </summary>
public interface IMissionAuditSink
{
    void Record(MissionAuditEntry entry);
}

/// <summary>
/// Verdict de la garde de transmission au SG (US-052) appliquée AVANT la transition
/// <c>SignedOff → Delivered</c> (R-MIS-02 / R-SGN-01 / SEC-REQ-16). <see cref="Allowed"/> = la version
/// EXACTE mise à disposition du SG porte un Sign-off approuvé ; sinon <see cref="ReasonCode"/> porte un
/// motif neutre (exposable UI + trace), jamais de contenu sensible.
/// </summary>
public sealed record MissionTransmissionVerdict(bool Allowed, string? ReasonCode)
{
    public static MissionTransmissionVerdict Allow() => new(true, null);
    public static MissionTransmissionVerdict Block(string reasonCode) => new(false, reasonCode);

    // Codes de motif neutres (aucune divulgation).
    public const string NotVerifiable = "NotVerifiable";           // garde non branchée / mission non vérifiable → fail-closed
    public const string NoApprovedSignOff = "NoApprovedSignOff";   // aucune version faisant foi approuvée (R-MIS-02)
    public const string VersionNotApproved = "VersionNotApproved"; // version courante ≠ version approuvée (R-SGN-01)
}

/// <summary>
/// PORT vers BC-05 (Approval &amp; Sign-off) : garde de transmission au SG (US-052 / R-SGN-01 / SEC-REQ-16).
/// BC-02 APPELLE cette garde AVANT de faire passer la mission à <c>Delivered</c> (mise à disposition du SG),
/// mais NE réécrit PAS le workflow d'approbation : l'autorité du Sign-off est BC-05
/// (<c>SignOffTransmissionGuard</c>), le référentiel de la version faisant foi est BC-04. L'adaptateur host
/// réel compose ces deux lanes ; BC-02 en dépend seulement par ce contrat (référence par identité).
///
/// DÉFAUT FAIL-CLOSED (jamais no-op/fail-open) : si le host ne fournit pas d'adaptateur réel, la garde
/// REFUSE la transmission (<see cref="MissionTransmissionVerdict.NotVerifiable"/>) — une couche de sécurité
/// Must ne doit jamais être silencieusement permissive faute de câblage.
/// </summary>
public interface IMissionTransmissionGuard
{
    /// <summary>
    /// Vérifie que la mission peut être mise à disposition du SG : chaque version faisant foi transmise
    /// porte un Sign-off approuvé pour SA version exacte (piège classique v1 approuvée / v2 courante → refus).
    /// </summary>
    MissionTransmissionVerdict CheckBeforeDelivery(AccessProfile actor, MissionId missionId);
}

/// <summary>Adaptateur FAIL-CLOSED par défaut : refuse la transmission tant que l'adaptateur host réel
/// (composition BC-04 + BC-05) n'est pas fourni. Sécurité Must jamais permissive sans vérification.</summary>
public sealed class FailClosedMissionTransmissionGuard : IMissionTransmissionGuard
{
    public static readonly FailClosedMissionTransmissionGuard Instance = new();
    public MissionTransmissionVerdict CheckBeforeDelivery(AccessProfile actor, MissionId missionId)
        => MissionTransmissionVerdict.Block(MissionTransmissionVerdict.NotVerifiable);
}
