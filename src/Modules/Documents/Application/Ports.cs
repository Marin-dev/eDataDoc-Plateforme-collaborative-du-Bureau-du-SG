using Edatadoc.Access.Domain;
using EDataDoc.Modules.Documents.Domain;

namespace EDataDoc.Modules.Documents.Application;

/// <summary>
/// Persistance des <see cref="FinalDocument"/> (référentiel BC-04). UN agrégat par
/// <see cref="SourceOfTruthKey"/> : <see cref="TryGetByKey"/> est la clé de l'unicité de la Source of
/// Truth (R-FIN-01). Adaptateur MVP = en mémoire ; l'adaptateur EF Core (schéma <c>documents</c>) le
/// remplacera sans toucher au domaine.
/// </summary>
public interface IFinalDocumentStore
{
    void Save(FinalDocument document);
    bool TryGet(FinalDocId id, out FinalDocument document);

    /// <summary>Récupère l'agrégat détenant une clé (Mission, Type, Grouping). Garantit « un agrégat par clé ».</summary>
    bool TryGetByKey(SourceOfTruthKey key, out FinalDocument document);

    /// <summary>Tous les documents (source non filtrée). Le filtrage de visibilité est appliqué par la couche application.</summary>
    IReadOnlyList<FinalDocument> All();
}

/// <summary>Fournisseur d'identités déterministe (évite <c>Guid.NewGuid()</c> direct — tests reproductibles).</summary>
public interface IDocumentIdFactory
{
    string NewFinalDocId();
    string NewVersionId();
}

/// <summary>
/// Descripteur d'une Contribution BC-03 tel que publié à BC-04 (langage publié). BC-04 ne consomme QUE
/// des Contributions <c>Submitted</c> ET <c>SelectableForAssembly</c> (R-CON-03). Le type de deliverable
/// permet le filtrage par <see cref="DocumentType"/> à la consolidation (US-040).
/// </summary>
public sealed record ContributionDescriptor(
    ContributionRef Id,
    string DepartmentCode,
    ConfidentialityLevel Classification,
    bool Submitted,
    bool SelectableForAssembly,
    DocumentType? DeliverableType,
    string? DeliverableLabel,
    string ContentRef);

/// <summary>
/// PORT de lecture du catalogue des Contributions (BC-03, contrat possédé par une AUTRE lane). BC-04
/// DÉPEND de ce port mais NE réécrit PAS BC-03 : l'adaptateur réel (projection depuis le référentiel
/// BC-03, filtré par droits/cloisonnement Department) est fourni à l'intégration. En test, un double le
/// fournit. Le catalogue applique déjà le cloisonnement Department (R-INP-06) : BC-04 revalide seulement
/// la conformité R-CON-03 au moment de l'assemblage.
/// </summary>
public interface IContributionCatalog
{
    /// <summary>Contributions retenables pour une mission (déjà cloisonnées par droits). BC-04 filtre ensuite R-CON-03.</summary>
    IReadOnlyList<ContributionDescriptor> ForMission(MissionRef mission);

    /// <summary>Récupère un descripteur par identité (revalidation R-CON-03 à l'assemblage).</summary>
    bool TryGet(ContributionRef id, out ContributionDescriptor descriptor);
}

/// <summary>
/// Contenu texte inline d'une Contribution retenue, tel qu'exposé à l'aperçu structuré (US-045 / ADR-030) :
/// le texte NEUTRALISÉ déjà stocké côté BC-03 (aucun contenu binaire, aucun appel externe — G0 q8 / R-SRC-01)
/// + l'en-tête de section (Direction source, libellé du deliverable). Le texte est transporté INERTE ; la
/// neutralisation anti-injection est appliquée AU SINK (rendu front — ADR-013).
/// </summary>
public sealed record ContributionContent(string Text, string DepartmentCode, string? DeliverableLabel);

/// <summary>
/// PORT de lecture du TEXTE inline d'une Contribution (BC-03) pour l'aperçu structuré d'une version
/// consolidée (US-045 / ADR-030 §Contrat 5.2). BC-04 DÉPEND de ce port mais NE réécrit PAS BC-03. À la
/// différence de <see cref="IContributionCatalog"/> (qui n'expose que les Contributions retenables R-CON-03),
/// ce port lit le texte d'une Contribution DÉJÀ référencée comme source d'une version figée — même si elle a
/// été rendue non sélectionnable depuis (la version reste immuable). L'adaptateur réel projette le texte inline
/// déjà stocké et neutralisé côté BC-03 ; aucun contenu binaire n'est récupéré (le seam binaire M365 reste
/// post-MVP). En test, un double le fournit ; à défaut, le module se rabat sur le catalogue.
/// </summary>
public interface IContributionTextProvider
{
    /// <summary>Récupère le contenu texte inline d'une Contribution par identité. Faux = source introuvable.</summary>
    bool TryGet(ContributionRef id, out ContributionContent content);
}

/// <summary>
/// Entrée du journal d'audit BC-04 (US-040..044, US-061). Contenu minimal (R-NOT-01 par analogie) :
/// identités de ressource et fait journalisé, jamais le contenu du document.
/// </summary>
/// <param name="TimestampUtc">Horodatage serveur (SEC-REQ-17).</param>
/// <param name="ProfileId">Profil serveur ayant déclenché l'action.</param>
/// <param name="Event">Fait journalisé (ex. "DocumentAssembled", "FinalDocumentUploaded", "VersionFrozen").</param>
/// <param name="MissionId">Mission concernée (identité seule), si applicable.</param>
/// <param name="FinalDocId">Document final concerné (identité seule), si applicable.</param>
/// <param name="VersionId">Version concernée (identité seule), si applicable.</param>
/// <param name="Outcome">"Recorded" | "Denied" | "Blocked".</param>
/// <param name="Detail">Métadonnée courte non sensible (ex. "Type=BriefingNote", "SecurityEvent:Unauthorized").</param>
public sealed record DocumentsAuditEntry(
    DateTimeOffset TimestampUtc,
    string ProfileId,
    string Event,
    string? MissionId,
    string? FinalDocId,
    string? VersionId,
    string Outcome,
    string? Detail);

/// <summary>
/// PORT vers le journal d'audit append-only (BC-10, contrat TRANSVERSE possédé par une autre lane).
/// BC-04 DÉPEND de ce port (l'appelle) mais NE l'implémente PAS : l'adaptateur append-only réel est
/// fourni par la lane BC-10 à l'intégration. Ici, un double de test enregistre les entrées.
/// </summary>
public interface IDocumentsAuditSink
{
    void Record(DocumentsAuditEntry entry);
}

/// <summary>
/// Demande de sign-off émise par BC-04 vers BC-05 (identités + version exacte — R-SGN-01/02). Porte
/// aussi l'identité de l'acteur (résolue serveur, US-001) et la classification héritée de la version :
/// l'adaptateur BC-05 crée le Sign-off réel (US-050) SUR CETTE cible, au nom de cet acteur, sans que
/// BC-04 réécrive le workflow d'approbation. <see cref="ActorRoleName"/> est le nom d'enum du rôle BC-08
/// (ex. « P03_DSG ») ; sa canonicalisation en code « P0x » attendu par BC-05 est faite par le host.
/// </summary>
public sealed record SignOffSubmission(
    FinalDocId FinalDocId,
    DocumentVersionId VersionId,
    MissionRef Mission,
    DocumentType Type,
    int Ordinal,
    string ActorProfileId,
    string ActorRoleName,
    ConfidentialityLevel Classification);

/// <summary>
/// PORT vers le workflow de sign-off (BC-05, contrat possédé par une AUTRE lane — US-044 [int. BC-05]).
/// BC-04 fige sa version (R-FIN-04) PUIS notifie BC-05 via ce port ; il NE réécrit PAS le workflow
/// d'approbation. L'adaptateur réel (création d'un <c>SignOff</c> sur <c>FinalDocId@version</c>) est fourni
/// par la lane BC-05 à l'intégration. <see cref="InvalidateInProgress"/> propage l'invalidation d'un
/// sign-off en cours quand une nouvelle version supersède la précédente (R-SGN-03).
/// </summary>
public interface ISignOffGateway
{
    void SubmitForSignOff(SignOffSubmission submission);
    void InvalidateInProgress(FinalDocId finalDocId, DocumentVersionId versionId);
}

/// <summary>Verdict d'analyse antimalware / conformité d'un Final Document uploadé (SEC-REQ-20, AB-07).</summary>
public sealed record FileScanResult(bool Accepted, string? Reason)
{
    public static FileScanResult Clean() => new(true, null);
    public static FileScanResult Rejected(string reason) => new(false, reason);
}

/// <summary>Descripteur d'un fichier uploadé, tel que reçu du client (contrôlé AVANT stockage — US-042).</summary>
public sealed record IncomingFinalDocument(string Filename, string ContentType, long SizeBytes, string ContentRef);

/// <summary>
/// PORT d'analyse antimalware et de conformité d'un Final Document uploadé (SEC-REQ-20, AB-07). BC-04
/// DÉPEND de ce port mais NE l'implémente PAS : l'adaptateur réel (Microsoft Defender / Graph, contrôle
/// MIME/extension/taille) est fourni à l'intégration (@devops / @security). Aucune macro n'est exécutée
/// côté serveur. En test, un double simule un fichier propre ou malveillant.
/// </summary>
public interface IFinalDocumentScanner
{
    FileScanResult Scan(IncomingFinalDocument file);
}

/// <summary>
/// PORT d'autorisation « sur la mission » (habilitation périmètre mission — R-ACC-02). Au MVP, aucun
/// binding profil ↔ mission n'existe côté BC-08 simulé (BC-02 non intégré) : BC-04 DÉPEND de ce port pour
/// exprimer « l'utilisateur est habilité sur cette mission ». L'adaptateur réel (ACL mission BC-02) est
/// fourni à l'intégration ; le double MVP autorise selon la politique choisie. Point d'intégration remonté
/// comme décision (@architecte-technique) — voir pending-input.
/// </summary>
public interface IMissionAuthorization
{
    bool IsAuthorizedOnMission(AccessProfile profile, MissionRef mission);
}
