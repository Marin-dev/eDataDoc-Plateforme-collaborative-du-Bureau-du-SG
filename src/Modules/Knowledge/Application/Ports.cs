using Edatadoc.Access.Domain;
using EDataDoc.Modules.Knowledge.Domain;

namespace EDataDoc.Modules.Knowledge.Application;

// ============================================================================================
//  PORTS DE PERSISTANCE (référentiel BC-06). Adaptateurs MVP = en mémoire ; l'adaptateur EF Core
//  (schéma `knowledge`) les remplacera sans toucher au domaine (ports inchangés).
// ============================================================================================

/// <summary>Persistance des <see cref="DecisionRecord"/> (US-070).</summary>
public interface IDecisionRecordStore
{
    void Save(DecisionRecord record);
    IReadOnlyList<DecisionRecord> ForMission(MissionRef mission);
}

/// <summary>Persistance des <see cref="MissionReport"/> (US-071/072). Le report est auto-créé (R-REP-01).</summary>
public interface IMissionReportStore
{
    void Save(MissionReport report);
    bool TryGet(ReportId id, out MissionReport report);
    bool TryGetByMission(MissionRef mission, out MissionReport report);
}

/// <summary>Persistance des <see cref="ArchivedMission"/> (US-073). Archive IMMUABLE : l'écrasement d'une archive existante est refusé (R-ARC-02).</summary>
public interface IArchivedMissionStore
{
    void Save(ArchivedMission archive);
    bool TryGet(ArchiveId id, out ArchivedMission archive);
    bool ExistsForMission(MissionRef mission);
}

/// <summary>Catalogue des <see cref="KnowledgeCentreEntry"/> curées (US-081/082).</summary>
public interface IKnowledgeCentreCatalog
{
    void Save(KnowledgeCentreEntry entry);
    bool TryGet(EntryId id, out KnowledgeCentreEntry entry);

    /// <summary>Toutes les entrées (source NON filtrée). Le filtrage d'accès est appliqué EN AMONT du client par le reader.</summary>
    IReadOnlyList<KnowledgeCentreEntry> All();
}

/// <summary>Catalogue des annonces du DataDoc Wall (O4). Source NON filtrée ; le filtre d'accès est appliqué EN AMONT du client par le service.</summary>
public interface IDataDocWallStore
{
    void Save(DataDocWallPost post);

    /// <summary>Toutes les annonces (source NON filtrée). Le filtrage d'accès (R-ACC-04) est appliqué par le service.</summary>
    IReadOnlyList<DataDocWallPost> All();
}

/// <summary>Catalogue des entrées d'annuaire (Contacts / Hôtels — O4). Source NON filtrée ; filtre d'accès appliqué par le service.</summary>
public interface IDirectoryStore
{
    void Save(DirectoryEntry entry);
    bool TryGet(DirectoryEntryId id, out DirectoryEntry entry);

    /// <summary>Toutes les entrées (source NON filtrée). Le filtrage d'accès (R-ACC-04) est appliqué par le service.</summary>
    IReadOnlyList<DirectoryEntry> All();
}

/// <summary>Fournisseur d'identités déterministe (report, décision, archive, entrée, annonce, annuaire) — évite Guid direct dans le domaine.</summary>
public interface IKnowledgeIdFactory
{
    string NewReportId();
    string NewDecisionId();
    string NewArchiveId();
    string NewEntryId();
    string NewWallPostId();
    string NewDirectoryEntryId();
}

// ============================================================================================
//  PORTS TRANSVERSES (contrats possédés par d'AUTRES lanes). BC-06 DÉPEND de ces ports (les
//  appelle) mais NE les implémente PAS : les adaptateurs réels sont fournis par les lanes
//  propriétaires à l'intégration. Ici, des doubles de test les fournissent.
// ============================================================================================

/// <summary>
/// PORT vers BC-08 (Access &amp; Confidentiality) : autorisation d'un profil sur une mission — capture de
/// décision, enrichissement, archivage réservés aux profils AUTORISÉS sur la mission (US-070/071/073).
/// Vérification SERVEUR RÉELLE, indépendante de la connexion simulée MVP. Source de vérité possédée par BC-08.
/// </summary>
public interface IMissionAccessPolicy
{
    /// <summary>Le profil est-il autorisé sur cette mission (aucune fuite d'existence si non) ?</summary>
    bool IsAuthorizedOnMission(AccessProfile profile, MissionRef mission);
}

/// <summary>
/// PORT vers BC-08 : cloisonnement du Knowledge Centre (US-081/082). Le contenu affiché/réutilisé est filtré
/// selon les droits de l'Access Profile courant (Department + Confidentiality Level, R-SRC-02, refus par défaut).
/// L'ACL réelle (SEC-REQ-32) est possédée par BC-08.
/// </summary>
public interface IKnowledgeAccessPolicy
{
    /// <summary>Le profil peut-il accéder à un contenu de ce niveau, cloisonné à cette Department (null = transverse) ?</summary>
    bool CanAccess(AccessProfile profile, Department? department, ConfidentialityLevel level);
}

/// <summary>Contexte d'archivabilité d'une mission fourni par BC-02 (R-MIS-03) : la mission est-elle Executed ? classification héritée.</summary>
public sealed record MissionArchivalContext(bool IsExecuted, ConfidentialityLevel Confidentiality, IReadOnlyList<string> FinalDocumentRefs);

/// <summary>
/// PORT vers BC-02 (Mission Orchestration) : état d'archivabilité d'une mission (US-073, R-MIS-03/R-ARC-01).
/// BC-06 DÉPEND de ce port mais NE le possède PAS ; l'adaptateur réel est fourni par la lane BC-02. Respecte
/// le contrat DDD « référencer un agrégat par son identité ».
/// </summary>
public interface IMissionArchivalContextProvider
{
    /// <summary>Contexte d'archivabilité, ou <c>null</c> si la mission est inconnue (non-divulgation).</summary>
    MissionArchivalContext? GetArchivalContext(MissionRef mission);
}

/// <summary>
/// PORT vers BC-01/BC-02 : redirection du lien calendaire de la mission vers l'archive (US-073, R-MIS-03).
/// Effet d'intégration possédé par la lane calendrier/mission ; BC-06 le DÉCLENCHE après création de l'archive.
/// </summary>
public interface ICalendarLinkRedirector
{
    /// <summary>Redirige le lien calendaire de la mission vers l'archive. Retourne <c>false</c> si l'opération échoue (état Erreur).</summary>
    bool RedirectToArchive(MissionRef mission, ArchiveId archive);
}

/// <summary>
/// Cible de réemploi ÉDITABLE par le profil courant (US-082 / F5). Identité de la mission + libellé lisible
/// pour le sélecteur (le libellé est présentationnel ; l'identité reste la source de vérité de l'écriture).
/// </summary>
public sealed record EditableMissionTarget(string MissionId, string? Label);

/// <summary>
/// PORT vers BC-02 (Mission Workspace) : rattachement d'un contenu réutilisé à une nouvelle mission cible
/// (US-082, [INTÉGRATION inter-BC : BC-02]). La MissionWorkspace est POSSÉDÉE par BC-02 ; BC-06 ne fait que
/// signaler la réutilisation (traçabilité de l'origine) via ce port, sans modifier l'agrégat de BC-02.
/// </summary>
public interface IReuseTargetGateway
{
    /// <summary>La mission cible existe-t-elle et est-elle éditable par le profil (pré-condition de réutilisation) ?</summary>
    bool IsEditableTarget(AccessProfile profile, MissionRef targetMission);

    /// <summary>
    /// Missions ÉDITABLES par le profil (F5 / US-082) — SOURCE DE VÉRITÉ du sélecteur de mission cible : la
    /// liste retournée est exactement l'ensemble pour lequel <see cref="IsEditableTarget"/> répondrait vrai,
    /// afin qu'aucune option proposée ne conduise à un refus. Filtrée par droits CÔTÉ SERVEUR ; peut être vide.
    /// </summary>
    IReadOnlyList<EditableMissionTarget> ListEditableTargets(AccessProfile profile);

    /// <summary>Attache la référence du contenu source à la mission cible (trace l'origine). Retourne <c>false</c> si l'opération échoue.</summary>
    bool AttachReusedContent(MissionRef targetMission, EntryId source);
}

// ============================================================================================
//  PORT D'AUDIT (BC-10, contrat TRANSVERSE append-only). BC-06 DÉPEND de ce port ; l'adaptateur
//  append-only est fourni par la lane BC-10 à l'intégration.
// ============================================================================================

/// <summary>
/// Entrée du journal d'audit BC-06 (US-070/071/072/073/081/082). Contenu minimal (R-NOT-01) : identité
/// concernée + fait journalisé, sans donnée sensible superflue.
/// </summary>
/// <param name="TimestampUtc">Horodatage serveur (SEC-REQ-17).</param>
/// <param name="ProfileId">Profil serveur ayant déclenché l'action.</param>
/// <param name="Event">Fait journalisé (ex. "OutcomeCaptured", "MissionReportPublished", "MissionArchived").</param>
/// <param name="TargetId">Cible concernée (identité seulement) : mission, report, archive ou entrée.</param>
/// <param name="Outcome">"Recorded" | "Permitted" | "Denied".</param>
/// <param name="Detail">Métadonnée courte non sensible (ex. "Enriched->Published", "SecurityEvent:...").</param>
public sealed record KnowledgeAuditEntry(
    DateTimeOffset TimestampUtc,
    string ProfileId,
    string Event,
    string? TargetId,
    string Outcome,
    string? Detail);

/// <summary>
/// PORT vers le journal d'audit append-only (BC-10, contrat TRANSVERSE possédé par une autre lane).
/// BC-06 DÉPEND de ce port (l'appelle) mais NE l'implémente PAS : l'adaptateur append-only est fourni par
/// la lane BC-10 au moment de l'intégration. Ici, un double de test enregistre les entrées.
/// </summary>
public interface IKnowledgeAuditSink
{
    void Record(KnowledgeAuditEntry entry);
}
