using Edatadoc.Access.Domain;
using EDataDoc.Modules.Requests.Domain;

namespace EDataDoc.Modules.Requests.Application;

/// <summary>
/// Persistance des <see cref="InputRequest"/> (référentiel BC-03). Adaptateur MVP = en mémoire ;
/// l'adaptateur EF Core (schéma <c>requests</c>) le remplacera sans toucher au domaine (port inchangé).
/// La source non filtrée est cloisonnée EN AMONT du client par la couche application (R-INP-06),
/// jamais déléguée au client.
/// </summary>
public interface IInputRequestStore
{
    void Save(InputRequest request);
    bool TryGet(RequestId id, out InputRequest request);

    /// <summary>Toutes les demandes (source non filtrée). Le filtrage de visibilité est appliqué par la couche application.</summary>
    IReadOnlyList<InputRequest> All();
}

/// <summary>
/// Brouillon d'une demande d'inputs NON encore émise (US-030, R-AUDIT-09). Le DataDoc sauvegarde son
/// travail : la demande RESTE au stade brouillon — AUCUN <see cref="DraftDocument"/> généré, AUCUNE
/// notification, aucun rattachement mission. Contenu minimal (identité + horodatage/serveur + auteur +
/// champs saisis), pour reprise ultérieure. Distinct d'une <see cref="InputRequest"/> émise.
/// </summary>
public sealed record SavedInputRequestDraft(
    string DraftRef,
    string SavedByProfileId,
    DateTimeOffset SavedAtUtc,
    string? Title,
    string? MissionId,
    string? Deliverables,
    string? Topic,
    string? Audience,
    string? TypeOfSpeech,
    string? Length,
    string? Comments,
    IReadOnlyList<string> TargetDepartmentCodes,
    DateTimeOffset? SendBy,
    ConfidentialityLevel Classification);

/// <summary>
/// Persistance des brouillons de demande NON émis (US-030, R-AUDIT-09). Adaptateur MVP = en mémoire ;
/// l'adaptateur EF Core le remplacera sans toucher au domaine. Séparé du référentiel des demandes émises
/// (<see cref="IInputRequestStore"/>) : un brouillon ne génère jamais de Draft ni de notification.
/// </summary>
public interface IInputRequestDraftStore
{
    void Save(SavedInputRequestDraft draft);
    IReadOnlyList<SavedInputRequestDraft> All();
}

/// <summary>Persistance des <see cref="Contribution"/> (historique conservé — R-INP-05, R-CON-02).</summary>
public interface IContributionStore
{
    void Save(Contribution contribution);

    /// <summary>Contributions rattachées à un Draft (peut en contenir plusieurs : historique des soumissions).</summary>
    IReadOnlyList<Contribution> ForDraft(DraftId draftId);

    IReadOnlyList<Contribution> All();
}

/// <summary>Fournisseur d'identités déterministe (évite <c>Guid.NewGuid()</c> direct — tests reproductibles).</summary>
public interface IRequestIdFactory
{
    string NewRequestId();
    string NewDraftId();
    string NewContributionId();
}

/// <summary>
/// Verdict d'analyse antimalware / conformité d'une pièce jointe Office (SEC-REQ-20, AB-07).
/// </summary>
/// <param name="Accepted">Vrai si le fichier est propre ET conforme (type/extension/taille).</param>
/// <param name="Reason">Motif de rejet (journalisé, non affiché brut au client).</param>
public sealed record AttachmentScanResult(bool Accepted, string? Reason)
{
    public static AttachmentScanResult Clean() => new(true, null);
    public static AttachmentScanResult Rejected(string reason) => new(false, reason);
}

/// <summary>
/// Descripteur d'une pièce jointe soumise, tel que reçu du client (contrôlé AVANT stockage).
/// </summary>
/// <remarks>
/// ADR-039 (POC content store) — <see cref="ContentBase64"/> est ADDITIF/optionnel : les OCTETS réels du
/// fichier, encodés base64, transportés à la soumission pour rendre le contenu prévisualisable in-app
/// (visualiseur E4). Persistés seulement APRÈS un scan antimalware accepté, et seulement si un content
/// store réel est branché (NonProduction). <c>null</c> = comportement métadonnées-seules inchangé.
/// </remarks>
public sealed record IncomingAttachment(
    string Filename, string ContentType, long SizeBytes, string ContentRef, string? ContentBase64 = null);

/// <summary>
/// Contenu binaire d'une pièce jointe relu depuis le content store (ADR-039) : octets + type MIME + nom
/// de fichier. Renvoyé DERRIÈRE la garde d'accès serveur (rôle + cloisonnement Department) par
/// <see cref="ContributionContentReader.GetAttachmentContent"/> — jamais servi hors périmètre.
/// </summary>
public sealed record StoredAttachmentContent(byte[] Bytes, string ContentType, string Filename);

/// <summary>
/// PORT du CONTENT STORE des pièces jointes (ADR-039, POC). BC-03 DÉPEND de ce port mais NE l'implémente
/// PAS : l'adaptateur MVP est EN MÉMOIRE (NonProduction) ; le DÉFAUT du module est un store NO-OP
/// FAIL-CLOSED (Production ne stocke ni ne sert aucun octet — DEC-0077). L'adaptateur durable (EF Core /
/// SharePoint via Graph) le remplacera sans toucher au domaine. La clé de stockage est la référence
/// INTERNE <c>AttachmentRef.ContentRef</c> — jamais exposée au client (adressage de lecture par identité
/// de contribution + index de pièce jointe, derrière la garde de <see cref="ContributionContentReader"/>).
/// </summary>
public interface IAttachmentContentStore
{
    /// <summary>Persiste les octets d'une pièce jointe (idempotent, écrase). No-op fail-closed en Production.</summary>
    void Put(string contentRef, byte[] bytes, string contentType);

    /// <summary><c>true</c> + contenu si des octets sont stockés pour cette référence ; sinon <c>false</c>.</summary>
    bool TryGet(string contentRef, out StoredAttachmentContent content);
}

/// <summary>
/// Adaptateur NO-OP FAIL-CLOSED par défaut (ADR-039) : ne stocke ni ne sert aucun octet. Utilisé quand le
/// host ne fournit PAS de content store réel (posture Production — DEC-0077). Garantit qu'aucun contenu
/// binaire ne peut être persisté ni relu hors NonProduction.
/// </summary>
public sealed class NullAttachmentContentStore : IAttachmentContentStore
{
    public static readonly NullAttachmentContentStore Instance = new();
    public void Put(string contentRef, byte[] bytes, string contentType) { /* fail-closed : aucun stockage */ }
    public bool TryGet(string contentRef, out StoredAttachmentContent content)
    {
        content = null!;
        return false;
    }
}

/// <summary>
/// PORT d'analyse antimalware et de conformité des pièces jointes (SEC-REQ-20). BC-03 DÉPEND de ce port
/// mais NE l'implémente PAS : l'adaptateur réel (Microsoft Defender / Graph, contrôle MIME/taille) est
/// fourni à l'intégration (@devops / @security). Aucune macro n'est exécutée côté serveur. En test, un
/// double simule un fichier propre ou malveillant.
/// </summary>
public interface IAttachmentScanner
{
    AttachmentScanResult Scan(IncomingAttachment attachment);
}

/// <summary>
/// Entrée du journal d'audit BC-03 (US-030..036). Contenu minimal (R-NOT-01) : identité de la ressource
/// et fait journalisé, jamais le contenu.
/// </summary>
/// <param name="TimestampUtc">Horodatage serveur (SEC-REQ-17).</param>
/// <param name="ProfileId">Profil serveur ayant déclenché l'action.</param>
/// <param name="Event">Fait journalisé (ex. "InputRequestIssued", "ContributionSubmitted").</param>
/// <param name="RequestId">Demande concernée (identité seule), si applicable.</param>
/// <param name="DraftId">Draft concerné (identité seule), si applicable.</param>
/// <param name="Outcome">"Recorded" | "Denied" | "Blocked".</param>
/// <param name="Detail">Métadonnée courte non sensible (ex. "Departments=3", "SecurityEvent:Unauthorized").</param>
public sealed record RequestsAuditEntry(
    DateTimeOffset TimestampUtc,
    string ProfileId,
    string Event,
    string? RequestId,
    string? DraftId,
    string Outcome,
    string? Detail);

/// <summary>
/// PORT vers le journal d'audit append-only (BC-10, contrat TRANSVERSE possédé par une autre lane).
/// BC-03 DÉPEND de ce port (l'appelle) mais NE l'implémente PAS : l'adaptateur append-only réel est
/// fourni par la lane BC-10 à l'intégration. Ici, un double de test enregistre les entrées.
/// </summary>
public interface IRequestsAuditSink
{
    void Record(RequestsAuditEntry entry);
}

/// <summary>
/// Élément de « tâche » issu du centre de notifications (BC-09), projeté dans le tableau de bord
/// d'accueil (US-002, intégration BC-03 ↔ BC-09). Modèle minimal (R-NOT-01).
/// </summary>
public sealed record NotificationTaskItem(
    string SourceId,
    string Title,
    Department? Department,
    ConfidentialityLevel Classification,
    DateTimeOffset? DueUtc,
    string Kind,
    // US-007 : identité de la mission portant l'objet cible (routage front vers le bon écran, ex.
    // sign-off → /missions/{MissionId}/documents/{SourceId}/signoff). Null = portée non-mission
    // (ex. invitation à décider, routée par SourceId seul). Additif — rétro-compatible.
    string? MissionId = null);

/// <summary>
/// PORT de lecture des tâches issues des notifications plateforme (BC-09). US-002 est un point
/// d'intégration : BC-03 DÉPEND de ce port pour agréger « mes tâches / demandes » mais NE réécrit PAS
/// le centre de notifications. L'adaptateur réel est fourni par la lane BC-09 ; en test, un double le
/// fournit. Le port renvoie déjà des éléments PORTEURS de leur Department/niveau pour permettre le
/// cloisonnement serveur côté BC-03 (aucune confiance dans un filtrage aval).
/// </summary>
public interface INotificationTaskSource
{
    IReadOnlyList<NotificationTaskItem> ForProfile(string profileId);
}

/// <summary>
/// Codes canoniques (langage publié) des notifications émises par BC-03, alignés sur le catalogue
/// fermé de BC-09 (US-037). BC-03 nomme ses propres événements ; BC-09 valide le code à l'émission.
/// </summary>
public static class RequestsNotificationCodes
{
    public const string InputRequestReceived = "InputRequestReceived";
    public const string ContributionSubmitted = "ContributionSubmitted";

    /// <summary>Relance / échéance approchante d'une demande encore Pending (US-036 « Relancer » / US-037).</summary>
    public const string RequestDeadlineApproaching = "RequestDeadlineApproaching";
}

/// <summary>
/// Notification émise par BC-03 vers le centre de notifications BC-09 (métadonnées non sensibles —
/// R-NOT-01 : références + type d'événement, jamais de contenu). Portée par identité (aucune FK).
/// </summary>
/// <param name="IdempotencyKey">Clé déterministe de l'événement source (exactly-once, anti-doublon au rejeu).</param>
/// <param name="TypeCode">Code canonique du type (voir <see cref="RequestsNotificationCodes"/>).</param>
/// <param name="MissionId">Clé de regroupement (RUX6) — mission, ou identité de la demande si sans mission.</param>
/// <param name="MissionLabel">Libellé de regroupement non sensible (métadonnée d'affichage).</param>
/// <param name="OwnerDepartment">Department concernée (cloisonnement R-ACC-03) ; null = portée mission.</param>
/// <param name="Confidentiality">Confidentialité de l'objet notifié (C3 → habilitation requise côté BC-09).</param>
/// <param name="RecipientProfileId">Destinataire personnel explicite ; null = audience de portée.</param>
public sealed record RequestNotification(
    string IdempotencyKey,
    string TypeCode,
    string MissionId,
    string? MissionLabel,
    Department? OwnerDepartment,
    ConfidentialityLevel Confidentiality,
    string? RecipientProfileId = null);

/// <summary>
/// PORT d'ÉMISSION vers le centre de notifications (BC-09, contrat possédé par une AUTRE lane). BC-03
/// DÉPEND de ce port (il émet une notification à la réception d'une demande / soumission d'une
/// contribution) mais NE l'implémente PAS : l'adaptateur réel (<c>NotificationEmitter</c>) appartient à
/// BC-09 et est fourni par le host. Le défaut du module est un no-op (aucun couplage forcé en test).
/// Symétrique du port BC-05 <c>ISignOffNotificationPort</c>.
/// </summary>
public interface IRequestsNotificationPort
{
    void Emit(RequestNotification notification);
}

/// <summary>Adaptateur no-op par défaut (aucune émission) — utilisé quand le host ne fournit pas de port réel.</summary>
public sealed class NoOpRequestsNotificationPort : IRequestsNotificationPort
{
    public static readonly NoOpRequestsNotificationPort Instance = new();
    public void Emit(RequestNotification notification) { /* no-op tracé : câblage BC-09 réel fourni par le host */ }
}

/// <summary>
/// PORT d'intégration BC-03 → BC-02 (contrat interne SYNC, Shared Kernel <c>MissionId</c> —
/// schemas-integration.md §BC-02↔BC-03 : référence par IDs, jamais par objet). À la création d'une
/// <see cref="Domain.InputRequest"/> rattachée à une mission, BC-03 demande à BC-02 de RÉFÉRENCER la demande
/// dans le <c>MissionWorkspace</c> de la mission, pour alimenter le compteur « Demandes d'inputs » de
/// l'espace mission (US-021). BC-03 DÉPEND de ce port mais NE l'implémente PAS : l'adaptateur réel (host)
/// délègue au service testé BC-02. Le défaut du module est un no-op (aucun couplage forcé en test).
/// Symétrique du port BC-09 <see cref="IRequestsNotificationPort"/>.
/// </summary>
public interface IMissionRequestLinkPort
{
    /// <summary>
    /// Rattache la demande (par identité) au workspace de la mission (par identité). No-op GRACIEUX si un
    /// identifiant est vide ou si la mission n'est pas (encore) provisionnée dans BC-02 : une demande peut
    /// viser une mission non provisionnée sans faire échouer sa création. Idempotent (dédup côté BC-02).
    /// </summary>
    void LinkInputRequest(string missionId, string requestId);
}

/// <summary>Adaptateur no-op par défaut (aucun rattachement) — utilisé quand le host ne fournit pas de port réel.</summary>
public sealed class NoOpMissionRequestLinkPort : IMissionRequestLinkPort
{
    public static readonly NoOpMissionRequestLinkPort Instance = new();
    public void LinkInputRequest(string missionId, string requestId) { /* no-op tracé : câblage BC-02 réel fourni par le host */ }
}
